using UnityEngine;
using VanTu.UX00R02B;

// The gate envelopes are measured in world space from the static SC1 render meshes.
[DefaultExecutionOrder(900)]
public sealed class SiteCameraClearance : MonoBehaviour {
 public UXApp controller;
 public MeshFilter[] obstacles;
 public Bounds[] gateEnvelopes;
 Bounds gateBounds;
 Bounds[] volumes;
 Renderer[] avatar;
 bool hidAvatar,initialized;
 float lastLength;
 public float ObservedLength { get; private set; }
 void Awake(){
  volumes=new Bounds[obstacles.Length+gateEnvelopes.Length];RefreshAvatarRenderers();
  for(int i=0;i<obstacles.Length;i++)volumes[i]=obstacles[i].GetComponent<Renderer>().bounds;
  System.Array.Copy(gateEnvelopes,0,volumes,obstacles.Length,gateEnvelopes.Length);
  if(gateEnvelopes.Length>0){gateBounds=gateEnvelopes[0];foreach(var box in gateEnvelopes)gateBounds.Encapsulate(box);}
 }
 public void RefreshAvatarRenderers(){
  avatar=controller.actor.GetComponentsInChildren<Renderer>(true);
  if(hidAvatar)foreach(var renderer in avatar)if(renderer)renderer.forceRenderingOff=true;
 }
 void LateUpdate(){
  // The information sheet freezes Follow.Tick. Keep the last resolved camera pose.
  if(controller&&controller.isActiveAndEnabled&&controller.Ready&&!controller.ExplorationOpen)
   Resolve(Mathf.Min(Time.unscaledDeltaTime,.05f));
 }
 static bool Slab(float origin,float direction,float edge0,float edge1,ref float near,ref float far){
  if(Mathf.Abs(direction)<.00001f)return origin>=edge0&&origin<=edge1;
  float a=(edge0-origin)/direction,b=(edge1-origin)/direction;
  near=Mathf.Max(near,Mathf.Min(a,b));far=Mathf.Min(far,Mathf.Max(a,b));return near<=far;
 }
 static bool Enters(Bounds box,Vector3 p,Vector3 dir,float length,float pad,out float near){
  near=0;float far=length;Vector3 lo=box.min-Vector3.one*pad,hi=box.max+Vector3.one*pad;
  return Slab(p.x,dir.x,lo.x,hi.x,ref near,ref far)&&Slab(p.y,dir.y,lo.y,hi.y,ref near,ref far)&&Slab(p.z,dir.z,lo.z,hi.z,ref near,ref far);
 }
 static float Limit(Bounds box,Vector3 p,Vector3 dir,float length,float pad){
  // Start shortening before the near plane touches a surface during a sideways orbit.
  Vector3 toBox=box.ClosestPoint(p)-p;
  float shoulder=Mathf.Clamp(toBox.magnitude*.85f,1.25f,4.0f);
  if(!Enters(box,p,dir,length,pad+shoulder,out _))return length;
  // Project the front of the entire volume. Unlike the slab entry depth, this is continuous
  // when a ray slides parallel to an edge. Apply the same projection on both sides of tangency.
  Vector3 e=box.extents;
  float front=Mathf.Clamp(Vector3.Dot(box.center-p,dir)-Mathf.Abs(dir.x)*e.x-Mathf.Abs(dir.y)*e.y-Mathf.Abs(dir.z)*e.z-pad,0,length);
  if(Enters(box,p,dir,length,pad,out var stop))return Mathf.Min(front,Mathf.Max(0,stop-.008f));
  float lo=0,hi=shoulder;
  for(int j=0;j<11;j++){float mid=(lo+hi)*.5f;if(Enters(box,p,dir,length,pad+mid,out _))hi=mid;else lo=mid;}
  float toward=Vector3.Dot(dir,toBox.normalized);
  float weight=(1-Mathf.SmoothStep(0,1,hi/shoulder))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.45f,0,toward));
  return Mathf.Lerp(length,front,weight);
 }
 // Call immediately after Follow.Tick in an explicit simulation; LateUpdate handles ordinary play.
 public void Resolve(float dt){
  var cam=controller.view;var follow=controller.Follow;float requested=follow.ActualDistance;
  Vector3 dir=-cam.transform.forward,pivot=cam.transform.position-dir*requested;
  float halfH=cam.nearClipPlane*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
  float pad=.024f+Mathf.Sqrt(cam.nearClipPlane*cam.nearClipPlane+halfH*halfH*(1+cam.aspect*cam.aspect));
  float target=requested,hard=requested;
  float reach=requested+pad+4.01f;
  int count=gateBounds.SqrDistance(pivot)<=reach*reach ? volumes.Length : obstacles.Length;
  for(int i=0;i<count;i++){
   var box=volumes[i];
   if(box.SqrDistance(pivot)>reach*reach)continue;
   target=Mathf.Min(target,Limit(box,pivot,dir,requested,pad));
   if(Enters(box,pivot,dir,requested,pad,out float entry))hard=Mathf.Min(hard,Mathf.Max(0,entry-.008f));
  }
  if(!initialized){lastLength=target;initialized=true;}
  float rate=target<lastLength?12f:9f;
  target=Mathf.Min(hard,Mathf.MoveTowards(lastLength,target,rate*dt));
  bool limited=target<requested-.0001f;lastLength=ObservedLength=target;
  if(limited)cam.transform.position=pivot+dir*target;
  bool hide=limited&&Vector3.Distance(controller.actor.transform.position+Vector3.up*1.55f,cam.transform.position)<(hidAvatar?.70f:.54f);
  if(hide||hidAvatar){foreach(var ren in avatar)if(ren)ren.forceRenderingOff=hide||follow.AvatarHidden;hidAvatar=hide;}
 }
 void OnDisable(){initialized=false;if(hidAvatar&&controller&&controller.Ready){foreach(var ren in avatar)if(ren)ren.forceRenderingOff=controller.Follow.AvatarHidden;}hidAvatar=false;}
}
