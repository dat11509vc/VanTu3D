using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace VanTu.UX00R02B {
public static class DeviceTrace {
    public static void AttachIfRequested(UXApp app){
#if UNITY_ANDROID && !UNITY_EDITOR && DEVELOPMENT_BUILD
        try{
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent=activity.Call<AndroidJavaObject>("getIntent");
            if(!intent.Call<bool>("getBooleanExtra","vantu_touch_trace",false))return;
        } catch(AndroidJavaException){return;}
        app.Router.Traced+=(id,pos,phase)=>{
            var router=app.Router;
            var ui=EventSystem.current?.currentInputModule as InputSystemUIInputModule;
            var last=ui?ui.GetLastRaycastResult(id).gameObject:null;
            Debug.Log(FormattableStringForTrace(id,pos,phase,router,app,last));
        };
#endif
    }
    static string FormattableStringForTrace(int id,Vector2 p,string phase,PointerRouter router,UXApp app,GameObject last){
        return System.FormattableString.Invariant($"R34Touch t={Time.unscaledTime:F4} frame={Time.frameCount} id={id} p={p.x:F1},{p.y:F1} phase={phase} owner={router.Role(id)} pair={router.PairState} move={router.Value.x:F3},{router.Value.y:F3} zoom={app.Follow.ZoomGoal:F3} speed={app.Motor.Velocity.magnitude:F3} lastUI={(last?last.name:"-")}");
    }
}}

