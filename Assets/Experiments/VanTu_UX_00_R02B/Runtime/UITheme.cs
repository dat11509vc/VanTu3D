using UnityEngine;
namespace VanTu.UX00R02B {
 // Logical design units follow the existing viewport scale; no display-resolution constants.
 public static class UITheme {
  public static readonly Color Ink=new(.94f,.94f,.89f), Muted=new(.66f,.73f,.69f), Jade=new(.48f,.76f,.67f), Brass=new(.81f,.68f,.46f);
  public static readonly Color Glass=new(.055f,.105f,.10f,.76f), Sheet=new(.055f,.095f,.09f,.95f), Wood=new(.28f,.23f,.18f,.22f), Line=new(.65f,.75f,.68f,.13f);
  public const float Touch=48, IconVisual=44, IconGlyph=22, Gap=12, Radius=16;
  public static float TestDensity;static float androidDensity;
  public static float ScaleFor(UXApp app){if(TestDensity>0)return TestDensity;
#if UNITY_ANDROID && !UNITY_EDITOR
   if(androidDensity==0)try{using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))using(var resources=activity.Call<AndroidJavaObject>("getResources"))using(var metrics=resources.Call<AndroidJavaObject>("getDisplayMetrics"))androidDensity=metrics.Get<float>("density");}catch{androidDensity=-1;}
   if(androidDensity>=.5f&&androidDensity<=8)return androidDensity;
#endif
   return app.Scale;
  }
  public static Sprite Rounded;
  public static Sprite RoundSprite(){if(Rounded)return Rounded;const int n=128;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);tex.name="Original rounded UI mask";var pixels=new Color[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){var q=new Vector2(Mathf.Abs(x+.5f-n/2)-40,Mathf.Abs(y+.5f-n/2)-40);float d=new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-24;pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01(.5f-d));}tex.SetPixels(pixels);tex.Apply();Rounded=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(24,24,24,24));return Rounded;}
 }
}
