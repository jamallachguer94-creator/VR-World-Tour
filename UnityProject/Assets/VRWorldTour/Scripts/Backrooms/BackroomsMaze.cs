using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The single source of truth for the Backrooms layout. The editor builder creates the
/// geometry from this data; monsters, floor trail, encounters and the wrist map read it.
/// </summary>
public sealed class BackroomsMaze : MonoBehaviour
{
    [Serializable]
    public struct Zone
    {
        public string title;
        public Vector2Int min;   // lower-left cell of the room
        public Vector2Int size;  // room size in cells

        public bool Contains(Vector2Int c) =>
            c.x >= min.x && c.y >= min.y && c.x < min.x + size.x && c.y < min.y + size.y;
    }

    public int size = 7;
    public float cellSize = 5f;
    public bool[] eastWalls;   // wall on the +X side of cell (x, y), index y * size + x
    public bool[] northWalls;  // wall on the +Z side
    public Vector2Int startCell;
    public Vector2Int exitCell;
    public Zone[] zones = new Zone[0];

    public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < size && c.y < size;

    public Vector3 CellCenter(Vector2Int c) => transform.TransformPoint(new Vector3(
        (c.x - (size - 1) * 0.5f) * cellSize, 0f, (c.y - (size - 1) * 0.5f) * cellSize));

    public Vector2Int CellAt(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);
        int x = Mathf.RoundToInt(local.x / cellSize + (size - 1) * 0.5f);
        int y = Mathf.RoundToInt(local.z / cellSize + (size - 1) * 0.5f);
        return new Vector2Int(Mathf.Clamp(x, 0, size - 1), Mathf.Clamp(y, 0, size - 1));
    }

    /// <summary>True when the two cells are neighbours with no wall between them.</summary>
    public bool Connected(Vector2Int a, Vector2Int b)
    {
        if (!InBounds(a) || !InBounds(b)) return false;
        Vector2Int d = b - a;
        if (Mathf.Abs(d.x) + Mathf.Abs(d.y) != 1) return false;
        if (d.x != 0) return !eastWalls[a.y * size + Mathf.Min(a.x, b.x)];
        return !northWalls[Mathf.Min(a.y, b.y) * size + a.x];
    }

    public IEnumerable<Vector2Int> Neighbours(Vector2Int c)
    {
        if (Connected(c, c + Vector2Int.right)) yield return c + Vector2Int.right;
        if (Connected(c, c + Vector2Int.left)) yield return c + Vector2Int.left;
        if (Connected(c, c + Vector2Int.up)) yield return c + Vector2Int.up;
        if (Connected(c, c + Vector2Int.down)) yield return c + Vector2Int.down;
    }

    /// <summary>A* over the cell graph. Returns cells including both ends, or an empty list.</summary>
    public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to, Predicate<Vector2Int> allowed = null)
    {
        var path = new List<Vector2Int>();
        if (!InBounds(from) || !InBounds(to)) return path;
        var open = new List<Vector2Int> { from };
        var cost = new Dictionary<Vector2Int, int> { { from, 0 } };
        var parent = new Dictionary<Vector2Int, Vector2Int>();
        while (open.Count > 0)
        {
            int best = 0;
            for (int i = 1; i < open.Count; i++)
                if (cost[open[i]] + Distance(open[i], to) < cost[open[best]] + Distance(open[best], to)) best = i;
            Vector2Int current = open[best];
            open.RemoveAt(best);
            if (current == to)
            {
                path.Add(current);
                while (parent.TryGetValue(current, out current)) path.Add(current);
                path.Reverse();
                return path;
            }
            foreach (Vector2Int next in Neighbours(current))
            {
                if (allowed != null && !allowed(next)) continue;
                int g = cost[current] + 1;
                if (cost.TryGetValue(next, out int known) && known <= g) continue;
                cost[next] = g;
                parent[next] = current;
                open.Add(next);
            }
        }
        return path;
    }

    private static int Distance(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
}
