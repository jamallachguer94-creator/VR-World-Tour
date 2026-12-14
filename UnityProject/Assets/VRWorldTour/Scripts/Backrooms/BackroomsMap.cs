using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Wrist map drawn from the live maze data. Toggle: left controller Y button, or M on desktop.
/// Green = start, red/green = exit (locked/open), yellow = you, blue/green squares = monster rooms.
/// </summary>
[DisallowMultipleComponent]
public sealed class BackroomsMap : MonoBehaviour
{
    private const int Pixels = 296;
    private const int Margin = 8;

    [SerializeField] private BackroomsMaze maze;
    [SerializeField] private BackroomsEncounters encounters;
    [SerializeField] private Transform panel;
    [SerializeField] private Renderer screen;
    [SerializeField] private Transform leftHandAnchor;

    private Texture2D texture;
    private Color32[] buffer;
    private bool[] explored;
    private bool buttonWasDown;
    private float nextDraw;

    public bool IsOpen => panel != null && panel.gameObject.activeSelf;
    public int ExploredCells { get; private set; }

    public void Configure(BackroomsMaze source, BackroomsEncounters progress, Transform mapPanel,
        Renderer mapScreen, Transform leftHand)
    {
        maze = source; encounters = progress; panel = mapPanel; screen = mapScreen; leftHandAnchor = leftHand;
    }

    private void Awake()
    {
        texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        buffer = new Color32[Pixels * Pixels];
        explored = new bool[maze.size * maze.size];
        var block = new MaterialPropertyBlock();
        block.SetTexture("_MainTex", texture);
        screen.SetPropertyBlock(block);
        panel.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (texture != null) Destroy(texture);
    }

    public void Toggle()
    {
        panel.gameObject.SetActive(!panel.gameObject.activeSelf);
        nextDraw = 0f;
    }

    private void Update()
    {
        Camera head = Camera.main;
        if (head == null) return;

        Vector2Int cell = maze.CellAt(head.transform.position);
        if (!explored[cell.y * maze.size + cell.x])
        {
            explored[cell.y * maze.size + cell.x] = true;
            ExploredCells++;
        }

        XRInputDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        bool down = left.isValid && left.TryGetFeatureValue(XRCommonUsages.secondaryButton, out bool y) && y;
        if ((down && !buttonWasDown) || (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame))
            Toggle();
        buttonWasDown = down;

        if (!IsOpen) return;
        Place(head.transform, left);
        if (Time.time >= nextDraw)
        {
            nextDraw = Time.time + 0.2f;
            Draw(cell, head.transform);
        }
    }

    private void Place(Transform head, XRInputDevice left)
    {
        Vector3 position = left.isValid && leftHandAnchor != null
            ? leftHandAnchor.position + Vector3.up * 0.2f
            : head.position + head.forward * 0.6f - head.right * 0.2f + head.up * 0.06f;
        panel.position = position;
        panel.rotation = Quaternion.LookRotation(position - head.position, Vector3.up);
    }

    private void Draw(Vector2Int player, Transform head)
    {
        int n = maze.size;
        int step = (Pixels - 2 * Margin) / n;
        Fill(0, 0, Pixels, Pixels, new Color32(20, 18, 10, 255));
        for (int x = 0; x < n; x++)
        for (int y = 0; y < n; y++)
            Fill(Margin + x * step, Margin + y * step, step, step,
                explored[y * n + x] ? new Color32(140, 124, 66, 255) : new Color32(52, 47, 28, 255));

        for (int z = 0; z < maze.zones.Length; z++)
        {
            BackroomsMaze.Zone zone = maze.zones[z];
            int cx = Margin + zone.min.x * step + zone.size.x * step / 2;
            int cy = Margin + zone.min.y * step + zone.size.y * step / 2;
            Fill(cx - 9, cy - 9, 18, 18, encounters.IsSeen(z)
                ? new Color32(70, 130, 80, 255) : new Color32(60, 120, 210, 255));
        }

        Mark(maze.startCell, step, new Color32(60, 200, 90, 255));
        Mark(maze.exitCell, step, encounters.Complete
            ? new Color32(90, 255, 130, 255) : new Color32(220, 50, 40, 255));

        var wall = new Color32(240, 232, 180, 255);
        for (int x = 0; x < n; x++)
        for (int y = 0; y < n; y++)
        {
            var c = new Vector2Int(x, y);
            if (!maze.Connected(c, c + Vector2Int.right)) Fill(Margin + (x + 1) * step - 2, Margin + y * step, 4, step, wall);
            if (!maze.Connected(c, c + Vector2Int.up)) Fill(Margin + x * step, Margin + (y + 1) * step - 2, step, 4, wall);
            if (x == 0) Fill(Margin - 2, Margin + y * step, 4, step, wall);
            if (y == 0) Fill(Margin + x * step, Margin - 2, step, 4, wall);
        }

        // Player: a dot with a heading line.
        Vector3 local = maze.transform.InverseTransformPoint(head.position);
        int px = Margin + Mathf.RoundToInt((local.x / maze.cellSize + n * 0.5f) * step);
        int py = Margin + Mathf.RoundToInt((local.z / maze.cellSize + n * 0.5f) * step);
        Vector3 facing = maze.transform.InverseTransformDirection(head.forward);
        Vector2 heading = new Vector2(facing.x, facing.z).normalized;
        var yellow = new Color32(255, 220, 30, 255);
        Fill(px - 6, py - 6, 12, 12, yellow);
        for (int i = 6; i < 22; i++)
            Fill(px + Mathf.RoundToInt(heading.x * i) - 2, py + Mathf.RoundToInt(heading.y * i) - 2, 4, 4, yellow);

        texture.SetPixels32(buffer);
        texture.Apply(false);
    }

    private void Mark(Vector2Int cell, int step, Color32 color) =>
        Fill(Margin + cell.x * step + 9, Margin + cell.y * step + 9, step - 18, step - 18, color);

    private void Fill(int x, int y, int w, int h, Color32 color)
    {
        for (int j = Mathf.Max(0, y); j < Mathf.Min(Pixels, y + h); j++)
        for (int i = Mathf.Max(0, x); i < Mathf.Min(Pixels, x + w); i++)
            buffer[j * Pixels + i] = color;
    }
}
