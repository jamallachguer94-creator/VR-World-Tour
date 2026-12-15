using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Painted floor arrows from the player's cell to the next unregistered zone, then to the exit.
/// The path comes from the maze graph, so arrows can never point through a wall.
/// </summary>
[DisallowMultipleComponent]
public sealed class BackroomsTrail : MonoBehaviour
{
    [SerializeField] private BackroomsMaze maze;
    [SerializeField] private BackroomsEncounters encounters;
    [SerializeField] private Mesh arrowMesh;
    [SerializeField] private Material arrowMaterial;
    [SerializeField, Min(0.6f)] private float spacing = 1.25f;

    private readonly List<GameObject> pool = new List<GameObject>();
    private Vector2Int lastCell = new Vector2Int(-1, -1);
    private int lastTarget = int.MinValue;

    public int VisibleArrows { get; private set; }

    public void Configure(BackroomsMaze source, BackroomsEncounters progress, Mesh mesh, Material material)
    {
        maze = source; encounters = progress; arrowMesh = mesh; arrowMaterial = material;
    }

    private void Update()
    {
        if (Camera.main == null) return;
        Vector2Int cell = maze.CellAt(Camera.main.transform.position);
        int target = encounters.NextZone;
        if (cell == lastCell && target == lastTarget) return;
        lastCell = cell;
        lastTarget = target;

        Vector2Int goal = target < 0 ? maze.exitCell : maze.zones[target].min;
        List<Vector2Int> path = maze.FindPath(cell, goal);
        var points = new List<Vector3>();
        foreach (Vector2Int step in path) points.Add(maze.CellCenter(step));
        if (target < 0) points.Add(maze.CellCenter(maze.exitCell) + Vector3.forward * (maze.cellSize * 0.35f));

        int used = 0;
        float carried = spacing * 0.5f;
        for (int i = 0; i + 1 < points.Count; i++)
        {
            Vector3 direction = points[i + 1] - points[i];
            float length = direction.magnitude;
            if (length < 0.001f) continue;
            direction /= length;
            float at = carried;
            for (; at < length; at += spacing)
                Place(used++, points[i] + direction * at, direction);
            carried = at - length;
        }
        for (int i = used; i < pool.Count; i++) pool[i].SetActive(false);
        VisibleArrows = used;
    }

    private void Place(int index, Vector3 position, Vector3 direction)
    {
        if (index >= pool.Count)
        {
            var arrow = new GameObject("Trail_Arrow", typeof(MeshFilter), typeof(MeshRenderer));
            arrow.transform.SetParent(transform, true);
            arrow.GetComponent<MeshFilter>().sharedMesh = arrowMesh;
            var renderer = arrow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = arrowMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pool.Add(arrow);
        }
        pool[index].SetActive(true);
        pool[index].transform.SetPositionAndRotation(
            new Vector3(position.x, 0.022f, position.z), Quaternion.LookRotation(direction));
    }
}
