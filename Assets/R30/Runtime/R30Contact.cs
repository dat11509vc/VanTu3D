using UnityEngine;

// Optional contact correction inside the proof scene only.
public sealed class R30Contact : MonoBehaviour
{
    public Collider steps;
    public void Settle(CharacterController cc,bool previouslySupported,Vector3 velocity)
    {
        if(!previouslySupported || cc.isGrounded || velocity.sqrMagnitude<.001f || !steps)return;
        Vector3 foot=cc.transform.TransformPoint(cc.center)-Vector3.up*(cc.height*.5f);
        if(!Physics.Raycast(foot+Vector3.up*.06f,Vector3.down,out var hit,.26f,1<<10))return;
        float gap=foot.y-hit.point.y;
        if(hit.collider!=steps || hit.normal.y<.95f || gap<cc.skinWidth || gap>.18f)return;
        cc.Move(Vector3.down*(gap+.005f));
    }
    public bool useR31;
    // Walk a bounded arc over the existing stair lips. Estimate support using the
    // rounded foot at two points; on the convex lip a metre of surface covers less plan distance.
    public bool AdvanceDown(CharacterController cc, Vector3 velocity, float dt)
    {
        if (velocity.z >= -.01f || !steps) return false;
        Vector3 foot = cc.transform.TransformPoint(cc.center) - Vector3.up * (.5f * cc.height);
        if (!Physics.Raycast(foot + Vector3.up * .3f, Vector3.down, out var floor, .55f, 1 << 10)) return false;
        if (floor.collider != steps && !(floor.collider.name == "Site datum surface" && foot.z > .25f && foot.z < .85f && Mathf.Abs(foot.x) < 8.6f)) return false;
        int count = Mathf.Clamp(Mathf.CeilToInt(dt * 180), 1, 10);
        float h = dt / count;
        for (int i = 0; i < count; i++)
        {
            Vector3 start = cc.transform.position + Vector3.up * (.48f + cc.radius);
            Vector3 advance = velocity * h;
            float radius = cc.radius - cc.skinWidth;
            if (Physics.SphereCast(start,radius,Vector3.down,out var a,.99f,1<<10)
                && Physics.SphereCast(start+advance,radius,Vector3.down,out var b,.99f,1<<10))
            {
                float drop = Mathf.Max(0,b.distance-a.distance);
                float horizontal = advance.magnitude;
                if (drop > 0 && horizontal > 0)
                    advance *= horizontal / Mathf.Sqrt(horizontal*horizontal + drop*drop);
            }
            cc.Move(advance + Vector3.down * (6.5f*h));
        }
        return true;
    }

}