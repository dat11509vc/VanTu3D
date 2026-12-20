using UnityEngine;
public sealed class NorthElevationVisibility:MonoBehaviour {
 public Transform eye;public Light daylight;public MeshRenderer[] additions;public bool Occluded{get;private set;}
 // The plaster side walls and the closed back wall enclose this cross-section above the solid plinth.
 // The shadow of each bound on the site datum must fit too. A camera beside, behind or above the hall keeps the mesh.
 static bool InsideSection(Vector3 eye,Vector3 target){
  const float plane=25.26f; // site y=173.26, inside the two closed side walls
  float t=(plane-eye.z)/(target.z-eye.z);
  if(t<=0||t>=1)return false;var q=Vector3.LerpUnclamped(eye,target,t);
  return Mathf.Abs(q.x)<23.77f&&q.y>.02f&&q.y<12.57f;
 }
 static bool Behind(Vector3 eye,Vector3 ray,float minX,float maxX,float minZ,float maxZ,float lo,float hi){
  for(int i=0;i<8;i++){
   var p=new Vector3((i&1)==0?minX:maxX,(i&2)==0?lo:hi,(i&4)==0?minZ:maxZ);
   if(!InsideSection(eye,p)||!InsideSection(eye,p+ray*((-.02f-p.y)/ray.y)))return false;
  }
  return true;
 }
 public void Inspect(){
  if(!eye||!daylight||additions==null)return;var p=eye.position;var d=daylight.transform.forward;
  bool hide=p.z<25.23f&&d.y<-.5f&&d.z>.25f
       &&Behind(p,d,-24.26f,24.26f,49.714f,50.08f,3.61f,12.05f)
       &&Behind(p,d,-27.88f,27.88f,51.42f,51.88f,3.60f,4.72f)
       &&Behind(p,d,-27.88f,-27.42f,48.82f,51.88f,3.60f,4.72f)
       &&Behind(p,d,27.42f,27.88f,48.82f,51.88f,3.60f,4.72f);
  if(hide==Occluded)return;Occluded=hide;foreach(var mr in additions)if(mr)mr.enabled=!hide;
 }
 void LateUpdate()=>Inspect();
}
