using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Runtime-generated immersive gate vortex.
/// The gate itself is left untouched. A portal halo ignites at the selected gate,
/// a deep spiral tunnel unfolds, then the complete structure sweeps through and
/// clears behind the tracked XR player. No imported model, clip, or Animator.
/// </summary>
[DisallowMultipleComponent]
public sealed class ProceduralPsychedelicGatePassage : MonoBehaviour
{
    private const int RingCount = 17;
    private const int PaletteCount = 8;
    private const int OuterSegments = 36;
    private const float RingSpacing = 0.92f;
    private const float OuterRadius = 2.85f;
    private const float MiddleRadius = 2.02f;
    private const float InnerRadius = 1.10f;
    private const float StartClearance = 0.22f;
    private const float ExitClearance = 7.2f;
    private const float GateIgnitionFraction = 0.14f;

    private readonly List<Transform> rings = new List<Transform>();
    private readonly List<Material> ownedMaterials = new List<Material>();

    private Mesh ringMesh;
    private Mesh spiralMesh;
    private Mesh gateHaloMesh;
    private Mesh sparkMesh;
    private Material[] palette;
    private Transform spiralRailsRoot;
    private Transform gateHaloRoot;
    private Transform energySparksRoot;

    public IEnumerator Play(
        Vector3 viewerStartPosition,
        Vector3 direction,
        float gateDistance,
        float duration,
        System.Func<bool> videoReadyToReveal)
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

        if (rings.Count != RingCount ||
            ringMesh == null ||
            spiralMesh == null ||
            gateHaloMesh == null ||
            sparkMesh == null ||
            palette == null)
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

        // Hold the tunnel around the player, not behind them, until the destination
        // decoder has prepared and rendered its first 360-degree frame.
        const float HoldProgress = 0.38f;
        float exitRevealSeconds = Mathf.Clamp(duration * 0.20f, 1.1f, 1.65f);
        float elapsed = 0f;
        float heldExitElapsed = 0f;
        bool isHoldingForVideo = false;

        Debug.Log(
            "Psychedelic Gate Passage: the vortex will remain wrapped around the viewer " +
            "until the destination video is prepared, playing, and has produced its first frame.",
            this);

