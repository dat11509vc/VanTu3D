using UnityEngine;

// Only attached to the review scene. All motor, camera and quality settings belong to MP1.
public sealed class AisleReviewSwitch:MonoBehaviour {
 public GameObject aisle,field;
 public int State{get;private set;}=2;
 public void Select(int state){State=Mathf.Clamp(state,0,2);aisle.SetActive(State>0);field.SetActive(State==2);}
 void OnGUI(){
  float scale=Mathf.Clamp(Screen.dpi>0?Screen.dpi/160f:Screen.height/600f,.8f,3.5f);
  float width=124*scale,top=Screen.height-Screen.safeArea.yMax+6*scale;
  var style=new GUIStyle(GUI.skin.button){fontSize=Mathf.RoundToInt(16*scale)};
  if(GUI.Button(new Rect(Screen.safeArea.center.x-width*.5f,top,width,44*scale),new[]{"v30   ›","SA1   ›","SA2   ›"}[State],style))Select((State+1)%3);
 }
}
