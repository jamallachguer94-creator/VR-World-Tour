using UnityEngine;

/// <summary>Passive entity: it stays in place and only turns to observe the player.</summary>
[DisallowMultipleComponent]
public sealed class BackroomsWatcherLookAt : MonoBehaviour
{
    [SerializeField] private Transform headPivot;
    [SerializeField] private Transform target;
    [SerializeField, Min(0.1f)] private float turnSpeed = 1.8f;
    [SerializeField, Range(0f, 35f)] private float maximumHeadPitch = 14f;

    private void LateUpdate()
    {
        if (target == null && Camera.main != null)
            target = Camera.main.transform;
        if (target == null) return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion desired = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desired,
                Time.deltaTime * turnSpeed);
        }

        if (headPivot == null) return;
        Vector3 headDirection = target.position - headPivot.position;
        float horizontal = new Vector2(headDirection.x, headDirection.z).magnitude;
        float pitch = -Mathf.Atan2(headDirection.y, Mathf.Max(0.001f, horizontal)) * Mathf.Rad2Deg;
        Quaternion headTarget = Quaternion.Euler(
            Mathf.Clamp(pitch, -maximumHeadPitch, maximumHeadPitch), 0f, 0f);
        headPivot.localRotation = Quaternion.Slerp(
            headPivot.localRotation, headTarget, Time.deltaTime * turnSpeed);
    }
}