        while (true)
        {
            float deltaTime = Time.unscaledDeltaTime;
            elapsed += deltaTime;

            float scheduledProgress = Mathf.Clamp01(elapsed / duration);
            float t;

            if (!isHoldingForVideo)
            {
                if (videoReadyToReveal != null &&
                    scheduledProgress >= HoldProgress &&
                    !videoReadyToReveal())
                {
                    isHoldingForVideo = true;
                    t = HoldProgress;
                    Debug.Log(
                        "Psychedelic Gate Passage is holding around the player while the 360 video prepares.",
                        this);
                }
                else
                {
                    t = scheduledProgress;
                }
            }
            else if (videoReadyToReveal())
            {
                heldExitElapsed += deltaTime;
                t = Mathf.Lerp(
                    HoldProgress,
                    1f,
                    Mathf.Clamp01(heldExitElapsed / exitRevealSeconds));
            }
            else
            {
                t = HoldProgress;
            }

            float ignition = Mathf.Clamp01(t / GateIgnitionFraction);
            float deployment = EaseOutCubic(ignition);

            float travelT = Mathf.Clamp01(
                (t - GateIgnitionFraction) / (1f - GateIgnitionFraction));
            float travelled = totalTravelDistance * EaseInOutCubic(travelT);

            float tunnelRoll = elapsed * 232f;
            float yawWobble = Mathf.Sin(elapsed * 2.25f) * 24f;
            float pitchWobble = Mathf.Cos(elapsed * 1.95f) * 19f;

            transform.position =
                viewerStartPosition +
                direction * (firstRingDistance - travelled) +
                right * Mathf.Sin(elapsed * 1.12f) * 0.14f +
                Vector3.up * Mathf.Cos(elapsed * 1.43f) * 0.10f;

            transform.rotation =
                facingRotation *
                Quaternion.AngleAxis(tunnelRoll, Vector3.forward) *
                Quaternion.Euler(pitchWobble, yawWobble, 0f);

            float wholeTunnelPulse = 1f + Mathf.Sin(elapsed * 4.15f) * 0.065f;
            float depthExpansion = Mathf.Lerp(0.055f, 1f, deployment);
            transform.localScale = new Vector3(
                wholeTunnelPulse,
                wholeTunnelPulse,
                depthExpansion);

            if (gateHaloRoot != null)
            {
                float haloPulse = 1f + Mathf.Sin(elapsed * 5.2f) * 0.075f;
                float haloReveal = Mathf.Lerp(0.10f, 1.12f, deployment);
                gateHaloRoot.localScale = Vector3.one * haloReveal * haloPulse;
                gateHaloRoot.localRotation =
                    Quaternion.AngleAxis(elapsed * 275f, Vector3.forward) *
                    Quaternion.Euler(
                        Mathf.Sin(elapsed * 2.6f) * 12f,
                        Mathf.Cos(elapsed * 2.1f) * 10f,
                        0f);
            }

            for (int i = 0; i < rings.Count; i++)
            {
                Transform ring = rings[i];
                if (ring == null)
                {
                    continue;
                }

                float directionSign = i % 2 == 0 ? 1f : -1f;
                float spinSpeed = 190f + i * 29f;
                float spin = directionSign * elapsed * spinSpeed + i * 31f;
                float tiltX = Mathf.Sin(elapsed * 2.55f + i * 0.73f) * 25f;
                float tiltY = Mathf.Cos(elapsed * 2.28f + i * 0.61f) * 21f;
                float ringPulse = 1f + Mathf.Sin(elapsed * 4.9f + i * 0.82f) * 0.095f;

                ring.localRotation =
                    Quaternion.AngleAxis(spin, Vector3.forward) *
                    Quaternion.Euler(tiltX, tiltY, 0f);

                ring.localScale = Vector3.one * ringPulse;
            }

            if (spiralRailsRoot != null)
            {
                float railRoll = -elapsed * 286f;
                float railTilt = Mathf.Sin(elapsed * 1.85f) * 10f;
                spiralRailsRoot.localRotation =
                    Quaternion.AngleAxis(railRoll, Vector3.forward) *
                    Quaternion.Euler(railTilt, 0f, 0f);

                float railPulse = 1f + Mathf.Sin(elapsed * 4.35f + 0.8f) * 0.055f;
                spiralRailsRoot.localScale = Vector3.one * railPulse;
            }

            if (energySparksRoot != null)
            {
                energySparksRoot.localRotation =
                    Quaternion.AngleAxis(elapsed * 118f, Vector3.forward) *
                    Quaternion.Euler(
                        Mathf.Sin(elapsed * 1.65f) * 7f,
                        Mathf.Cos(elapsed * 1.8f) * 8f,
                        0f);
                energySparksRoot.localScale =
                    Vector3.one * (1f + Mathf.Sin(elapsed * 6.1f) * 0.045f);
            }

            AnimatePalette(elapsed);

            bool canFinish = videoReadyToReveal == null || videoReadyToReveal();
            if (canFinish && t >= 1f)
            {
                break;
            }

            // When no video gate is supplied (isolated editor preview), preserve
            // the fixed-duration behaviour.
            if (videoReadyToReveal == null && elapsed >= duration)
            {
                break;
            }

            yield return null;
        }

