using UnityEngine;
using VanTu.UX00R02B;

// Keep the surveyed hanging point still while the existing interaction drives the tongue.
[DefaultExecutionOrder(400)]
public sealed class GalleryBellTongue : MonoBehaviour {
 public UXApp app;
 public Transform tongue;
 public AudioSource strike;
 int observed;
 float age=3f;
 void LateUpdate(){
  if(!app||!app.Ready)return;
  float scale=app.bell.localScale.x;
  if(scale>0f)transform.localScale=Vector3.one/scale;
  if(app.InteractionCount!=observed){observed=app.InteractionCount;age=0f;var ambience=app.GetComponent<VanTu.MP1.MP1Journey>();if(strike&&(!ambience||!ambience.Initialized))strike.Play();}
  age=Mathf.Min(3f,age+Time.unscaledDeltaTime);
  float swing=age<3f?17f*Mathf.Sin(age*13f)*Mathf.Exp(-age*2.6f):0f;
  tongue.localRotation=Quaternion.AngleAxis(swing,Vector3.forward);
 }
}
