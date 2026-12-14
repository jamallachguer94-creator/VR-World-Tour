using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable monster state machine. Movement follows A* paths on <see cref="BackroomsMaze"/>,
/// so a monster can only cross openings that really exist. Monsters have no colliders and no
/// attack: they can never trap or harm the player.
/// </summary>
[DisallowMultipleComponent]
public sealed class BackroomsMonster : MonoBehaviour
{
    public enum Kind { Entity, Bacteria, Smiler, SirenHead }
    public enum State { Idle, Patrol, Investigate, Detect, Pursue, Search, Return }

    [SerializeField] private Kind kind;
    [SerializeField] private int zoneIndex;
    [SerializeField] private BackroomsMaze maze;
    [SerializeField] private Transform body;          // procedural bob / sway pivot
    [SerializeField] private Animator animator;       // optional imported clip
    [SerializeField] private bool proceduralLegs = true;
    [SerializeField] private float walkSpeed = 0.8f;
    [SerializeField] private float chaseSpeed = 1.3f;
    [SerializeField] private float sightRange = 10f;
    [SerializeField] private float keepDistance = 2.2f;
    [SerializeField] private float stepLength = 0.8f;

    private struct Limb
    {
        public Transform bone;
        public Quaternion restBase, lastSet;
        public float phase, degrees;
    }

    private readonly List<Limb> limbs = new List<Limb>();
    private readonly List<Vector3> waypoints = new List<Vector3>();
    private readonly HashSet<Vector2Int> territory = new HashSet<Vector2Int>();
    private BackroomsMonsterAudio voice;
    private Transform head;
    private Renderer[] renderers;
    private float stateUntil, stepAccumulator, gaitPhase, currentSpeed, lastSeen, detectCooldown, senseTimer, stuckTimer;
    private float bestWaypointDistance = float.MaxValue;
    private Vector2Int lastKnownCell, pathGoal;
    private Vector3 bodyRestPosition;
    private Quaternion bodyRestRotation;
    private bool canSeePlayer, revealed = true;

    public State CurrentState { get; private set; } = State.Idle;
    public Kind MonsterKind => kind;
    public int ZoneIndex => zoneIndex;
    public float DistanceTravelled { get; private set; }
    public int LimbCount => limbs.Count;

    public void Configure(Kind monsterKind, int zone, BackroomsMaze source, Transform bodyPivot,
        Animator clipAnimator, bool legs, float walk, float chase, float sight, float keep, float stride)
    {
        kind = monsterKind; zoneIndex = zone; maze = source; body = bodyPivot; animator = clipAnimator;
        proceduralLegs = legs; walkSpeed = walk; chaseSpeed = chase; sightRange = sight;
        keepDistance = keep; stepLength = stride;
    }

    private void Awake()
    {
        voice = GetComponent<BackroomsMonsterAudio>();
        renderers = GetComponentsInChildren<Renderer>(true);
        if (body != null)
        {
            bodyRestPosition = body.localPosition;
            bodyRestRotation = body.localRotation;
        }
        BuildTerritory();
        if (proceduralLegs) FindLimbs();
        Enter(State.Idle, Random.Range(0.5f, 2f));
    }

    private void BuildTerritory()
    {
        BackroomsMaze.Zone zone = maze.zones[zoneIndex];
        for (int x = 0; x < zone.size.x; x++)
        for (int y = 0; y < zone.size.y; y++)
            territory.Add(zone.min + new Vector2Int(x, y));

        // Everything but the tall Siren Head may follow the player one cell into the corridors.
        if (kind == Kind.SirenHead) return;
        foreach (Vector2Int cell in new List<Vector2Int>(territory))
            foreach (Vector2Int next in maze.Neighbours(cell))
            {
                bool foreign = next == maze.startCell || next == maze.exitCell;
                for (int i = 0; i < maze.zones.Length; i++)
                    if (i != zoneIndex && maze.zones[i].Contains(next)) foreign = true;
                if (!foreign) territory.Add(next);
            }
    }

    private void FindLimbs()
    {
        // Bone names of the rigs that have legs (3ds Max CAT and Mixamo style).
        AddLimb(0f, 22f, "CATRigLLeg1_", "LeftUpLeg");
        AddLimb(Mathf.PI, 22f, "CATRigRLeg1_", "RightUpLeg");
        AddLimb(1.6f, 14f, "CATRigLLeg2_", "LeftLeg");
        AddLimb(Mathf.PI + 1.6f, 14f, "CATRigRLeg2_", "RightLeg");
        if (kind == Kind.SirenHead)
        {
            AddLimb(Mathf.PI, 9f, "LeftArm");
            AddLimb(0f, 9f, "RightArm");
        }
    }

