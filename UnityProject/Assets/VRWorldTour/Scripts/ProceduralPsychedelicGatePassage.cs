using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Runtime-generated psychedelic gate passage.
/// Builds a neon vortex tunnel from procedural meshes: concentric polygon rings,
/// interwoven braces and spiral rails. No imported model, Animator, or clip is used.
/// The tracked XR camera is never moved.
/// </summary>
[DisallowMultipleComponent]
public sealed class ProceduralPsychedelicGatePassage : MonoBehaviour
{
    private const int RingCount = 15;
    private const int PaletteCount = 8;
    private const int OuterSegments = 24;
    private const float RingSpacing = 1.08f;
    private const float OuterRadius = 2.55f;
    private const float MiddleRadius = 1.78f;
    private const float InnerRadius = 0.96f;
    private const float StartClearance = 0.30f;
    private const float ExitClearance = 6.5f;

    private readonly List<Transform> rings = new List<Transform>();
    private readonly List<Material> ownedMaterials = new List<Material>();

    private Mesh ringMesh;
    private Mesh spiralMesh;
    private Material[] palette;
    private Transform spiralRailsRoot;

    public IEnumerator Play(
        Vector3 viewerStartPosition,
        Vector3 direction,
        float gateDistance,
        float duration)
    {
        if (direction.sqrMagnitude < 0.001f)
        {
            Debug.LogError("Psychedelic gate passage received an invalid travel direction.", this);
            yield break;
        }

        direction.Normalize();
        duration = Mathf.Max(0.1f, duration);
        gateDistance = Mathf.Max(0.75f, gateDistance);

        BuildTunnel();

        if (rings.Count != RingCount || ringMesh == null || spiralMesh == null || palette == null)
        {
            Debug.LogError("Psychedelic gate passage failed to build its runtime geometry.", this);
            yield break;
        }

        Quaternion facingRotation = Quaternion.LookRotation(-direction, Vector3.up);
        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        if (right.sqrMagnitude < 0.001f)
        {
            right = Vector3.right;
        }

        float firstRingDistance = gateDistance + StartClearance;
        float tunnelLength = (RingCount - 1) * RingSpacing;
        float totalTravelDistance = firstRingDistance + tunnelLength + ExitClearance;

        Debug.Log(
            "Psychedelic Gate Passage: built a " + RingCount +
            "-ring neon vortex with " + PaletteCount +
            " animated colours. The passage will sweep through the viewer and clear behind them. " +
            "No imported model, AnimationClip, or Animator is used.",
            this);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = EaseInOutCubic(t);
            float travelled = totalTravelDistance * eased;

            float tunnelRoll = elapsed * 188f;
            float yawWobble = Mathf.Sin(elapsed * 2.15f) * 21f;
            float pitchWobble = Mathf.Cos(elapsed * 1.85f) * 17f;

            transform.position =
                viewerStartPosition +
                direction * (firstRingDistance - travelled) +
                right * Mathf.Sin(elapsed * 1.12f) * 0.22f +
                Vector3.up * Mathf.Cos(elapsed * 1.43f) * 0.16f;

            transform.rotation =
                facingRotation *
                Quaternion.AngleAxis(tunnelRoll, Vector3.forward) *
                Quaternion.Euler(pitchWobble, yawWobble, 0f);

            float wholeTunnelPulse = 1f + Mathf.Sin(elapsed * 3.8f) * 0.085f;
            transform.localScale = Vector3.one * wholeTunnelPulse;

            for (int i = 0; i < rings.Count; i++)
            {
                Transform ring = rings[i];
                if (ring == null)
                {
                    continue;
                }

                float directionSign = i % 2 == 0 ? 1f : -1f;
                float spinSpeed = 165f + i * 26f;
                float spin = directionSign * elapsed * spinSpeed + i * 31f;
                float tiltX = Mathf.Sin(elapsed * 2.45f + i * 0.73f) * 23f;
                float tiltY = Mathf.Cos(elapsed * 2.2f + i * 0.61f) * 19f;
                float ringPulse = 1f + Mathf.Sin(elapsed * 4.6f + i * 0.82f) * 0.11f;

                ring.localRotation =
                    Quaternion.AngleAxis(spin, Vector3.forward) *
                    Quaternion.Euler(tiltX, tiltY, 0f);

                ring.localScale = Vector3.one * ringPulse;
            }

            if (spiralRailsRoot != null)
            {
                float railRoll = -elapsed * 235f;
                float railTilt = Mathf.Sin(elapsed * 1.7f) * 8f;
                spiralRailsRoot.localRotation =
                    Quaternion.AngleAxis(railRoll, Vector3.forward) *
                    Quaternion.Euler(railTilt, 0f, 0f);
                float railPulse = 1f + Mathf.Sin(elapsed * 4.1f + 0.8f) * 0.045f;
                spiralRailsRoot.localScale = Vector3.one * railPulse;
            }

            AnimatePalette(elapsed);
            yield return null;
        }

