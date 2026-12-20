using UnityEngine;
using VanTu.UX00R02B;

namespace VanTu.MP1 {
 // Physical WP1 atlas and its nearby list share the existing information cards.
 public sealed class MP1MapReader:MonoBehaviour {
  public UXApp app;
  public static readonly Vector3 Normal=new Vector3(.848f,.53f,0).normalized;
  public static Vector2 Plan(float x,float site)=>new(.080f+site*.00668f,.068f+(90-x)*.0064f);
  public static Vector3 Surface(Vector2 uv,float depth=.045f)=>new(-55.09f-.53f*uv.y+.848f*depth,1.55f+.848f*uv.y+.53f*depth,25.52f+uv.x-148);
  public static Vector3 Point(int index){var p=JourneyPlaces.All[index].position;return Surface(Plan(p.x,p.z+148));}
  readonly RaycastHit[] sightHits=new RaycastHit[16];
  void OnEnable(){if(!app)app=GetComponent<UXApp>();if(app)app.ExtraWorldTap+=TryTap;}
  void OnDisable(){if(app)app.ExtraWorldTap-=TryTap;}
  bool InReadingArea {
   get {
    if(!isActiveAndEnabled||!app||!app.Ready||app.EntryGate||app.SettingsOpen||app.ActivityOpen)return false;
    var actor=app.actor.transform.position;
    return actor.x>=-55.2f&&actor.x<=-52.6f&&actor.z+148>=24.8f&&actor.z+148<=27.7f&&Mathf.Abs(actor.y-.475f)<=.3f;
   }
  }
  public bool CanRead {
   get {
    if(!InReadingArea)return false;
    var target=Surface(new Vector2(.88f,.65f));
    var center=app.view.WorldToViewportPoint(target);
    return center.z>0&&center.x>.09f&&center.x<.91f&&center.y>.08f&&center.y<.92f&&
     Vector3.Dot(app.view.transform.position-target,Normal)>0&&ClearSight(app.view.transform.position,target);
   }
  }
  bool ClearSight(Vector3 origin,Vector3 target){
   var offset=target-origin;
   int hits=Physics.RaycastNonAlloc(new Ray(origin,offset.normalized),sightHits,
    Mathf.Max(0,offset.magnitude-.065f),~0,QueryTriggerInteraction.Ignore);
   if(hits==sightHits.Length)return false;
   for(int i=0;i<hits;i++)if(!sightHits[i].transform.IsChildOf(app.actor.transform))return false;
   return true;
  }
  public bool TryTap(Vector2 screen){
   if(!InReadingArea||app.ExplorationOpen||!app.TryGetComponent<MP1Journey>(out var journey)||!journey.Initialized)return false;
   var ray=app.view.ScreenPointToRay(screen);if(Vector3.Dot(ray.direction,Normal)>=-.05f)return false;
   var plane=new Plane(Normal,Surface(Vector2.zero));if(!plane.Raycast(ray,out float distance)||distance>12)return false;
   var hit=ray.GetPoint(distance);var uv=new Vector2(hit.z+148-25.52f,(hit.y-1.55f-.53f*.045f)/.848f);
   if(uv.x<.026f||uv.x>1.744f||uv.y<.026f||uv.y>1.274f)return false;
   int nearest=-1;float best=.065f;
   for(int i=0;i<JourneyPlaces.All.Length;i++){var place=JourneyPlaces.All[i];if(!place.published||!place.mapMarker)continue;var p=place.position;float d=Vector2.Distance(uv,Plan(p.x,p.z+148));if(d<best){best=d;nearest=i;}}
   if(nearest<0)return false;
   // Respect actual walls/furniture; ignore only the player's own controller.
   foreach(var obstacle in Physics.RaycastAll(ray,Mathf.Max(0,distance-.065f),~0,QueryTriggerInteraction.Ignore))if(!obstacle.transform.IsChildOf(app.actor.transform))return false;
   journey.OpenMapPoint(nearest);return journey.PanelOpen;
  }
 }
}
