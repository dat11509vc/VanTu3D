using UnityEngine;
public sealed class R35TileLod : MonoBehaviour
{
    public SkinnedMeshRenderer shell;
    public Camera eye;
    public float Apply(Vector3 position)
    {
        Bounds bounds=shell.localBounds;
        float distance=Vector3.Distance(position,transform.TransformPoint(bounds.ClosestPoint(transform.InverseTransformPoint(position))));
        float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,34,distance));
        shell.SetBlendShapeWeight(0,100*t);
        shell.enabled=distance<35;
        return distance;
    }
    void LateUpdate(){if(eye)Apply(eye.transform.position);}
}

