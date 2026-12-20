using UnityEngine;
// The beams retain their baked lighting. Fade only the light that spills onto adjacent architecture.
public sealed class UpperSpillRange : MonoBehaviour {
 public Transform eye;public Light[] emitters;public float[] sourceIntensities;
 public float Weight{get;private set;}
 public void Evaluate(){
  if(!eye)return;
  Vector3 p=eye.position;float x=Mathf.Max(0,Mathf.Abs(p.x)-3.5f),z=Mathf.Max(0,Mathf.Abs(p.z-34)-3.6f);
  float distance=Mathf.Sqrt(x*x+z*z);Weight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,42,distance));
  for(int i=0;i<emitters.Length;i++){
   emitters[i].intensity=sourceIntensities[i]*Weight;emitters[i].enabled=Weight>0;
  }
 }
 void LateUpdate()=>Evaluate();
}
