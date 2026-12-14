using UnityEngine;

/// <summary>Slow rotation and bobbing for the hub's decorative landmarks.</summary>
[DisallowMultipleComponent]
public sealed class WorldTourHubSpin : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(0f, 8f, 0f);
    public float bobHeight;
    public float bobSeconds = 6f;

    private Vector3 origin;

    private void Awake() => origin = transform.localPosition;

    private void Update()
    {
        transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
        if (bobHeight > 0f)
            transform.localPosition = origin + Vector3.up * (Mathf.Sin(Time.time * 6.2832f / bobSeconds) * bobHeight);
    }
}
