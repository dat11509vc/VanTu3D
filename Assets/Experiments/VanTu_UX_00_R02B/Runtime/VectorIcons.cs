using System.Collections.Generic;
using UnityEngine;
namespace VanTu.UX00R02B {
 public enum UIIcon { Gear, Eye, Walk, Bell, Close, Globe, Hand, Rotate, Sliders, Hide, Check, Chevron }
 // Original rasterized vector strokes: no font glyphs, downloads or external icon set.
 public static class VectorIcons {
  static readonly Dictionary<UIIcon,Sprite> cache=new();
  static float Segment(Vector2 p,Vector2 a,Vector2 b){var d=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.00001f,d.sqrMagnitude));return Vector2.Distance(p,a+d*t);}
  static float Chain(Vector2 p,params Vector2[] points){float d=99;for(int i=1;i<points.Length;i++)d=Mathf.Min(d,Segment(p,points[i-1],points[i]));return d;}
  static Vector2 V(float x,float y)=>new(x,y);
  public static Sprite Get(UIIcon icon){if(cache.TryGetValue(icon,out var sprite))return sprite;const int n=96;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);tex.name="Original vector "+icon;var pixels=new Color[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){var p=new Vector2((x+.5f)/n*2-1,(y+.5f)/n*2-1);float d=10;
    switch(icon){
     case UIIcon.Gear:float edge=Mathf.Cos(Mathf.Atan2(p.y,p.x)*8)>.35f?.77f:.62f;d=Mathf.Max(p.magnitude-edge,.29f-p.magnitude)+.055f;break;
     case UIIcon.Eye:d=Mathf.Min(Mathf.Abs(new Vector2(p.x/1.05f,p.y*1.7f).magnitude-.67f)*.65f,Mathf.Abs(p.magnitude-.20f));break;
     case UIIcon.Walk:d=Mathf.Min(Mathf.Abs(Vector2.Distance(p,V(.14f,.63f))-.12f),Mathf.Min(Chain(p,V(.04f,.35f),V(-.12f,-.10f),V(.26f,-.39f),V(.35f,-.75f)),Mathf.Min(Chain(p,V(-.13f,-.10f),V(-.29f,-.45f),V(-.63f,-.68f)),Chain(p,V(-.55f,.07f),V(-.29f,.32f),V(.04f,.35f),V(.32f,.02f),V(.60f,-.02f)))));break;
     case UIIcon.Bell:d=Mathf.Min(Chain(p,V(-.64f,-.38f),V(-.45f,-.18f),V(-.40f,.31f),V(-.25f,.53f),V(0,.61f),V(.25f,.53f),V(.40f,.31f),V(.45f,-.18f),V(.64f,-.38f),V(-.64f,-.38f)),Mathf.Min(Segment(p,V(-.16f,-.65f),V(.16f,-.65f)),Segment(p,V(0,.60f),V(0,.77f))));break;
     case UIIcon.Close:d=Mathf.Min(Segment(p,V(-.50f,-.50f),V(.50f,.50f)),Segment(p,V(-.50f,.50f),V(.50f,-.50f)));break;
     case UIIcon.Globe:d=Mathf.Min(Mathf.Abs(p.magnitude-.72f),Mathf.Min(Mathf.Abs(new Vector2(p.x*2.3f,p.y).magnitude-.72f)/2,Segment(p,V(-.68f,0),V(.68f,0))));break;
     case UIIcon.Hand:d=Chain(p,V(-.52f,-.02f),V(-.70f,.18f),V(-.66f,.32f),V(-.48f,.34f),V(-.25f,.12f),V(-.25f,.65f),V(-.10f,.70f),V(0,.55f),V(.10f,.70f),V(.25f,.62f),V(.29f,.34f),V(.42f,.42f),V(.57f,.29f),V(.55f,-.29f),V(.25f,-.65f),V(-.12f,-.65f),V(-.52f,-.02f));break;
     case UIIcon.Rotate:d=Mathf.Min(Chain(p,V(.55f,.20f),V(.20f,.61f),V(-.33f,.57f),V(-.62f,.18f),V(-.55f,-.35f),V(-.12f,-.65f),V(.40f,-.49f)),Chain(p,V(.55f,.59f),V(.55f,.20f),V(.14f,.20f)));break;
     case UIIcon.Sliders:d=10;for(int i=0;i<3;i++){float xx=(i-1)*.48f,cy=i==1?-.25f:.28f;d=Mathf.Min(d,Mathf.Min(Segment(p,V(xx,-.66f),V(xx,.66f)),Mathf.Abs(Vector2.Distance(p,V(xx,cy))-.15f)));}break;
     case UIIcon.Hide:d=Mathf.Min(Mathf.Abs(new Vector2(p.x/1.05f,p.y*1.7f).magnitude-.67f)*.65f,Segment(p,V(-.75f,-.70f),V(.75f,.70f)));break;
     case UIIcon.Check:d=Chain(p,V(-.56f,.02f),V(-.12f,-.40f),V(.62f,.48f));break;
     case UIIcon.Chevron:d=Chain(p,V(-.25f,-.5f),V(.25f,0),V(-.25f,.5f));break;
    }
    float alpha=Mathf.Clamp01((.055f-d)*n/2+.5f);pixels[y*n+x]=new Color(1,1,1,alpha);
   }tex.SetPixels(pixels);tex.Apply();sprite=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f);cache[icon]=sprite;return sprite;}
 }
}
