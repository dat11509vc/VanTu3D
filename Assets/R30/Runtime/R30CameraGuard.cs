using UnityEngine;

// Constrain the boom against the isolated architecture layer. Look, pitch and actor motion stay independent.
public sealed class R30CameraGuard : MonoBehaviour
{
    public string lastObstacle { get; private set; }
    public void Constrain(Camera view, Vector3 pivot, ref Vector3 velocity)
    {
        lastObstacle = "";
        var boom = view.transform.position - pivot;
        float distance = boom.magnitude;
        if (distance < .01f) return;
        float halfHeight = view.nearClipPlane * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad);
        float radius = Mathf.Sqrt(halfHeight * halfHeight * (1 + view.aspect * view.aspect)
                                  + view.nearClipPlane * view.nearClipPlane) + .03f;
        var direction = boom / distance;
        if (Physics.SphereCast(pivot, radius, direction, out var hit, distance, 1 << 10, QueryTriggerInteraction.Ignore))
        {
            lastObstacle = hit.collider.name;
            view.transform.position = pivot + direction * Mathf.Max(.01f, hit.distance - .025f);
            float outward = Vector3.Dot(velocity, direction);
            if (outward > 0) velocity -= outward * direction;
        }
    }
}

