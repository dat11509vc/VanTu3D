using UnityEngine;
using VanTu.UX00R02B;

// Scoped pre-resolver: existing NT1 primitive solver still provides its hard stop
// and avatar cutaway after this component. No movement collider is modified.
[DefaultExecutionOrder(925)]
public sealed class NorthPorchCameraClearance : MonoBehaviour {
 public UXApp app;
 public Bounds[] volumes;
 public MeshCollider[] roofs;
 readonly RaycastHit[] hits=new RaycastHit[64];
 R32ViewSettings settings;
 SiteCameraClearance site;
 float previous;
 bool initialized;
 public float Length {get;private set;}
 public float Padding {get;private set;}
 public int OverflowQueries {get;private set;}
 void Awake(){if(app)Configure();}
 void Configure(){settings=app.actor.GetComponent<R32ViewSettings>();site=app.view.GetComponent<SiteCameraClearance>();}
 void OnDisable(){initialized=false;}
 void LateUpdate(){if(app&&app.Ready&&app.isActiveAndEnabled)Resolve(Mathf.Min(Time.unscaledDeltaTime,.05f));}
 static bool Enters(Bounds b,Vector3 p,Vector3 d,float length,float pad,out float t){
  b.Expand(pad*2);if(b.Contains(p)){t=0;return true;}
  return b.IntersectRay(new Ray(p,d),out t)&&t<=length;
 }
 static float Approach(Bounds b,Vector3 p,Vector3 dir,float length,float pad){
  Vector3 to=b.ClosestPoint(p)-p;float shoulder=Mathf.Clamp(to.magnitude*.85f,1.25f,4);
  if(!Enters(b,p,dir,length,pad+shoulder,out _))return length;
  var e=b.extents;float front=Mathf.Clamp(Vector3.Dot(b.center-p,dir)-Mathf.Abs(dir.x)*e.x-Mathf.Abs(dir.y)*e.y-Mathf.Abs(dir.z)*e.z-pad,0,length);
  // A long wall's whole-volume projection can lie behind the pivot at oblique
  // angles. Keep the isotropic empty ball around the pivot instead of inventing
  // a zero-length obstruction there. Any real entry is still enforced below.
  front=Mathf.Max(front,Mathf.Clamp(to.magnitude-pad-.01f,0,length));
  if(Enters(b,p,dir,length,pad,out float hit))return Mathf.Min(front,Mathf.Max(0,hit-.01f));
  float lo=0,hi=shoulder;
  for(int j=0;j<11;j++){float mid=(lo+hi)*.5f;if(Enters(b,p,dir,length,pad+mid,out _))hi=mid;else lo=mid;}
  float weight=(1-Mathf.SmoothStep(0,1,hi/shoulder))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.45f,0,Vector3.Dot(dir,to.normalized)));
  return Mathf.Lerp(length,front,weight);
 }
 bool IsRoof(Collider c){foreach(var roof in roofs)if(c==roof)return true;return false;}
 float RoofDistance(Vector3 pivot,Vector3 dir,float length,float radius,int mask){
  int count=Physics.SphereCastNonAlloc(pivot,radius,dir,hits,length,mask,QueryTriggerInteraction.Ignore);
  var batch=hits;if(count==hits.Length){batch=Physics.SphereCastAll(pivot,radius,dir,length,mask,QueryTriggerInteraction.Ignore);count=batch.Length;OverflowQueries++;}
  float stop=length;
  for(int i=0;i<count;i++)if(IsRoof(batch[i].collider))stop=Mathf.Min(stop,Mathf.Max(0,batch[i].distance-.01f));
  return stop;
 }
 public void Resolve(float dt){
  if(!settings)Configure();
  var cam=app.view;var follow=app.Follow;
  // Infer the actual pivot from the orbit rotation and distance, including pinch
  // interpolation. The site solver only translates along that same ray.
  var pivot=cam.transform.position+cam.transform.forward*(site&&site.isActiveAndEnabled?site.ObservedLength:follow.ActualDistance);
  var offset=cam.transform.position-pivot;float requested=offset.magnitude;
  if(requested<.001f){Length=0;previous=0;initialized=true;return;}
  var dir=offset/requested;float half=cam.nearClipPlane*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
  Padding=.024f+Mathf.Sqrt(cam.nearClipPlane*cam.nearClipPlane+half*half*(1+cam.aspect*cam.aspect));
  float target=requested,hard=requested;bool relevant=false;
  foreach(var box in volumes){
   if(box.SqrDistance(pivot)>(requested+4.5f)*(requested+4.5f))continue;
   relevant=true;target=Mathf.Min(target,Approach(box,pivot,dir,requested,Padding));
   if(Enters(box,pivot,dir,requested,Padding,out float hit))hard=Mathf.Min(hard,Mathf.Max(0,hit-.01f));
  }
  int mask=0;bool nearRoof=false;
  const float roofShoulder=1.25f;
  foreach(var roof in roofs)if(roof&&roof.enabled){mask|=1<<roof.gameObject.layer;if(roof.bounds.SqrDistance(pivot)<(requested+Padding+roofShoulder)*(requested+Padding+roofShoulder))nearRoof=true;}
  if(nearRoof){
   relevant=true;
   // Anticipate the finite roof edge rather than waiting for a several-metre
   // hard correction when the narrow sweep first crosses its underside.
   float roofHard=RoofDistance(pivot,dir,requested,Padding,mask);hard=Mathf.Min(hard,roofHard);
   float wide=RoofDistance(pivot,dir,requested,Padding+roofShoulder,mask);
   if(wide<requested){
    float lo=0,hi=roofShoulder;
    if(roofHard>=requested)for(int i=0;i<9;i++){float m=(lo+hi)*.5f;if(RoofDistance(pivot,dir,requested,Padding+m,mask)<requested)hi=m;else lo=m;}
    else hi=0;
    float weight=1-Mathf.SmoothStep(0,1,hi/roofShoulder);
    target=Mathf.Min(target,Mathf.Lerp(requested,wide,weight));
   }
  }
  if(!relevant){initialized=false;Length=requested;return;}
  target=Mathf.Min(target,hard);
  if(!initialized){previous=target;initialized=true;}
  Length=Mathf.Min(hard,Mathf.MoveTowards(previous,target,(target<previous?12:settings.boomSpeed)*dt));previous=Length;
  if(Length<requested)cam.transform.position=pivot+dir*Length;
 }
}