        transform.localScale = Vector3.one;
        Debug.Log("Psychedelic Gate Passage completely cleared behind the viewer.", this);
    }

    private void BuildTunnel()
    {
        ReleaseOwnedAssets();
        rings.Clear();

        palette = CreateNeonPalette();
        ringMesh = CreateRingMesh();
        spiralMesh = CreateSpiralMesh();

        if (palette == null || ringMesh == null || spiralMesh == null)
        {
            return;
        }

        for (int i = 0; i < RingCount; i++)
        {
            GameObject ringObject = new GameObject(
                "Psychedelic_Neon_Ring_" + (i + 1).ToString("00"));

            ringObject.transform.SetParent(transform, false);
            ringObject.transform.localPosition = new Vector3(0f, 0f, -i * RingSpacing);
            ringObject.transform.localRotation = Quaternion.identity;

            MeshFilter filter = ringObject.AddComponent<MeshFilter>();
            filter.sharedMesh = ringMesh;

            MeshRenderer renderer = ringObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = palette;
            ConfigureRenderer(renderer);

            rings.Add(ringObject.transform);
        }

        GameObject railsObject = new GameObject("Interwoven_Rainbow_Spiral_Rails");
        railsObject.transform.SetParent(transform, false);
        railsObject.transform.localPosition = Vector3.zero;
        railsObject.transform.localRotation = Quaternion.identity;
        spiralRailsRoot = railsObject.transform;

        MeshFilter railsFilter = railsObject.AddComponent<MeshFilter>();
        railsFilter.sharedMesh = spiralMesh;

        MeshRenderer railsRenderer = railsObject.AddComponent<MeshRenderer>();
        railsRenderer.sharedMaterials = palette;
        ConfigureRenderer(railsRenderer);
    }

    private static void ConfigureRenderer(MeshRenderer renderer)
    {
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
    }

    private Mesh CreateRingMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int>[] submeshes = CreateSubmeshLists();

        Vector3[] outer = CreatePolygon(OuterRadius, OuterSegments, 0f);
        Vector3[] middle = CreatePolygon(MiddleRadius, 16, 11.25f);
        Vector3[] inner = CreatePolygon(InnerRadius, 12, 0f);

        AddLoop(outer, 0.145f, 0.17f, 0, vertices, submeshes);
        AddLoop(middle, 0.115f, 0.15f, 2, vertices, submeshes);
        AddLoop(inner, 0.095f, 0.13f, 4, vertices, submeshes);

        for (int i = 0; i < outer.Length; i++)
        {
            int middleIndex = i * middle.Length / outer.Length;
            int middleNext = (middleIndex + 1) % middle.Length;
            int innerIndex = i * inner.Length / outer.Length;
            int innerNext = (innerIndex + 1) % inner.Length;

            AddBeam(outer[i], middle[middleIndex], 0.105f, 0.15f, i,
                vertices, submeshes);
            AddBeam(outer[i], middle[middleNext], 0.075f, 0.13f, i + 3,
                vertices, submeshes);
            AddBeam(middle[middleIndex], inner[innerIndex], 0.085f, 0.135f, i + 2,
                vertices, submeshes);
            AddBeam(middle[middleIndex], inner[innerNext], 0.07f, 0.12f, i + 5,
                vertices, submeshes);
        }

        // Short radial lightning fins make the outer ring flash as it spins.
        for (int i = 0; i < outer.Length; i++)
        {
            Vector3 radial = new Vector3(outer[i].x, outer[i].y, 0f).normalized;
            Vector3 tangent = new Vector3(-radial.y, radial.x, 0f);
            Vector3 tip = outer[i] + radial * 0.38f + tangent * 0.16f;

            AddBeam(outer[i] - tangent * 0.08f, tip, 0.085f, 0.12f, i + 1,
                vertices, submeshes);
        }

        Vector3[] core = CreateStar(0.56f, 0.23f, 20, 7.5f);
        AddLoop(core, 0.075f, 0.12f, 6, vertices, submeshes);

        return BuildMesh("Psychedelic_Neon_Ring_Mesh", vertices, submeshes);
    }

    private Mesh CreateSpiralMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int>[] submeshes = CreateSubmeshLists();

        const int railCount = 12;
        const int stepsPerGap = 10;
        int totalSteps = (RingCount - 1) * stepsPerGap;
        float tunnelLength = (RingCount - 1) * RingSpacing;

        for (int rail = 0; rail < railCount; rail++)
        {
            Vector3 previous = SpiralPoint(
                rail, 0, totalSteps, tunnelLength, OuterRadius * 0.84f, railCount);

            for (int step = 1; step <= totalSteps; step++)
            {
                Vector3 current = SpiralPoint(
                    rail, step, totalSteps, tunnelLength, OuterRadius * 0.84f, railCount);

                AddBeam(previous, current, 0.105f, 0.14f, rail + step / 3,
                    vertices, submeshes);
                previous = current;
            }
        }

        // A second, counter-wound inner helix adds depth and a spinning illusion.
        const int innerRailCount = 8;
        for (int rail = 0; rail < innerRailCount; rail++)
        {
            Vector3 previous = SpiralPoint(
                rail, 0, totalSteps, tunnelLength, InnerRadius * 0.82f, -innerRailCount);

            for (int step = 1; step <= totalSteps; step++)
            {
                Vector3 current = SpiralPoint(
                    rail, step, totalSteps, tunnelLength, InnerRadius * 0.82f, -innerRailCount);

                AddBeam(previous, current, 0.065f, 0.10f, rail + step + 4,
                    vertices, submeshes);
                previous = current;
            }
        }

        return BuildMesh("Psychedelic_Rainbow_Spiral_Rails_Mesh", vertices, submeshes);
    }

    private static Vector3 SpiralPoint(
        int rail,
        int step,
        int totalSteps,
        float tunnelLength,
        float radius,
        int railCount)
    {
        float t = totalSteps <= 0 ? 0f : (float)step / totalSteps;
        float angle = t * Mathf.PI * 2f * 3.6f +
                      rail * Mathf.PI * 2f / Mathf.Abs((float)railCount);

        if (railCount < 0)
        {
            angle = -angle;
        }

        return new Vector3(
            Mathf.Cos(angle) * radius,
            Mathf.Sin(angle) * radius,
            -t * tunnelLength);
    }

    private static Vector3[] CreatePolygon(float radius, int segments, float phaseDegrees)
    {
        Vector3[] points = new Vector3[segments];

        for (int i = 0; i < segments; i++)
        {
            float angle = (phaseDegrees + i * (360f / segments)) * Mathf.Deg2Rad;
            points[i] = new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius,
                0f);
        }

        return points;
    }

    private static Vector3[] CreateStar(
        float outerRadius,
        float innerRadius,
        int pointCount,
        float phaseDegrees)
    {
        Vector3[] points = new Vector3[pointCount];

        for (int i = 0; i < pointCount; i++)
        {
            float radius = i % 2 == 0 ? outerRadius : innerRadius;
            float angle = (phaseDegrees + i * (360f / pointCount)) * Mathf.Deg2Rad;
            points[i] = new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius,
                0f);
        }

        return points;
    }

    private static void AddLoop(
        Vector3[] points,
        float width,
        float depth,
        int paletteOffset,
        List<Vector3> vertices,
        List<int>[] submeshes)
    {
        for (int i = 0; i < points.Length; i++)
        {
            AddBeam(points[i], points[(i + 1) % points.Length],
                width, depth, paletteOffset + i, vertices, submeshes);
        }
    }

    private static void AddBeam(
        Vector3 start,
        Vector3 end,
        float width,
        float depth,
        int paletteIndex,
        List<Vector3> vertices,
        List<int>[] submeshes)
    {
        Vector3 axis = end - start;
        if (axis.sqrMagnitude < 0.000001f)
        {
            return;
        }

        axis.Normalize();

        Vector3 side = Vector3.Cross(axis, Vector3.forward);
        if (side.sqrMagnitude < 0.001f)
        {
            side = Vector3.Cross(axis, Vector3.up);
        }

        side = side.normalized * (width * 0.5f);
        Vector3 depthAxis = Vector3.Cross(axis, side.normalized).normalized * (depth * 0.5f);

        int first = vertices.Count;
        vertices.Add(start - side - depthAxis);
        vertices.Add(start + side - depthAxis);
        vertices.Add(start + side + depthAxis);
        vertices.Add(start - side + depthAxis);
        vertices.Add(end - side - depthAxis);
        vertices.Add(end + side - depthAxis);
        vertices.Add(end + side + depthAxis);
        vertices.Add(end - side + depthAxis);

        List<int> target = submeshes[Mathf.Abs(paletteIndex) % PaletteCount];

        AddQuad(target, first + 0, first + 1, first + 5, first + 4);
        AddQuad(target, first + 3, first + 7, first + 6, first + 2);
        AddQuad(target, first + 1, first + 2, first + 6, first + 5);
        AddQuad(target, first + 0, first + 4, first + 7, first + 3);
        AddQuad(target, first + 4, first + 5, first + 6, first + 7);
        AddQuad(target, first + 0, first + 3, first + 2, first + 1);
    }

    private static void AddQuad(List<int> triangles, int a, int b, int c, int d)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
        triangles.Add(a);
        triangles.Add(c);
        triangles.Add(d);
    }

    private static List<int>[] CreateSubmeshLists()
    {
        List<int>[] submeshes = new List<int>[PaletteCount];

        for (int i = 0; i < submeshes.Length; i++)
        {
            submeshes[i] = new List<int>();
        }

        return submeshes;
    }

    private static Mesh BuildMesh(
        string meshName,
        List<Vector3> vertices,
        List<int>[] submeshes)
    {
        Mesh mesh = new Mesh
        {
            name = meshName,
            indexFormat = vertices.Count > 65000
                ? IndexFormat.UInt32
                : IndexFormat.UInt16
        };

        mesh.SetVertices(vertices);
        mesh.subMeshCount = PaletteCount;

        for (int i = 0; i < PaletteCount; i++)
        {
            mesh.SetTriangles(submeshes[i], i, false);
        }

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private Material[] CreateNeonPalette()
    {
        Shader shader =
            Shader.Find("Universal Render Pipeline/Lit") ??
            Shader.Find("Standard") ??
            Shader.Find("Unlit/Color");

        if (shader == null)
        {
            Debug.LogError("No supported shader was found for the psychedelic passage.", this);
            return null;
        }

        Color[] colors =
        {
            Color.HSVToRGB(0.00f, 0.95f, 1f),
            Color.HSVToRGB(0.10f, 0.95f, 1f),
            Color.HSVToRGB(0.18f, 0.95f, 1f),
            Color.HSVToRGB(0.32f, 0.95f, 1f),
            Color.HSVToRGB(0.49f, 0.95f, 1f),
            Color.HSVToRGB(0.60f, 0.95f, 1f),
            Color.HSVToRGB(0.76f, 0.95f, 1f),
            Color.HSVToRGB(0.90f, 0.95f, 1f)
        };

        Material[] result = new Material[PaletteCount];

        for (int i = 0; i < PaletteCount; i++)
        {
            Material material = new Material(shader)
            {
                name = "Psychedelic_Neon_" + i.ToString("00"),
                enableInstancing = true
            };

            SetMaterialColor(material, colors[i]);
            ownedMaterials.Add(material);
            result[i] = material;
        }

        return result;
    }

    private void AnimatePalette(float elapsed)
    {
        if (palette == null)
        {
            return;
        }

        float hueShift = elapsed * 0.24f;

        for (int i = 0; i < palette.Length; i++)
        {
            if (palette[i] == null)
            {
                continue;
            }

            float hue = Mathf.Repeat(i / (float)PaletteCount + hueShift, 1f);
            Color color = Color.HSVToRGB(hue, 0.96f, 1f);
            SetMaterialColor(palette[i], color);
        }
    }

    private static void SetMaterialColor(Material material, Color color)
    {
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        if (material.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", 0.12f);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.82f);
        }

        if (material.HasProperty("_Glossiness"))
        {
            material.SetFloat("_Glossiness", 0.82f);
        }

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 3.8f);
        }
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f
            ? 4f * t * t * t
            : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
    }

    private void ReleaseOwnedAssets()
    {
        if (ringMesh != null)
        {
            DestroyOwnedObject(ringMesh);
            ringMesh = null;
        }

        if (spiralMesh != null)
        {
            DestroyOwnedObject(spiralMesh);
            spiralMesh = null;
        }

        for (int i = 0; i < ownedMaterials.Count; i++)
        {
            DestroyOwnedObject(ownedMaterials[i]);
        }

        ownedMaterials.Clear();
        palette = null;
        spiralRailsRoot = null;
    }

    private static void DestroyOwnedObject(Object ownedObject)
    {
        if (ownedObject == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Object.Destroy(ownedObject);
        }
        else
        {
            Object.DestroyImmediate(ownedObject);
        }
    }

    private void OnDestroy()
    {
        ReleaseOwnedAssets();
        rings.Clear();
    }
}
