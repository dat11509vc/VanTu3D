using UnityEngine;

public sealed class R32ViewSettings : MonoBehaviour
{
    [Header("Metres, scene scale")]
    [Min(0)] public float nearDistance=0;
    public float farDistance=14;
    public float portraitDistance=7.35f, landscapeDistance=8.7f;
    public float eyeHeight=1.65f, orbitHeight=1.48f;
    [Header("Degrees per short screen edge")]
    public float yawPerScreen=155, pitchPerScreen=100, minPitch=-65, maxPitch=65;
    public float boomSpeed=9, cameraProbeRadius=.14f;
    public MeshCollider walkSurface;
    void Awake(){if(walkSurface)Physics.IgnoreLayerCollision(walkSurface.gameObject.layer,gameObject.layer,true);}
    public LayerMask obstacles=(1<<10)|(1<<12);
}
