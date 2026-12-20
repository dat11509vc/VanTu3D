using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    public static void InstallTempleSlice()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var experience = UnityEngine.Object.FindAnyObjectByType<TempleExperience>();
        var salute = experience.spots.Single(spot => spot.id == "sanctuary-salute");
        var observation = experience.spots.Single(spot => spot.id == "sanctuary-view");
        var staging = GameObject.Find("MP2 | worship staging (provisional)").transform;
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/GableApproach/Interior/MP2/Production/Dressed blue grey stone.mat");
        if (!material) throw new InvalidOperationException("Missing sanctuary stone");

        var previous = staging.Find("Visitor floor bays");
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var bays = new GameObject("Visitor floor bays").transform;
        bays.SetParent(staging, false);

        void Mark(string title, Vector3 foot, float width, float depth)
        {
            var mesh = new Mesh { name = title };
            mesh.vertices = new Vector3[]
            {
                new(-width/2, 0, -depth/2), new(-width/2, 0, depth/2),
                new(width/2, 0, depth/2), new(width/2, 0, -depth/2)
            };
            mesh.uv = new Vector2[] { new(0,0), new(0,1), new(1,1), new(1,0) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            string path = "Assets/GableApproach/Interior/MP2/Production/" + title + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            else AssetDatabase.CreateAsset(mesh, path);
            var mark = new GameObject(title, typeof(MeshFilter), typeof(MeshRenderer));
            mark.transform.SetParent(bays, false);
            mark.transform.position = new Vector3(foot.x, 3.648f, foot.z);
            mark.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = mark.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        salute.holdSalute = true;
        Mark("Standing bay stone inset", salute.approach, 1.75f, .78f);
        Mark("Observation bay stone inset", observation.approach, 1.08f, .32f);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save temple slice");
    }

    public static void SmokeTempleSlice() => Review("temple-slice");

    private static IEnumerator ReviewTempleSlice(UXApp app, MP1Journey journey, string profile)
    {
        var flow = PlayTempleSlice(app, journey, profile);
        try
        {
            while (flow.MoveNext())
            {
                if (flow.Current is IEnumerator step)
                {
                    while (step.MoveNext()) yield return null;
                }
                else yield return null;
            }
        }
        finally { (flow as IDisposable)?.Dispose(); }
    }

    private static IEnumerator PlayTempleSlice(UXApp app, MP1Journey journey, string profile)
    {
        var experience = app.GetComponent<TempleExperience>();
        var actor = app.actor.transform;
        var visitor = actor.GetComponentInChildren<VisitorLocomotion>();
        var statue = GameObject.Find("SanctuaryStatue").transform;
        var salute = experience.spots.Single(spot => spot.id == "sanctuary-salute");
        var observation = experience.spots.Single(spot => spot.id == "sanctuary-view");
        bool portrait = File.ReadAllText(profile).Contains("\"male\"");
        int width = portrait ? 540 : 960, height = portrait ? 960 : 540;
        app.ReloadSettingsFrom(profile + ".settings");
        app.TestMode = true;
        app.OverrideViewport(width, height, new Rect(20,15,width-40,height-40));
        var target = RenderTexture.GetTemporary(width,height,24);
        app.view.targetTexture = target;
        app.Prefs.movementSpeed = 3.2f;

        void Check(bool result, string message)
        {
            if (!result) throw new InvalidOperationException(message);
            Debug.Log("Temple slice: " + message);
        }
        IEnumerator Wait(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until) yield return null;
        }
        IEnumerator Move(Vector3 point, bool reach = true)
        {
            float until = Time.unscaledTime + (reach ? 9 : 1.4f);
            Vector3 Delta() => Vector3.ProjectOnPlane(point - actor.position, Vector3.up);
            while (Delta().magnitude > .09f && Time.unscaledTime < until)
            {
                var direction = Quaternion.Euler(0,-app.Follow.ViewYaw,0) * Delta();
                app.Router.Value = Vector2.ClampMagnitude(new Vector2(direction.x,direction.z) * 2.2f,1);
                yield return null;
            }
            app.Router.Value = Vector2.zero;
            app.Motor.HardStop();
            if (reach) Check(Delta().magnitude < .15f, $"walked to {point.x:F2}/{point.z:F2}");
        }
        void Tap(Button button)
        {
            Check(button.gameObject.activeInHierarchy, button.name + " visible");
            ExecuteEvents.Execute(button.gameObject,
                new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);
        }
        void Frame(string name)
        {
            var active = RenderTexture.active;
            var image = new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,width,height),0,0);
                image.Apply();
                string series = Environment.GetEnvironmentVariable("VT_MP1_TEMPLE_EVIDENCE") ?? "temple-slice";
                File.WriteAllBytes(Evidence + "Views/" + series + "-" + (portrait ? "portrait-" : "landscape-") +
                    name + ".png", image.EncodeToPNG());
            }
            finally { RenderTexture.active = active; UnityEngine.Object.Destroy(image); }
        }

        try
        {
            Place(app,new Vector3(0,3.641f,33.5f));
            actor.rotation = Quaternion.identity;
            yield return Wait(.6f);
            Check(journey.Nearest == JourneyPlaces.Index("hall") && journey.Buttons.ContainsKey("info"),
                "hall introduction appears near the entrance");
            Tap(journey.Buttons["info"]);
            Check(journey.PanelOpen && !app.ActivityOpen,"information opens independently of worship");
            Tap(journey.Buttons["close"]);
            yield return Move(salute.approach);
            yield return Wait(.4f);
            Frame("standing-bay");
            var foot = actor.position;
            float zoom = app.Follow.ZoomGoal;
            Tap(experience.Primary);
            yield return Wait(2.8f);
            Check(experience.Current == TempleExperience.Activity.Salute && app.ActivityOpen &&
                Mathf.Abs(visitor.CeremonyProgress - VisitorLocomotion.SaluteHoldProgress) < .001f &&
                Vector3.Distance(foot,actor.position) < .02f, "palms remain joined in place until the visitor ends");
            var framed = app.view.WorldToViewportPoint(statue.position + Vector3.up * 1.3f);
            Check(framed.z > 0 && framed.x > .15f && framed.x < .92f &&
                framed.y > .1f && framed.y < .93f, $"worship focus visible at {framed.x:F2}/{framed.y:F2}");
            Frame("held-salute");
            Tap(experience.Primary);
            Check(app.ActivityOpen && !experience.Primary.gameObject.activeSelf, "hands lower before movement unlocks");
            yield return Wait(1.1f);
            Check(!app.ActivityOpen && app.Router.Value == Vector2.zero &&
                Mathf.Abs(app.Follow.ZoomGoal - zoom) < .01f, "lowering restores camera and walking");
            Tap(experience.Primary);
            yield return Wait(.65f);
            experience.SendMessage("OnApplicationPause",true);
            Check(!app.ActivityOpen && experience.Current == TempleExperience.Activity.None,
                "pause releases the held activity");
            yield return Move(observation.approach);
            yield return Wait(.3f);
            Tap(experience.Primary);
            yield return Wait(1.1f);
            Check(experience.Current == TempleExperience.Activity.Viewing && app.Follow.AvatarHidden,
                "near observation uses an unobstructed view");
            Frame("near-observation");
            Tap(experience.Primary);
            yield return Move(new Vector3(0,3.641f,46.4f),false);
            Check(actor.position.z < 45.51f,"central boundary blocks access to the dais");
            yield return Move(new Vector3(0,3.641f,43.8f));
            float side = portrait ? -3.35f : 3.35f;
            yield return Move(new Vector3(side,3.641f,43.8f));
            yield return Move(new Vector3(side,3.641f,46.8f));
            Check(journey.State.visited.Length == 0,"side aisle stays open and no progress is recorded");
        }
        finally
        {
            app.view.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
