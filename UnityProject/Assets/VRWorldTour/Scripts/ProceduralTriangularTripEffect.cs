using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds and animates the complete Triangular Trip effect at runtime.
/// Each layer is a real 3D triangular lattice made from prism beams; there
/// are no imported meshes, materials, animation clips, or Animator components.
/// </summary>
[DisallowMultipleComponent]
public sealed class ProceduralTriangularTripEffect : MonoBehaviour
{
    private const int FrameCount = 7;
    private const float FrameSpacing = 1.12f;
    private const float ApproachDistanceBeyondGate = 3.25f;
    private const float ClearDistanceBehindViewer = 4.75f;

    private const float OuterRadius = 2.42f;
    private const float MiddleRadius = 1.68f;
    private const float InnerRadius = 0.94f;
    private const float VerticalOffset = -0.62f;

    private readonly List<Transform> frames = new List<Transform>();

    private Mesh sharedFrameMesh;
    private Material primaryMaterial;
    private Material accentMaterial;

    /// <summary>
    /// Creates seven distinct triangular frames and moves the complete sequence
    /// from beyond the selected gate, through the original headset position,
    /// and far enough behind the viewer that every layer fully clears.
    /// </summary>
    public IEnumerator Play(
        Vector3 viewerStartPosition,
        Vector3 direction,
        float gateDistance,
        float duration)
    {
        if (direction.sqrMagnitude < 0.001f)
        {
            Debug.LogError("Procedural Triangular Trip received an invalid travel direction.", this);
            yield break;
        }

        direction.Normalize();
        duration = Mathf.Max(0.1f, duration);
        gateDistance = Mathf.Max(0.75f, gateDistance);

        BuildGeometry();

        if (frames.Count != FrameCount || sharedFrameMesh == null ||
            primaryMaterial == null || accentMaterial == null)
        {
            Debug.LogError("Procedural Triangular Trip could not build its geometry or materials.", this);
            yield break;
        }

        Quaternion baseRotation = Quaternion.LookRotation(-direction, Vector3.up);
        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;

        float firstFrameStartDistance = gateDistance + ApproachDistanceBeyondGate;
        float farthestFrameStartDistance =
            firstFrameStartDistance + (FrameCount - 1) * FrameSpacing;

        // The final layer must travel all the way behind the viewer before
        // the effect is removed. This prevents the tail of the tunnel vanishing
        // in front of the headset.
        float totalTravelDistance =
            farthestFrameStartDistance + ClearDistanceBehindViewer;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float normalizedTime = Mathf.Clamp01(elapsed / duration);
            float easedTime = normalizedTime * normalizedTime * (3f - 2f * normalizedTime);
            float distanceTravelled = totalTravelDistance * easedTime;

            for (int i = 0; i < frames.Count; i++)
            {
                Transform frame = frames[i];
                if (frame == null)
                {
                    continue;
                }

                float frameStartDistance = firstFrameStartDistance + i * FrameSpacing;
                float currentDistance = frameStartDistance - distanceTravelled;

                float lateralDrift =
                    Mathf.Sin(elapsed * 1.35f + i * 0.72f) * 0.055f;

                frame.position =
                    viewerStartPosition +
                    direction * currentDistance +
                    right * lateralDrift;

                float spinDirection = i % 2 == 0 ? 1f : -1f;
                float spinAngle =
                    i * 13f +
                    spinDirection * (elapsed * 22f +
                    Mathf.Sin(elapsed * 0.75f + i * 0.61f) * 4f);

                float tiltAngle = Mathf.Sin(elapsed * 1.65f + i * 0.58f) * 3.5f;

                Quaternion spin = Quaternion.AngleAxis(spinAngle, -direction);
                Quaternion tilt = Quaternion.AngleAxis(tiltAngle, baseRotation * Vector3.right);

                frame.rotation = spin * tilt * baseRotation;

                float scalePulse =
                    1f + Mathf.Sin(elapsed * 2.05f + i * 0.67f) * 0.035f;

                frame.localScale = Vector3.one * scalePulse;
            }

            yield return null;
        }
    }

    private void BuildGeometry()
    {
        ReleaseOwnedAssets();
        frames.Clear();

        sharedFrameMesh = CreateTriangularLatticeMesh();
        primaryMaterial = CreateMaterial(
            "TriangularTrip_Cyan",
            new Color(0.10f, 0.78f, 1.00f, 1f),
            1.25f);

        accentMaterial = CreateMaterial(
            "TriangularTrip_Amber",
            new Color(1.00f, 0.48f, 0.13f, 1f),
            1.10f);

        if (sharedFrameMesh == null || primaryMaterial == null || accentMaterial == null)
        {
            return;
        }

        for (int i = 0; i < FrameCount; i++)
        {
            GameObject frameObject = new GameObject(
                "Procedural_Triangle_Layer_" + (i + 1).ToString("00"));

            frameObject.transform.SetParent(transform, false);
            frameObject.layer = gameObject.layer;

            MeshFilter filter = frameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = sharedFrameMesh;

            MeshRenderer meshRenderer = frameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterials = new[] { primaryMaterial, accentMaterial };
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            frames.Add(frameObject.transform);
        }
    }

    private static Mesh CreateTriangularLatticeMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> primaryTriangles = new List<int>();
        List<int> accentTriangles = new List<int>();

        Vector3[] outer = CreateTriangle(OuterRadius, VerticalOffset, 0f);
        Vector3[] middle = CreateTriangle(MiddleRadius, VerticalOffset, 60f);
        Vector3[] inner = CreateTriangle(InnerRadius, VerticalOffset, 0f);

        AddTriangleLoop(
            outer, 0.15f, 0.26f, 0,
            vertices, primaryTriangles, accentTriangles);

        AddTriangleLoop(
            middle, 0.115f, 0.22f, 1,
            vertices, primaryTriangles, accentTriangles);

        AddTriangleLoop(
            inner, 0.085f, 0.18f, 0,
            vertices, primaryTriangles, accentTriangles);

        // The connecting beams make the frames read as nested triangular
        // structures rather than rounded arches or simple flat outlines.
        for (int i = 0; i < 3; i++)
        {
            int next = (i + 1) % 3;

            AddBeam(
                outer[i], middle[i],
                0.075f, 0.18f, 1,
                vertices, primaryTriangles, accentTriangles);

            AddBeam(
                outer[i], middle[next],
                0.060f, 0.16f, 0,
                vertices, primaryTriangles, accentTriangles);

            AddBeam(
                middle[i], inner[i],
                0.065f, 0.16f, 1,
                vertices, primaryTriangles, accentTriangles);

            AddBeam(
                middle[i], inner[next],
                0.055f, 0.14f, 0,
                vertices, primaryTriangles, accentTriangles);
        }

        Mesh mesh = new Mesh
        {
            name = "Procedural_TriangularTrip_Frame_Mesh"
        };

        mesh.SetVertices(vertices);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(primaryTriangles, 0, false);
        mesh.SetTriangles(accentTriangles, 1, false);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private static Vector3[] CreateTriangle(float radius, float verticalOffset, float rotationDegrees)
    {
        Vector3[] points = new Vector3[3];

        for (int i = 0; i < 3; i++)
        {
            float angle =
                (90f + rotationDegrees + i * 120f) * Mathf.Deg2Rad;

            points[i] = new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius + verticalOffset,
                0f);
        }

        return points;
    }

    private static void AddTriangleLoop(
        Vector3[] points,
        float beamWidth,
        float beamDepth,
        int materialIndex,
        List<Vector3> vertices,
        List<int> primaryTriangles,
        List<int> accentTriangles)
    {
        for (int i = 0; i < points.Length; i++)
        {
            AddBeam(
                points[i],
                points[(i + 1) % points.Length],
                beamWidth,
                beamDepth,
                materialIndex,
                vertices,
                primaryTriangles,
                accentTriangles);
        }
    }

    private static void AddBeam(
        Vector3 start,
        Vector3 end,
        float width,
        float depth,
        int materialIndex,
        List<Vector3> vertices,
        List<int> primaryTriangles,
        List<int> accentTriangles)
    {
        Vector3 direction = (end - start).normalized;
        Vector3 side = Vector3.Cross(Vector3.forward, direction).normalized * (width * 0.5f);
        Vector3 depthOffset = Vector3.forward * (depth * 0.5f);

        int first = vertices.Count;

        // Eight corners of a rectangular prism running between start and end.
        vertices.Add(start - side - depthOffset); // 0
        vertices.Add(start + side - depthOffset); // 1
        vertices.Add(start + side + depthOffset); // 2
        vertices.Add(start - side + depthOffset); // 3
        vertices.Add(end - side - depthOffset);   // 4
        vertices.Add(end + side - depthOffset);   // 5
        vertices.Add(end + side + depthOffset);   // 6
        vertices.Add(end - side + depthOffset);   // 7

        List<int> target = materialIndex == 0
            ? primaryTriangles
            : accentTriangles;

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

    private static Material CreateMaterial(string materialName, Color color, float emissionStrength)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader == null)
        {
            Debug.LogError("No supported Unity shader was found for the procedural Triangular Trip material.");
            return null;
        }

        Material material = new Material(shader)
        {
            name = materialName,
            enableInstancing = true
        };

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
            material.SetFloat("_Metallic", 0.22f);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.72f);
        }

        if (material.HasProperty("_Glossiness"))
        {
            material.SetFloat("_Glossiness", 0.72f);
        }

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emissionStrength);
        }

        return material;
    }

    private void ReleaseOwnedAssets()
    {
        if (sharedFrameMesh != null)
        {
            DestroyOwnedObject(sharedFrameMesh);
            sharedFrameMesh = null;
        }

        if (primaryMaterial != null)
        {
            DestroyOwnedObject(primaryMaterial);
            primaryMaterial = null;
        }

        if (accentMaterial != null)
        {
            DestroyOwnedObject(accentMaterial);
            accentMaterial = null;
        }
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
        frames.Clear();
    }
}
