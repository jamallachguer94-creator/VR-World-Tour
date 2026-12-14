using UnityEngine;

/// <summary>
/// Tracks the four monster encounters, keeps the exit locked until all are registered and
/// recovers if the player cannot complete one.
/// </summary>
[DisallowMultipleComponent]
public sealed class BackroomsEncounters : MonoBehaviour
{
    [SerializeField] private BackroomsMaze maze;
    [SerializeField] private BackroomsMonster[] monsters = new BackroomsMonster[0];  // ordered by zone
    [SerializeField] private Collider exitBlocker;
    [SerializeField] private Renderer exitDoor;
    [SerializeField] private Light exitLight;
    [SerializeField] private TextMesh counter;
    [SerializeField, Min(0.1f)] private float requiredViewSeconds = 0.8f;
    [SerializeField, Min(3f)] private float viewRange = 14f;
    [SerializeField, Min(5f)] private float hintAfterSeconds = 14f;
    [SerializeField, Min(10f)] private float fallbackAfterSeconds = 40f;

    private bool[] seen;
    private bool[] hinted;
    private float[] viewTime;
    private float[] zoneTime;
    private Camera head;
    private AudioSource cues;
    private float noticeUntil;
    private string notice = string.Empty;

    public int Count { get; private set; }
    public int Total => monsters.Length;
    public bool Complete => monsters.Length > 0 && Count >= monsters.Length;
    public bool IsSeen(int zone) => seen != null && seen[zone];

    /// <summary>First zone that has not been registered, or -1 when the exit is open.</summary>
    public int NextZone
    {
        get
        {
            for (int i = 0; seen != null && i < seen.Length; i++)
                if (!seen[i]) return i;
            return -1;
        }
    }

    public void Configure(BackroomsMaze source, BackroomsMonster[] ordered, Collider blocker,
        Renderer door, Light doorLight, TextMesh label)
    {
        maze = source; monsters = ordered; exitBlocker = blocker; exitDoor = door;
        exitLight = doorLight; counter = label;
    }

    private void Awake()
    {
        seen = new bool[monsters.Length];
        hinted = new bool[monsters.Length];
        viewTime = new float[monsters.Length];
        zoneTime = new float[monsters.Length];
        cues = gameObject.AddComponent<AudioSource>();
        cues.playOnAwake = false;
        cues.spatialBlend = 0f;
        cues.volume = 0.5f;
        SetExit(false);
        Notice("FOLLOW THE RED TRAIL. FIND ALL FOUR.", 7f);
    }

    private void Start()
    {
        // The Smiler only appears once the player reaches its room.
        foreach (BackroomsMonster monster in monsters)
            if (monster.MonsterKind == BackroomsMonster.Kind.Smiler) monster.SetRevealed(false);
    }

    private void Update()
    {
        if (head == null)
        {
            head = Camera.main;
            if (head == null) return;
        }

        Vector2Int playerCell = maze.CellAt(head.transform.position);
        for (int i = 0; i < monsters.Length; i++)
        {
            BackroomsMonster monster = monsters[i];
            if (monster == null)
            {
                Register(i, "monster missing");
                continue;
            }
            bool inZone = maze.zones[monster.ZoneIndex].Contains(playerCell);
            if (inZone) monster.SetRevealed(true);
            if (seen[i]) continue;

            viewTime[i] = CanSee(monster) ? viewTime[i] + Time.deltaTime : 0f;
            if (viewTime[i] >= requiredViewSeconds)
            {
                Register(i, "seen");
                continue;
            }

            if (!inZone) continue;
            zoneTime[i] += Time.deltaTime;
            if (!hinted[i] && zoneTime[i] >= hintAfterSeconds)
            {
                hinted[i] = true;
                monster.WalkToRoomCentre();
                Play("cue_hint");
                Notice("LISTEN... LOOK AROUND THE ROOM.", 5f);
            }
            if (zoneTime[i] >= fallbackAfterSeconds) Register(i, "recovery timeout");
        }

        UpdateCounter();
    }

    /// <summary>True only when the player could really have seen the monster.</summary>
    private bool CanSee(BackroomsMonster monster)
    {
        Vector3 eye = head.transform.position;
        return Visible(eye, monster.ChestPosition) || Visible(eye, monster.HeadPosition);
    }

    private bool Visible(Vector3 eye, Vector3 point)
    {
        Vector3 offset = point - eye;
        float distance = offset.magnitude;
        if (distance > viewRange || distance < 0.01f) return false;
        if (Vector3.Angle(head.transform.forward, offset) > 45f) return false;
        Vector3 from = eye + offset / distance * Mathf.Min(0.45f, distance * 0.5f);
        return !Physics.Linecast(from, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    private void Register(int index, string reason)
    {
        if (seen[index]) return;
        seen[index] = true;
        Count++;
        Debug.Log($"Backrooms encounter {Count}/{Total} registered ({reason}): zone {index + 1}.", this);
        if (Complete)
        {
            SetExit(true);
            Play("cue_unlock");
            Notice("THE EXIT IS OPEN. FOLLOW THE ARROWS.", 7f);
        }
        else Play("cue_register");
    }

    public void RemindLocked()
    {
        Notice($"EXIT LOCKED - {Total - Count} MONSTER(S) LEFT", 3f);
    }

    private void SetExit(bool open)
    {
        if (exitBlocker != null) exitBlocker.enabled = !open;
        if (exitLight != null) exitLight.color = open ? new Color(0.4f, 1f, 0.55f) : new Color(1f, 0.25f, 0.2f);
        if (exitDoor != null)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", open ? new Color(0.35f, 1f, 0.55f) : new Color(0.7f, 0.18f, 0.12f));
            exitDoor.SetPropertyBlock(block);
        }
    }

    private void Play(string clip)
    {
        AudioClip sound = Resources.Load<AudioClip>("Backrooms/" + clip);
        if (sound != null) cues.PlayOneShot(sound);
    }

    private void Notice(string text, float seconds)
    {
        notice = text;
        noticeUntil = Time.time + seconds;
    }

    private void UpdateCounter()
    {
        if (counter == null) return;
        string text = $"MONSTERS ENCOUNTERED: {Count}/{Total}";
        if (Time.time < noticeUntil) text += "\n" + notice;
        if (counter.text != text) counter.text = text;

        // Small label that lazily follows the view, low enough not to cover it.
        Transform view = head.transform;
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f) return;
        Vector3 target = view.position + forward * 1.7f + Vector3.down * 0.55f;
        Transform label = counter.transform;
        label.position = Vector3.Lerp(label.position, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
        label.rotation = Quaternion.LookRotation(label.position - view.position);
    }
}
