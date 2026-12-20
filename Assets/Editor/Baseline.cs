using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VanTu.UX00R02B;
using Phase=UnityEngine.InputSystem.TouchPhase;
[InitializeOnLoad] public static class Baseline {
    static Baseline(){EditorApplication.update+=Poll;}
    static int n,wait;static Touchscreen device;static Vector2 a,b;static readonly List<string> lines=new();
    public static void Start(){EditorSceneManager.OpenScene("Assets/R33/Experience.unity");SessionState.SetBool("baseline34",true);EditorApplication.EnterPlaymode();}
    static void E(int id,Vector2 p,Phase phase)=>InputSystem.QueueStateEvent(device,new TouchState{touchId=id,position=p,phase=phase});
    static void Poll(){
        if(!SessionState.GetBool("baseline34",false)||!Application.isPlaying||Time.frameCount<wait)return;
        var app=Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;
        if(n==0){
            var cfg=Object.Instantiate(InputSystem.settings);cfg.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;cfg.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=cfg;
            device=InputSystem.AddDevice<Touchscreen>();app.OverrideViewport(1152,648,new Rect(0,0,1152,648));if(app.Observe)app.ToggleObserve();
            a=app.MoveRegion.center;b=new Vector2(a.x>576?190:962,a.y);E(72,a,Phase.Began);E(13,b,Phase.Began);
        }else{
            lines.Add($"{Time.unscaledTime:F3} frame {Time.frameCount} touch72 {app.Router.Role(72)} touch13 {app.Router.Role(13)} pinch {app.Router.Pinching} move {app.Router.Value} radius {app.Follow.ZoomGoal:F3}");
            if(n<=4){var d=(a-b).normalized*(n*12);E(72,a+d,Phase.Moved);E(13,b-d,Phase.Moved);}
            else {File.WriteAllLines(Path.Combine(System.Environment.GetEnvironmentVariable("R34_ROOT"),"Reports/r33-replay.txt"),lines);SessionState.SetBool("baseline34",false);EditorApplication.Exit(0);return;}
        }
        n++;wait=Time.frameCount+4;
    }
}
