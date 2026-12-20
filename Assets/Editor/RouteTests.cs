#if ARCHIVED_R33_PROOF
using System;
using System.Collections.Generic;
using UnityEngine;
using VanTu.UX00R02B;
public static partial class R33Editor {
    [Serializable] class Frame {
        public int tick;public Vector3 foot,eye;public float vy,cameraDy,centreGap,shellGap;public bool grounded,hit,cast;
    }
    [Serializable] class Run {
        public string method,route,format;public float speed,brake,drift;public bool completed;
        public List<Frame> frames=new();
    }
    [Serializable] class Results {public List<Run> routes=new();public List<string> checks=new();}
    const float dt=1/60f;
    static void Place(UXApp a,Vector3 p,R32Stairs.Method mode,float yaw){
        a.Router.Cancel("place");var cc=a.actor;cc.enabled=false;cc.transform.SetPositionAndRotation(p,Quaternion.identity);cc.enabled=true;
        cc.GetComponent<R32Stairs>().Select(mode);Physics.SyncTransforms();a.Motor.HardStop();
        a.Follow=new FollowCamera(a.view,cc.transform){Yaw=yaw};
        for(int i=0;i<35;i++)Tick(a,Vector2.zero);
    }
    static void Tick(UXApp a,Vector2 input){
        a.Motor.SetIntent(input,a.Follow.ViewYaw);a.Motor.Tick(dt);a.Follow.Tick(dt,a.IsPortrait,a.Observe,a.Motor.Velocity);
    }
    static Run Walk(UXApp a,R32Stairs.Method method,string route){
        bool down=route.EndsWith("down");float speed=route.StartsWith("slow")?.34f:1;
        var cc=a.actor;var data=new Run{method=method.ToString(),route=route,speed=speed*((LocalMotor)a.Motor).Speed,format=a.IsPortrait?"9:16":"16:9"};
        float side=route=="west"?-1:1;
        var pos=down?new Vector3(0,3.67f,21):route=="portal"?new Vector3(0,.05f,-40):new Vector3(route=="diagonal"?-5:route=="cross"?-8:route=="east"||route=="west"?side*7.25f:0,.05f,route=="cross"?-7:-17);
        Place(a,pos,method,down?180:0);
        var targets=new List<Vector2>();
        if(down)targets.AddRange(new[]{new Vector2(0,11.43f),new Vector2(0,5.61f),new Vector2(0,-3)});
        else if(route=="reverse")targets.AddRange(new[]{new Vector2(0,2.25f),new Vector2(0,5.61f),new Vector2(0,11.43f),new Vector2(0,13.7f),new Vector2(0,-3)});
        else if(route=="cross")targets.AddRange(new[]{new Vector2(8,-7),new Vector2(-8,-7)});
        else if(route=="portal")targets.AddRange(new[]{new Vector2(0,5.61f),new Vector2(0,11.43f),new Vector2(0,24.35f),new Vector2(0,-15)});
        else{
            bool edge=route=="east"||route=="west";
            targets.AddRange(new[]{new Vector2(edge?5.22f*side:route=="diagonal"?3:0,5.61f),new Vector2(edge?3.63f*side:route=="diagonal"?-2:0,11.43f),new Vector2(edge?2.3f*side:0,17),new Vector2(0,22.5f)});
        }
        void Sample(Vector2 world){
            var old=cc.transform.position;var eye=a.view.transform.position;
            Vector3 local=Quaternion.Euler(0,-a.Follow.ViewYaw,0)*new Vector3(world.x,0,world.y);
            Tick(a,new Vector2(local.x,local.z));var p=cc.transform.position;
            bool hit=Physics.Raycast(p+Vector3.up*.45f,Vector3.down,out var floor,1.3f,1<<10);
            bool cast=Physics.SphereCast(p+Vector3.up*.85f,cc.radius,Vector3.down,out var shell,1.4f,1<<10);
            data.frames.Add(new Frame{tick=data.frames.Count,foot=p,eye=a.view.transform.position,vy=(p.y-old.y)/dt,cameraDy=a.view.transform.position.y-eye.y,
                grounded=cc.isGrounded,hit=hit,cast=cast,centreGap=hit?p.y-floor.point.y:0,shellGap=cast?shell.distance-(.85f-cc.radius):0});
        }
        for(int j=0;j<targets.Count;j++){
            if((route=="reverse"||route=="portal") && j==targets.Count-1){
                a.Follow.Yaw+=180;for(int k=0;k<80;k++)Sample(Vector2.zero);
            }
            bool reached=false;for(int i=0;i<3000;i++){
                var p=cc.transform.position;var dir=targets[j]-new Vector2(p.x,p.z);
                if(dir.magnitude<.09f){reached=true;break;}Sample(dir.normalized*speed);
            }
            if(!reached)return data;
            var release=cc.transform.position;for(int i=0;i<30;i++)Sample(Vector2.zero);
            data.brake=Mathf.Max(data.brake,Vector3.Distance(release,cc.transform.position));
            var stop=cc.transform.position;for(int i=0;i<32;i++)Sample(Vector2.zero);
            data.drift=Mathf.Max(data.drift,Vector3.Distance(stop,cc.transform.position));
            if(route=="portal"&&method==R32Stairs.Method.Proxy&&j==1)Shot(a,"stairs_"+(a.IsPortrait?"portrait":"landscape"));
        }
        data.completed=true;return data;
    }
}

#endif
