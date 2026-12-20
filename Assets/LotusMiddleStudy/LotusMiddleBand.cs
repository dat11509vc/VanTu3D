using UnityEngine;
// Added to the separate LotusDetail scene. Original PondResidency owns load/unload and far selection.
public sealed class LotusMiddleBand : MonoBehaviour {
 public MeshFilter[] targets; public Mesh[] full; public Mesh[] middle;
 public bool referenceOnly; public float nearEnter=4,nearExit=6;
 PondResidency pond;bool[] near;Bounds[] nominal;Renderer[] faces;
 public int NearCount{get;private set;} public int MiddleCount{get;private set;}
 void Awake(){near=new bool[targets.Length];nominal=new Bounds[targets.Length];faces=new Renderer[targets.Length];for(int i=0;i<targets.Length;i++){faces[i]=targets[i].GetComponent<Renderer>();nominal[i]=faces[i].bounds;}}
 public void Evaluate(Vector3 eye){
  if(near==null||near.Length!=targets.Length)near=new bool[targets.Length];NearCount=MiddleCount=0;
  for(int i=0;i<targets.Length;i++){
   var renderer=faces[i];float d=nominal[i].SqrDistance(eye);
   near[i]=d<(near[i]?nearExit*nearExit:nearEnter*nearEnter);
   var mesh=referenceOnly||near[i]?full[i]:middle[i];if(targets[i].sharedMesh!=mesh)targets[i].sharedMesh=mesh;
   if(renderer.enabled){if(mesh==full[i])NearCount++;else MiddleCount++;}
  }
 }
 void LateUpdate(){if(!pond)pond=FindAnyObjectByType<PondResidency>();if(pond&&pond.observer)Evaluate(pond.observer.position);}
 void OnDisable(){if(targets==null||full==null)return;for(int i=0;i<targets.Length;i++)if(targets[i])targets[i].sharedMesh=full[i];}
}
