using UnityEngine;
namespace VanTu.UX00R02B {
public sealed class FollowCamera {
    readonly Camera camera;
    readonly Transform actor;
    readonly R32ViewSettings settings;
    Renderer[] avatar;
    readonly Collider ground;
    float heading,tilt,zoom,goal,effective;
    bool initialized,userZoom,hidden;
    bool returningFromHiddenView;
    public float Yaw,Pitch=13;
    public Vector3 ActivityOffset {get;set;}
    public float? ActivityDistance {get;set;}
    public bool ActivityHideAvatar {get;set;}
    private Vector3 activityOffset;
    public Vector3 Pivot {get;private set;}
    public float ViewYaw=>Mathf.Atan2(camera.transform.forward.x,camera.transform.forward.z)*Mathf.Rad2Deg;
    public float ActualDistance=>effective;
    public float ZoomGoal=>ActivityDistance ?? goal;
    public bool AvatarHidden=>hidden;
    public FollowCamera(Camera view,Transform owner){
        camera=view;actor=owner;settings=owner.GetComponent<R32ViewSettings>();
        ground=settings.walkSurface;
        RefreshAvatarRenderers();
    }
    public void RefreshAvatarRenderers(){
        // Include inactive hair and clothing so zoom applies to every selectable renderer.
        avatar=actor.GetComponentsInChildren<Renderer>(true);
        if(hidden)foreach(var renderer in avatar)renderer.forceRenderingOff=true;
    }
    public void Orbit(Vector2 delta,float sensitivity,float scale){
        float edge=Mathf.Max(1,420*scale);
        Yaw+=delta.x/edge*settings.yawPerScreen*sensitivity;
        Pitch=Mathf.Clamp(Pitch-delta.y/edge*settings.pitchPerScreen*sensitivity,settings.minPitch,settings.maxPitch);
    }
    public void Pinch(float deltaSpan,float shortEdge){
        if(Mathf.Abs(deltaSpan)<.001f)return;
        if(!initialized&&!userZoom)goal=camera.aspect<1?settings.portraitDistance:settings.landscapeDistance;
        userZoom=true;
        goal=Mathf.Clamp(goal-deltaSpan/Mathf.Max(1,shortEdge)*settings.farDistance*1.7f,settings.nearDistance,settings.farDistance);
    }
    bool Above(Vector3 p,float clearance){
        var start=new Vector3(p.x,ground.bounds.max.y+1,p.z);
        return !ground.Raycast(new Ray(start,Vector3.down),out var h,ground.bounds.size.y+2) || p.y>=h.point.y+clearance;
    }
    float Allowed(Vector3 pivot,float yaw,float pitch,float length,float clearance){
        if(!ground || length<.001f)return length;
        var back=Quaternion.Euler(pitch,yaw,0)*Vector3.back;
        // Upward walking faces only. The vertical probe also catches raised platforms
        // entered from the side before a downward boom intersects their upper surface.
        if(ground.Raycast(new Ray(pivot-Vector3.up*clearance,back),out var hit,length))
            length=Mathf.Max(0,hit.distance-.005f);
        if(Above(pivot+back*length,clearance))return length;
        float lo=0,hi=length;
        for(int i=0;i<10;i++){float m=(lo+hi)*.5f;if(Above(pivot+back*m,clearance))lo=m;else hi=m;}
        return lo;
    }
    public void Tick(float dt,bool portrait,bool observing,Vector3 velocity){
        if(!userZoom)goal=portrait?settings.portraitDistance:settings.landscapeDistance;
        if(!initialized){zoom=effective=goal;heading=Yaw;tilt=Pitch;initialized=true;}
        float blend=1-Mathf.Exp(-dt/.055f);
        heading+=Mathf.Clamp((Yaw-heading)*blend,-245*dt,245*dt);
        float nextTilt=Mathf.MoveTowards(tilt,Pitch,Mathf.Min(Mathf.Abs(Pitch-tilt)*blend,180*dt));
        zoom=Mathf.MoveTowards(zoom,ZoomGoal,Mathf.Min(settings.boomSpeed*dt,Mathf.Max(.018f,Mathf.Abs(zoom-ZoomGoal)*blend)));
        activityOffset=Vector3.MoveTowards(activityOffset,ActivityOffset,2.5f*dt);
        var eye=actor.position+Vector3.up*settings.eyeHeight+activityOffset;
        var pivot=Pivot=eye-Vector3.up*((settings.eyeHeight-settings.orbitHeight)*Mathf.SmoothStep(0,1,Mathf.Clamp01(zoom/1.5f)));
        camera.fieldOfView=portrait?58:55;
        float tangent=Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
        float clearance=Mathf.Max(settings.cameraProbeRadius,camera.nearClipPlane*Mathf.Sqrt(1+tangent*tangent*(1+camera.aspect*camera.aspect))+.025f);
        float limit=Allowed(pivot,heading,nextTilt,zoom,clearance);
        float step=settings.boomSpeed*dt;
        if(limit<effective-step && nextTilt<tilt){
            // Ease into the ground-limited arc instead of cutting metres of boom in one frame.
            float lo=0,hi=1;
            for(int i=0;i<7;i++){float f=(lo+hi)*.5f;if(Allowed(pivot,heading,Mathf.Lerp(tilt,nextTilt,f),zoom,clearance)>=effective-step)lo=f;else hi=f;}
            nextTilt=Mathf.Lerp(tilt,nextTilt,hi);
            limit=Allowed(pivot,heading,nextTilt,zoom,clearance);
        }
        tilt=nextTilt;effective=Mathf.Min(limit,Mathf.MoveTowards(effective,limit,step));
        var rotation=Quaternion.Euler(tilt,heading,0);
        var end=pivot-rotation*Vector3.forward*effective;
        camera.transform.SetPositionAndRotation(end,rotation);
        bool groundedCloseUp=tilt<-25 && effective<zoom-.10f && effective<(hidden?2.65f:2.25f);
        bool closeUp=(eye-end).magnitude<(hidden?.68f:.52f) || groundedCloseUp;
        if(ActivityHideAvatar) returningFromHiddenView=true;
        else if(returningFromHiddenView){
            // Keep the avatar hidden while the boom pulls back from the activity's close framing.
            // Use the available arc so a player's near zoom or the ground limit can settle.
            float revealDistance=Allowed(pivot,heading,tilt,Mathf.Min(ActivityDistance.HasValue?3.35f:2.6f,ZoomGoal),clearance);
            bool activityFramed=!ActivityDistance.HasValue || Mathf.Abs(Mathf.DeltaAngle(heading,Yaw))<8;
            if(activityFramed && effective>=revealDistance-.02f && (activityOffset-ActivityOffset).sqrMagnitude<.0225f)
                returningFromHiddenView=false;
        }
        bool next=ActivityHideAvatar || returningFromHiddenView || closeUp;
        if(next!=hidden||next){hidden=next;foreach(var rend in avatar)rend.forceRenderingOff=hidden;}
    }
}}