    private void AddLimb(float phase, float degrees, params string[] names)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.GetComponent<Renderer>() != null) continue;
            string bone = t.name.Replace("mixamorig:", string.Empty);
            foreach (string wanted in names)
            {
                bool match = wanted.EndsWith("_") ? bone.StartsWith(wanted)
                    : bone == wanted || bone.StartsWith(wanted + "_");
                if (!match) continue;
                limbs.Add(new Limb
                {
                    bone = t, restBase = t.localRotation, lastSet = t.localRotation,
                    phase = phase, degrees = degrees
                });
                return;
            }
        }
    }

    private void Update()
    {
        if (maze == null) return;
        if (head == null)
        {
            if (Camera.main == null) return;
            head = Camera.main.transform;
        }

        senseTimer -= Time.deltaTime;
        if (senseTimer <= 0f)
        {
            senseTimer = 0.2f;
            canSeePlayer = revealed && PlayerVisible();
            if (canSeePlayer)
            {
                lastSeen = Time.time;
                lastKnownCell = maze.CellAt(head.position);
            }
        }

        Think();
        Move();
        if (voice != null)
            voice.SetIntensity(CurrentState == State.Pursue || CurrentState == State.Detect ? 1f : 0.2f);
    }

    private bool PlayerVisible()
    {
        Vector3 eye = transform.position + Vector3.up * 1.6f;
        if ((head.position - eye).magnitude > sightRange) return false;
        return !WallBetween(eye, head.position);
    }

    /// <summary>Grid-based wall test so the player's own colliders never block sight.</summary>
    private bool WallBetween(Vector3 a, Vector3 b)
    {
        int samples = Mathf.CeilToInt(Vector3.Distance(a, b) / 0.25f);
        Vector2Int previous = maze.CellAt(a);
        for (int i = 1; i <= samples; i++)
        {
            Vector2Int cell = maze.CellAt(Vector3.Lerp(a, b, i / (float)samples));
            if (cell == previous) continue;
            if (!maze.Connected(previous, cell))
            {
                // Crossing a shared corner inside an open room is allowed.
                Vector2Int viaX = new Vector2Int(cell.x, previous.y);
                Vector2Int viaY = new Vector2Int(previous.x, cell.y);
                if (!(maze.Connected(previous, viaX) && maze.Connected(viaX, cell)) &&
                    !(maze.Connected(previous, viaY) && maze.Connected(viaY, cell)))
                    return true;
            }
            previous = cell;
        }
        return false;
    }

    private void Enter(State state, float duration = 0f)
    {
        CurrentState = state;
        stateUntil = Time.time + duration;
        stuckTimer = 0f;
        bestWaypointDistance = float.MaxValue;
        if (state == State.Idle || state == State.Detect) waypoints.Clear();
        if (state == State.Detect && voice != null) voice.Vocalise();
    }

    private void Think()
    {
        bool calm = CurrentState != State.Detect && CurrentState != State.Pursue;
        if (calm && canSeePlayer && Time.time >= detectCooldown)
        {
            Enter(State.Detect, kind == Kind.Smiler ? 0.7f : kind == Kind.SirenHead ? 2.2f : 1.3f);
            return;
        }

        switch (CurrentState)
        {
            case State.Idle:
                if (Time.time >= stateUntil) StartPatrol();
                break;
            case State.Patrol:
                // Smiler changes its mind mid-route.
                if (kind == Kind.Smiler && Time.time >= stateUntil) StartPatrol();
                else if (waypoints.Count == 0)
                    Enter(State.Idle, kind == Kind.Entity ? Random.Range(2f, 4.5f) : Random.Range(0.6f, 2f));
                break;
            case State.Investigate:
                if (waypoints.Count == 0) Enter(State.Search, 3f);
                break;
            case State.Detect:
                if (Time.time >= stateUntil) Enter(State.Pursue, 10f);
                break;
            case State.Pursue:
                if (Time.time >= stateUntil)
                {
                    detectCooldown = Time.time + 9f;
                    GoTo(HomeCell(), State.Return);
                }
                else if (Time.time - lastSeen > 2f) GoTo(Clamp(lastKnownCell), State.Investigate);
                else if (FlatDistance(head.position) > keepDistance &&
                         (waypoints.Count == 0 || pathGoal != Clamp(lastKnownCell)))
                    SetPath(Clamp(lastKnownCell));
                break;
            case State.Search:
                if (Time.time >= stateUntil) GoTo(HomeCell(), State.Return);
                break;
            case State.Return:
                if (waypoints.Count == 0) Enter(State.Idle, 1f);
                break;
        }
    }

    private Vector2Int HomeCell()
    {
        BackroomsMaze.Zone zone = maze.zones[zoneIndex];
        return zone.min + new Vector2Int(Random.Range(0, zone.size.x), Random.Range(0, zone.size.y));
    }

    private Vector2Int Clamp(Vector2Int cell) => territory.Contains(cell) ? cell : HomeCell();

    private void StartPatrol()
    {
        Vector2Int goal = HomeCell();
        for (int i = 0; i < 4 && goal == maze.CellAt(transform.position); i++) goal = HomeCell();
        SetPath(goal);
        Enter(State.Patrol, Random.Range(1.5f, 3.5f));
    }

    private void GoTo(Vector2Int cell, State state)
    {
        SetPath(cell);
        Enter(state, 8f);
    }

    private void SetPath(Vector2Int goal)
    {
        waypoints.Clear();
        pathGoal = goal;
        stuckTimer = 0f;
        bestWaypointDistance = float.MaxValue;
        Vector2Int from = maze.CellAt(transform.position);
        List<Vector2Int> cells = maze.FindPath(from, goal, territory.Contains);
        if (cells.Count == 0) return;
        // Offsetting inside the destination cell keeps patrols from retracing one line.
        float spread = kind == Kind.SirenHead ? 0.6f : 0.8f;
        Vector3 jitter = new Vector3(Random.Range(-spread, spread), 0f, Random.Range(-spread, spread));
        // Start by returning to the current cell centre unless already heading along the path.
        for (int i = 0; i < cells.Count; i++) waypoints.Add(maze.CellCenter(cells[i]));
        waypoints[waypoints.Count - 1] += jitter;
        if (waypoints.Count > 1 && SharesRoom(cells[0], cells[1])) waypoints.RemoveAt(0);
    }

    private bool SharesRoom(Vector2Int a, Vector2Int b)
    {
        BackroomsMaze.Zone zone = maze.zones[zoneIndex];
        return zone.Contains(a) && zone.Contains(b);
    }

    /// <summary>Recovery: walk to the middle of the home room where the player can see it.</summary>
    public void WalkToRoomCentre()
    {
        BackroomsMaze.Zone zone = maze.zones[zoneIndex];
        SetPath(zone.min);
        Vector3 centre = (maze.CellCenter(zone.min) + maze.CellCenter(zone.min + zone.size - Vector2Int.one)) * 0.5f;
        if (waypoints.Count > 0) waypoints[waypoints.Count - 1] = centre;
        else waypoints.Add(centre);
        CurrentState = State.Investigate;
        voice?.Vocalise();
    }

    public void SetRevealed(bool value)
    {
        if (revealed == value) return;
        revealed = value;
        foreach (Renderer r in renderers) r.enabled = value;
        voice?.SetAudible(value);
        if (value) voice?.Vocalise();
    }

    public Vector3 ChestPosition => transform.position + Vector3.up * (kind == Kind.SirenHead ? 2.6f : 1.4f);
    public Vector3 HeadPosition => transform.position + Vector3.up * (kind == Kind.SirenHead ? 4f : 1.95f);

    private void Move()
    {
        float wanted = 0f;
        Vector3 look = Vector3.zero;
        bool holding = CurrentState == State.Detect ||
                       (CurrentState == State.Pursue && FlatDistance(head.position) <= keepDistance);

        if (holding || (kind == Kind.Entity && CurrentState == State.Idle && canSeePlayer))
            look = head.position - transform.position;
        else if (waypoints.Count > 0)
        {
            Vector3 offset = waypoints[0] - transform.position;
            offset.y = 0f;
            if (offset.magnitude < 0.12f)
            {
                waypoints.RemoveAt(0);
                bestWaypointDistance = float.MaxValue;
            }
            else
            {
                wanted = CurrentState == State.Pursue ? chaseSpeed : walkSpeed;
                if (kind == Kind.Bacteria) wanted *= 0.55f + 0.9f * Mathf.Abs(Mathf.Sin(Time.time * 1.7f));
                if (kind == Kind.Smiler) wanted *= 0.4f + 1.4f * Mathf.PerlinNoise(Time.time * 0.8f, 3f);
                look = offset;
                if (offset.magnitude < bestWaypointDistance - 0.05f)
                {
                    bestWaypointDistance = offset.magnitude;
                    stuckTimer = 0f;
                }
                else if ((stuckTimer += Time.deltaTime) > 4f)
                {
                    GoTo(HomeCell(), State.Return);   // never stuck indefinitely
                }
            }
        }
        else if (CurrentState == State.Search)
            transform.Rotate(0f, Mathf.Sin(Time.time * 1.6f) * 70f * Time.deltaTime, 0f);

        currentSpeed = Mathf.MoveTowards(currentSpeed, wanted, Time.deltaTime * 2.5f);
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            float turn = kind == Kind.Smiler ? 420f : kind == Kind.SirenHead ? 80f : 160f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(look), turn * Time.deltaTime);
        }

        if (waypoints.Count > 0 && currentSpeed > 0f)
        {
            // Walk straight at the waypoint (not along the facing) so corners are never cut.
            Vector3 target = waypoints[0];
            target.y = transform.position.y;
            Vector3 before = transform.position;
            transform.position = Vector3.MoveTowards(before, target, currentSpeed * Time.deltaTime);
            float moved = Vector3.Distance(before, transform.position);
            DistanceTravelled += moved;
            stepAccumulator += moved;
            gaitPhase += moved / Mathf.Max(0.1f, stepLength) * Mathf.PI;
            if (stepAccumulator >= stepLength)
            {
                stepAccumulator = 0f;
                if (revealed) voice?.Step();
            }
        }
    }

    private void LateUpdate()
    {
        float amount = Mathf.Clamp01(currentSpeed / Mathf.Max(0.1f, walkSpeed));
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetFloat("AnimSpeed", CurrentState == State.Detect ? 1.6f : 0.6f + amount * 0.6f);

        for (int i = 0; i < limbs.Count; i++)
        {
            Limb limb = limbs[i];
            // If the clip did not rewrite the bone this frame, start again from the same base.
            if (Quaternion.Angle(limb.bone.localRotation, limb.lastSet) > 0.01f)
                limb.restBase = limb.bone.localRotation;
            limb.bone.localRotation = limb.restBase;
            float swing = Mathf.Sin(gaitPhase + limb.phase) * limb.degrees * amount;
            limb.bone.Rotate(transform.right, swing, Space.World);
            limb.lastSet = limb.bone.localRotation;
            limbs[i] = limb;
        }

        if (body == null) return;
        float t = Time.time;
        float bob = 0f, roll = 0f, lean = 0f, yaw = 0f;
        switch (kind)
        {
            case Kind.Entity:
                bob = Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.05f * amount;
                roll = Mathf.Sin(t * 0.7f) * 2f;
                break;
            case Kind.Bacteria:
                bob = Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.14f * amount;
                roll = Mathf.Sin(gaitPhase) * 8f * amount + Mathf.Sin(t * 0.9f) * 2.5f;
                lean = 4f + Mathf.Sin(gaitPhase * 2f) * 4f * amount;
                yaw = Mathf.Sin(gaitPhase) * 10f * amount + Mathf.Sin(t * 0.6f) * 5f;
                break;
            case Kind.Smiler:
                bob = Mathf.Abs(Mathf.Sin(t * 2.4f)) * 0.03f;
                roll = (Mathf.PerlinNoise(t * 3f, 0f) - 0.5f) * 14f;
                lean = amount * 9f;
                break;
            case Kind.SirenHead:
                bob = Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.09f * amount;
                roll = Mathf.Sin(gaitPhase) * 3f * amount + Mathf.Sin(t * 0.45f) * 2.5f;
                yaw = Mathf.Sin(t * 0.35f) * 12f * (1f - amount);
                lean = CurrentState == State.Detect ? 9f : 2f;
                break;
        }
        body.localPosition = bodyRestPosition + Vector3.up * bob;
        body.localRotation = bodyRestRotation * Quaternion.Euler(lean, yaw, roll);
    }

    private float FlatDistance(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return d.magnitude;
    }
}
