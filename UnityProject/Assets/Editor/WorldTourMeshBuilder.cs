using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds static geometry with lighting and soft shadows baked into vertex colours.
/// One mesh per material and 10 m chunk keeps draw calls low on Quest.
/// </summary>
public sealed class WorldTourMeshBuilder
{
    public struct Lamp
    {
        public Vector3 position;
        public Color color;
        public float intensity;
        public bool flicker;
    }

    private sealed class Buffer
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector2> uvs = new List<Vector2>();
        public readonly List<Color> colors = new List<Color>();
        public readonly List<int> triangles = new List<int>();
    }

    public readonly List<Lamp> Lamps = new List<Lamp>();
    /// <summary>Vertical blockers as (ax, az, bx, bz) used for shadows and corner darkening.</summary>
    public readonly List<Vector4> Occluders = new List<Vector4>();
    public Color Ambient = new Color(0.30f, 0.28f, 0.22f);
    public float LampRange = 9f;
    public float Subdivision = 0.45f;

    private readonly Dictionary<(Material, int, int), Buffer> buffers = new Dictionary<(Material, int, int), Buffer>();

    public int TriangleCount { get; private set; }

    /// <summary>Quad spanned by right and up from origin. The visible side is the side of the normal.</summary>
    public void Quad(Material material, Vector3 origin, Vector3 right, Vector3 up, float uvMetres,
        bool fullBright = false, Color? tint = null)
    {
        Vector3 normal = Vector3.Cross(up, right).normalized;
        float subdivision = fullBright ? 100f : Subdivision;
        int nx = Mathf.Max(1, Mathf.CeilToInt(right.magnitude / subdivision));
        int ny = Mathf.Max(1, Mathf.CeilToInt(up.magnitude / subdivision));
        Vector3 centre = origin + (right + up) * 0.5f;
        var key = (material, Mathf.FloorToInt(centre.x / 10f), Mathf.FloorToInt(centre.z / 10f));
        if (!buffers.TryGetValue(key, out Buffer buffer)) buffers[key] = buffer = new Buffer();

        int first = buffer.vertices.Count;
        for (int y = 0; y <= ny; y++)
        for (int x = 0; x <= nx; x++)
        {
            Vector3 p = origin + right * (x / (float)nx) + up * (y / (float)ny);
            buffer.vertices.Add(p);
            buffer.normals.Add(normal);
            Vector2 uv = Mathf.Abs(normal.y) > 0.7f ? new Vector2(p.x, p.z)
                : new Vector2(Vector3.Dot(p, right.normalized), p.y);
            buffer.uvs.Add(uvMetres > 0f ? uv / uvMetres : new Vector2(x / (float)nx, y / (float)ny));
            Color light = fullBright ? new Color(1f, 1f, 1f, 0f) : Light(p, normal);
            if (tint.HasValue) light *= tint.Value;
            buffer.colors.Add(light);
        }
        for (int y = 0; y < ny; y++)
        for (int x = 0; x < nx; x++)
        {
            int i = first + y * (nx + 1) + x;
            int up1 = i + nx + 1;
            buffer.triangles.Add(i); buffer.triangles.Add(up1); buffer.triangles.Add(i + 1);
            buffer.triangles.Add(i + 1); buffer.triangles.Add(up1); buffer.triangles.Add(up1 + 1);
        }
        TriangleCount += nx * ny * 2;
    }

    /// <summary>Box visible from outside (bottom face omitted).</summary>
    public void Box(Material material, Vector3 centre, Vector3 size, float uvMetres, bool fullBright = false)
    {
        Vector3 h = size * 0.5f;
        Vector3 c = centre;
        Vector3 X = Vector3.right * size.x, Y = Vector3.up * size.y, Z = Vector3.forward * size.z;
        Quad(material, c + new Vector3(-h.x, -h.y, -h.z), X, Y, uvMetres, fullBright);
        Quad(material, c + new Vector3(h.x, -h.y, h.z), -X, Y, uvMetres, fullBright);
        Quad(material, c + new Vector3(h.x, -h.y, -h.z), Z, Y, uvMetres, fullBright);
        Quad(material, c + new Vector3(-h.x, -h.y, h.z), -Z, Y, uvMetres, fullBright);
        Quad(material, c + new Vector3(-h.x, h.y, -h.z), X, Z, uvMetres, fullBright);
    }

    private Color Light(Vector3 p, Vector3 n)
    {
        Color sum = Ambient;
        float flicker = 0f;
        Vector3 from = p + n * 0.12f;
        foreach (Lamp lamp in Lamps)
        {
            Vector3 d = lamp.position - p;
            float distance = d.magnitude;
            if (distance > LampRange) continue;
            float facing = Mathf.Clamp01(Vector3.Dot(n, d / Mathf.Max(0.01f, distance))) * 0.7f + 0.3f;
            float fade = 1f - distance / LampRange;
            float amount = lamp.intensity * facing * fade * fade * 2.2f / (1f + 0.1f * distance * distance);
            if (amount < 0.004f) continue;

            // Three samples along the fluorescent tube give soft shadow edges.
            int visible = 0;
            for (int s = -1; s <= 1; s++)
                if (!Blocked(from, lamp.position + Vector3.right * (s * 0.7f))) visible++;
            amount *= Mathf.Lerp(0.18f, 1f, visible / 3f);

            if (lamp.flicker) flicker += amount;
            else sum += lamp.color * amount;
        }

        // Corner darkening on floors and ceilings, and along the wall/floor seam.
        float occlusion = 1f;
        if (Mathf.Abs(n.y) > 0.7f) occlusion = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(WallDistance(p) / 0.8f));
        else occlusion = Mathf.Lerp(0.68f, 1f, Mathf.Clamp01(p.y / 0.55f));
        sum *= occlusion;
        sum.a = Mathf.Clamp01(flicker * occlusion);
        sum.r = Mathf.Clamp01(sum.r); sum.g = Mathf.Clamp01(sum.g); sum.b = Mathf.Clamp01(sum.b);
        return sum;
    }

    private bool Blocked(Vector3 a, Vector3 b)
    {
        Vector2 p = new Vector2(a.x, a.z), r = new Vector2(b.x - a.x, b.z - a.z);
        foreach (Vector4 w in Occluders)
        {
            Vector2 q = new Vector2(w.x, w.y), s = new Vector2(w.z - w.x, w.w - w.y);
            float cross = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(cross) < 1e-5f) continue;
            Vector2 qp = q - p;
            float t = (qp.x * s.y - qp.y * s.x) / cross;
            float u = (qp.x * r.y - qp.y * r.x) / cross;
            if (t > 0.001f && t < 0.999f && u >= 0f && u <= 1f) return true;
        }
        return false;
    }

    private float WallDistance(Vector3 p)
    {
        float best = 10f;
        Vector2 point = new Vector2(p.x, p.z);
        foreach (Vector4 w in Occluders)
        {
            Vector2 a = new Vector2(w.x, w.y), ab = new Vector2(w.z - w.x, w.w - w.y);
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            best = Mathf.Min(best, Vector2.Distance(point, a + ab * t));
        }
        return best;
    }

    /// <summary>Saves all meshes as sub-assets of one file and adds their renderers under parent.</summary>
    public void Emit(Transform parent, string assetPath)
    {
        AssetDatabase.DeleteAsset(assetPath);
        Mesh container = null;
        int index = 0;
        foreach (KeyValuePair<(Material, int, int), Buffer> pair in buffers)
        {
            Buffer b = pair.Value;
            var mesh = new Mesh { name = $"{pair.Key.Item1.name}_{pair.Key.Item2}_{pair.Key.Item3}" };
            if (b.vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(b.vertices);
            mesh.SetNormals(b.normals);
            mesh.SetUVs(0, b.uvs);
            mesh.SetColors(b.colors);
            mesh.SetTriangles(b.triangles, 0);
            mesh.RecalculateBounds();
            if (container == null) { container = mesh; AssetDatabase.CreateAsset(mesh, assetPath); }
            else AssetDatabase.AddObjectToAsset(mesh, container);

            var item = new GameObject($"Geo_{index++}_{pair.Key.Item1.name}", typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = pair.Key.Item1;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(item, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }
    }

    /// <summary>Single unlit quad facing -Z, centred on the origin (UI panels, decals).</summary>
    public static Mesh PanelMesh(float width, float height)
    {
        var mesh = new Mesh { name = "Panel" };
        float w = width * 0.5f, h = height * 0.5f;
        mesh.vertices = new[] { new Vector3(-w, -h), new Vector3(-w, h), new Vector3(w, -h), new Vector3(w, h) };
        mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.right, Vector2.one };
        var white = new Color(1f, 1f, 1f, 0f);
        mesh.colors = new[] { white, white, white, white };
        mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
        mesh.RecalculateNormals();
        return mesh;
    }

    // ------------------------------------------------------------------ assets

    public static Texture2D Texture(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && (importer.maxTextureSize != 512 || importer.wrapMode != TextureWrapMode.Repeat ||
                                 !importer.mipmapEnabled || importer.anisoLevel != 4))
        {
            importer.maxTextureSize = 512;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null) throw new System.InvalidOperationException("Missing texture: " + path);
        return texture;
    }

    public static Material Material(string folder, string name, string shaderName, Texture2D texture, Color color)
    {
        EnsureFolder(folder);
        Shader shader = Shader.Find(shaderName);
        if (shader == null) throw new System.InvalidOperationException("Missing shader: " + shaderName);
        string path = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.mainTexture = texture;
        material.color = color;
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    public static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = System.IO.Path.GetDirectoryName(folder).Replace("\\", "/");
        EnsureFolder(parent);
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
    }

    /// <summary>World text that walls can hide.</summary>
    public static TextMesh Text(Transform parent, string name, string value, Vector3 position,
        Quaternion rotation, float characterSize, Color color)
    {
        var item = new GameObject(name);
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localRotation = rotation;
        var text = item.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.font = font;
        text.fontSize = 64;
        text.characterSize = characterSize;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
        text.text = value;
        item.GetComponent<MeshRenderer>().sharedMaterial = Material(
            "Assets/VRWorldTour/Generated/Materials", "WorldTour_Text", "VRWorldTour/Text",
            (Texture2D)font.material.mainTexture, Color.white);
        return text;
    }
}