        transform.localScale = Vector3.one;
        Debug.Log(
            "Psychedelic Gate Passage cleared behind the viewer after the destination video was ready.",
            this);
    }

    private void BuildTunnel()
    {
        ReleaseOwnedAssets();
        rings.Clear();

        palette = CreateNeonPalette();
        ringMesh = CreateRingMesh();
        spiralMesh = CreateSpiralMesh();
        gateHaloMesh = CreateGateHaloMesh();
        sparkMesh = CreateSparkMesh();

        if (palette == null ||
            ringMesh == null ||
            spiralMesh == null ||
            gateHaloMesh == null ||
            sparkMesh == null)
        {
            return;
        }

        // One material per ring keeps the Quest draw-call count low while the
        // alternating shared rainbow palette still colours the tunnel by depth.
        for (int i = 0; i < RingCount; i++)
        {
            GameObject ringObject = new GameObject(
                "Vortex_Ring_" + (i + 1).ToString("00"));

            ringObject.transform.SetParent(transform, false);
            ringObject.transform.localPosition =
                new Vector3(0f, 0f, -i * RingSpacing);
            ringObject.transform.localRotation = Quaternion.identity;

            MeshFilter filter = ringObject.AddComponent<MeshFilter>();
            filter.sharedMesh = ringMesh;

            MeshRenderer renderer = ringObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = palette[i % PaletteCount];
            ConfigureRenderer(renderer);

            rings.Add(ringObject.transform);
        }

        GameObject railsObject = new GameObject("Counter_Rotating_Spiral_Ribbons_And_Rails");
        railsObject.transform.SetParent(transform, false);
        railsObject.transform.localPosition = Vector3.zero;
        railsObject.transform.localRotation = Quaternion.identity;
        spiralRailsRoot = railsObject.transform;

        MeshFilter railsFilter = railsObject.AddComponent<MeshFilter>();
        railsFilter.sharedMesh = spiralMesh;

        MeshRenderer railsRenderer = railsObject.AddComponent<MeshRenderer>();
        railsRenderer.sharedMaterials = palette;
        ConfigureRenderer(railsRenderer);

        GameObject haloObject = new GameObject("Gate_Ignition_Halo");
        haloObject.transform.SetParent(transform, false);
        haloObject.transform.localPosition = new Vector3(0f, 0f, StartClearance);
        haloObject.transform.localRotation = Quaternion.identity;
        gateHaloRoot = haloObject.transform;

        MeshFilter haloFilter = haloObject.AddComponent<MeshFilter>();
        haloFilter.sharedMesh = gateHaloMesh;

        MeshRenderer haloRenderer = haloObject.AddComponent<MeshRenderer>();
        haloRenderer.sharedMaterial = palette[0];
        ConfigureRenderer(haloRenderer);

        GameObject sparksObject = new GameObject("Vortex_Energy_Streaks");
        sparksObject.transform.SetParent(transform, false);
        sparksObject.transform.localPosition = Vector3.zero;
        sparksObject.transform.localRotation = Quaternion.identity;
        energySparksRoot = sparksObject.transform;

        MeshFilter sparksFilter = sparksObject.AddComponent<MeshFilter>();
        sparksFilter.sharedMesh = sparkMesh;

        MeshRenderer sparksRenderer = sparksObject.AddComponent<MeshRenderer>();
        sparksRenderer.sharedMaterial = palette[5];
        ConfigureRenderer(sparksRenderer);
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
        List<int>[] submeshes = CreateSubmeshLists(1);

        Vector3[] outer = CreatePolygon(OuterRadius, OuterSegments, 0f);
        Vector3[] middle = CreatePolygon(MiddleRadius, 24, 7.5f);
        Vector3[] inner = CreatePolygon(InnerRadius, 16, 0f);

        AddLoop(outer, 0.18f, 0.22f, 0, vertices, submeshes);
        AddLoop(middle, 0.145f, 0.18f, 0, vertices, submeshes);
        AddLoop(inner, 0.12f, 0.15f, 0, vertices, submeshes);

        for (int i = 0; i < outer.Length; i++)
        {
            int middleIndex = i * middle.Length / outer.Length;
            int middleNext = (middleIndex + 1) % middle.Length;
            int innerIndex = i * inner.Length / outer.Length;
            int innerNext = (innerIndex + 1) % inner.Length;

            AddBeam(outer[i], middle[middleIndex], 0.12f, 0.17f, 0,
                vertices, submeshes);
            AddBeam(outer[i], middle[middleNext], 0.085f, 0.14f, 0,
                vertices, submeshes);
            AddBeam(middle[middleIndex], inner[innerIndex], 0.10f, 0.15f, 0,
                vertices, submeshes);
            AddBeam(middle[middleIndex], inner[innerNext], 0.08f, 0.13f, 0,
                vertices, submeshes);
        }

        // Alternating outer spikes create a strong kinetic silhouette as the
        // large rings rotate in opposite directions.
        for (int i = 0; i < outer.Length; i += 2)
        {
            Vector3 radial = new Vector3(outer[i].x, outer[i].y, 0f).normalized;
            Vector3 tangent = new Vector3(-radial.y, radial.x, 0f);
            Vector3 tip = outer[i] + radial * 0.46f + tangent * 0.18f;

            AddBeam(outer[i] - tangent * 0.10f, tip, 0.095f, 0.13f, 0,
                vertices, submeshes);
        }

        Vector3[] core = CreateStar(0.68f, 0.27f, 24, 7.5f);
        AddLoop(core, 0.09f, 0.14f, 0, vertices, submeshes);

        return BuildMesh("Vortex_Ring_Geometry", vertices, submeshes);
    }

    private Mesh CreateGateHaloMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int>[] submeshes = CreateSubmeshLists(1);

        Vector3[] outer = CreatePolygon(OuterRadius * 1.015f, 64, 0f);
        Vector3[] middle = CreatePolygon(MiddleRadius * 1.03f, 48, 3.75f);
        Vector3[] inner = CreatePolygon(InnerRadius * 1.08f, 36, 0f);

        AddLoop(outer, 0.22f, 0.25f, 0, vertices, submeshes);
        AddLoop(middle, 0.17f, 0.20f, 0, vertices, submeshes);
        AddLoop(inner, 0.135f, 0.17f, 0, vertices, submeshes);

        for (int i = 0; i < 24; i++)
        {
            int outerIndex = i * outer.Length / 24;
            int middleIndex = i * middle.Length / 24;
            int innerIndex = i * inner.Length / 24;

            AddBeam(outer[outerIndex], middle[middleIndex],
                0.11f, 0.16f, 0, vertices, submeshes);
            AddBeam(middle[middleIndex], inner[innerIndex],
                0.09f, 0.14f, 0, vertices, submeshes);
        }

        Vector3[] core = CreateStar(0.72f, 0.30f, 28, 0f);
        AddLoop(core, 0.10f, 0.14f, 0, vertices, submeshes);

        return BuildMesh("Gate_Ignition_Halo_Geometry", vertices, submeshes);
    }

    private Mesh CreateSpiralMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int>[] submeshes = CreateSubmeshLists(PaletteCount);

        const int outerRailCount = 12;
        const int stepsPerGap = 12;
        int totalSteps = (RingCount - 1) * stepsPerGap;
        float tunnelLength = (RingCount - 1) * RingSpacing;

        // Twelve outer rails and eight counter-wound inner rails.
        for (int rail = 0; rail < outerRailCount; rail++)
        {
            Vector3 previous = SpiralPoint(
                rail, 0, totalSteps, tunnelLength, OuterRadius * 0.86f, outerRailCount);

            for (int step = 1; step <= totalSteps; step++)
            {
                Vector3 current = SpiralPoint(
                    rail, step, totalSteps, tunnelLength, OuterRadius * 0.86f, outerRailCount);

                AddBeam(previous, current, 0.12f, 0.16f, rail + step / 3,
                    vertices, submeshes);
                previous = current;
            }
        }

        const int innerRailCount = 8;
        for (int rail = 0; rail < innerRailCount; rail++)
        {
            Vector3 previous = SpiralPoint(
                rail, 0, totalSteps, tunnelLength, InnerRadius * 0.82f, -innerRailCount);

            for (int step = 1; step <= totalSteps; step++)
            {
                Vector3 current = SpiralPoint(
                    rail, step, totalSteps, tunnelLength, InnerRadius * 0.82f, -innerRailCount);

                AddBeam(previous, current, 0.078f, 0.12f, rail + step + 4,
                    vertices, submeshes);
                previous = current;
            }
        }

        // Eight broad twisting ribbons fill the gaps between the rods. Their
        // counter-wound rotation makes the inside of the tunnel feel layered.
        const int ribbonCount = 8;
        const float ribbonWidth = 0.31f;

        for (int rail = 0; rail < ribbonCount; rail++)
        {
            Vector3 previousCenter = SpiralPoint(
                rail, 0, totalSteps, tunnelLength, MiddleRadius * 0.91f, ribbonCount);
            Vector3 previousRadial = new Vector3(
                previousCenter.x, previousCenter.y, 0f).normalized;
            Vector3 previousTangent = new Vector3(
                -previousRadial.y, previousRadial.x, 0f);

            Vector3 previousLeft = previousCenter + previousTangent * (ribbonWidth * 0.5f);
            Vector3 previousRight = previousCenter - previousTangent * (ribbonWidth * 0.5f);

            for (int step = 1; step <= totalSteps; step++)
            {
                Vector3 currentCenter = SpiralPoint(
                    rail, step, totalSteps, tunnelLength, MiddleRadius * 0.91f, ribbonCount);
                Vector3 currentRadial = new Vector3(
                    currentCenter.x, currentCenter.y, 0f).normalized;
                Vector3 currentTangent = new Vector3(
                    -currentRadial.y, currentRadial.x, 0f);

                Vector3 currentLeft = currentCenter + currentTangent * (ribbonWidth * 0.5f);
                Vector3 currentRight = currentCenter - currentTangent * (ribbonWidth * 0.5f);

                AddRibbonSegment(
                    previousLeft,
                    previousRight,
                    currentRight,
                    currentLeft,
                    rail + step / 2,
                    vertices,
                    submeshes);

                previousLeft = currentLeft;
                previousRight = currentRight;
            }
        }

        return BuildMesh("Counter_Wound_Rainbow_Spiral_Geometry", vertices, submeshes);
    }

    private Mesh CreateSparkMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int>[] submeshes = CreateSubmeshLists(1);

        const int sparkCount = 148;
        float tunnelLength = (RingCount - 1) * RingSpacing;

        for (int i = 0; i < sparkCount; i++)
        {
            float angle = Hash01(i * 2.17f + 1.3f) * Mathf.PI * 2f;
            float depth = Hash01(i * 4.73f + 8.1f) * tunnelLength;
            float radius = Mathf.Lerp(
                InnerRadius * 0.72f,
                OuterRadius * 0.78f,
                Hash01(i * 7.31f + 2.9f));

            Vector3 center = new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius,
                -depth);

            float length = Mathf.Lerp(0.12f, 0.48f, Hash01(i * 3.91f + 5.7f));
            Vector3 start = center + Vector3.forward * (length * 0.5f);
            Vector3 end = center - Vector3.forward * (length * 0.5f);

            AddBeam(
                start,
                end,
                Mathf.Lerp(0.018f, 0.04f, Hash01(i * 9.13f + 6.4f)),
                0.025f,
                0,
                vertices,
                submeshes);
        }

        return BuildMesh("Vortex_Energy_Streaks_Geometry", vertices, submeshes);
    }

    private static void AddRibbonSegment(
        Vector3 previousLeft,
        Vector3 previousRight,
        Vector3 currentRight,
        Vector3 currentLeft,
        int paletteIndex,
        List<Vector3> vertices,
        List<int>[] submeshes)
    {
        int first = vertices.Count;
        vertices.Add(previousLeft);
        vertices.Add(previousRight);
        vertices.Add(currentRight);
        vertices.Add(currentLeft);

        List<int> target = submeshes[Mathf.Abs(paletteIndex) % submeshes.Length];

        // Both windings make the ribbon visible from inside and outside the tunnel.
        AddQuad(target, first, first + 1, first + 2, first + 3);
        AddQuad(target, first + 3, first + 2, first + 1, first);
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
        float angle = t * Mathf.PI * 2f * 4.4f +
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
            AddBeam(
                points[i],
                points[(i + 1) % points.Length],
                width,
                depth,
                paletteOffset + i,
                vertices,
                submeshes);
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
        Vector3 depthAxis =
            Vector3.Cross(axis, side.normalized).normalized * (depth * 0.5f);

        int first = vertices.Count;
        vertices.Add(start - side - depthAxis);
        vertices.Add(start + side - depthAxis);
        vertices.Add(start + side + depthAxis);
        vertices.Add(start - side + depthAxis);
        vertices.Add(end - side - depthAxis);
        vertices.Add(end + side - depthAxis);
        vertices.Add(end + side + depthAxis);
        vertices.Add(end - side + depthAxis);

        List<int> target = submeshes[Mathf.Abs(paletteIndex) % submeshes.Length];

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

    private static List<int>[] CreateSubmeshLists(int count)
    {
        List<int>[] submeshes = new List<int>[count];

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
        mesh.subMeshCount = submeshes.Length;

        for (int i = 0; i < submeshes.Length; i++)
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
            Color.HSVToRGB(0.00f, 0.96f, 1f),
            Color.HSVToRGB(0.09f, 0.96f, 1f),
            Color.HSVToRGB(0.17f, 0.96f, 1f),
            Color.HSVToRGB(0.31f, 0.96f, 1f),
            Color.HSVToRGB(0.48f, 0.96f, 1f),
            Color.HSVToRGB(0.60f, 0.96f, 1f),
            Color.HSVToRGB(0.76f, 0.96f, 1f),
            Color.HSVToRGB(0.90f, 0.96f, 1f)
        };

        Material[] result = new Material[PaletteCount];

        for (int i = 0; i < PaletteCount; i++)
        {
            Material material = new Material(shader)
            {
                name = "Vortex_Neon_Palette_" + i.ToString("00"),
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

        float hueShift = elapsed * 0.31f;

        for (int i = 0; i < palette.Length; i++)
        {
            if (palette[i] == null)
            {
                continue;
            }

            float hue = Mathf.Repeat(i / (float)PaletteCount + hueShift, 1f);
            Color color = Color.HSVToRGB(hue, 0.98f, 1f);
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
            material.SetFloat("_Metallic", 0.05f);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.90f);
        }

        if (material.HasProperty("_Glossiness"))
        {
            material.SetFloat("_Glossiness", 0.90f);
        }

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 4.4f);
        }
    }

    private static float Hash01(float seed)
    {
        float value = Mathf.Sin(seed * 12.9898f + 78.233f) * 43758.5453f;
        return value - Mathf.Floor(value);
    }

    private static float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f
            ? 4f * t * t * t
            : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
    }

    private void ReleaseOwnedAssets()
    {
        DestroyOwnedObject(ringMesh);
        DestroyOwnedObject(spiralMesh);
        DestroyOwnedObject(gateHaloMesh);
        DestroyOwnedObject(sparkMesh);

        ringMesh = null;
        spiralMesh = null;
        gateHaloMesh = null;
        sparkMesh = null;

        for (int i = 0; i < ownedMaterials.Count; i++)
        {
            DestroyOwnedObject(ownedMaterials[i]);
        }

        ownedMaterials.Clear();
        palette = null;
        spiralRailsRoot = null;
        gateHaloRoot = null;
        energySparksRoot = null;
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
