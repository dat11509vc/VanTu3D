using UnityEngine;

public sealed class R32Stairs : MonoBehaviour
{
    public enum Method { R31, Tread, Proxy }
    public Method method=Method.Proxy;
    public Collider raw,proxy;
    CharacterController cc;
    void OnEnable(){cc=GetComponent<CharacterController>();Physics.IgnoreLayerCollision(gameObject.layer,12,true);Select(method);}
    public void Select(Method choice){
        method=choice;
        if(!cc)cc=GetComponent<CharacterController>();
        if(proxy)proxy.enabled=choice==Method.Proxy;
        if(raw && cc && cc.enabled)Physics.IgnoreCollision(cc,raw,choice==Method.Proxy);
    }
    public bool Move(Vector3 velocity,float dt){
        if(method==Method.R31)return false;
        if(method==Method.Proxy){
            cc.Move((velocity+Vector3.down*2)*dt);
            return true;
        }
        // Alternate proof on the original stepped mesh. Limit combined sweep and
        // remove the velocity-dependent horizontal correction on the R31 descent.
        int count=Mathf.Max(1,Mathf.CeilToInt(dt*180));
        for(int i=0;i<count;i++)cc.Move((velocity+Vector3.down*3.3f)*(dt/count));
        return true;
    }
}
