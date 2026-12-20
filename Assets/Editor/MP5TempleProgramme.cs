using System;
using System.Linq;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    public static void InstallTempleProgramme()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var app = UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var experience = app.GetComponent<TempleExperience>();
        var near = experience.spots.Single(spot => spot.id == "sanctuary-view");
        var datum = GameObject.Find("A | future artwork placement datum").transform;
        var parent = datum.parent;
        var previous = parent.Find("MP2 | worship staging (provisional)");
        if (previous)
        {
            experience.spots = experience.spots.Where(spot => spot.id != "sanctuary-salute").ToArray();
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
        }
        var staging = new GameObject("MP2 | worship staging (provisional)").transform;
        staging.SetParent(parent, false);
        const string materials = "Assets/GableApproach/Interior/MP2/Production/";
        var timber = AssetDatabase.LoadAssetAtPath<Material>(materials + "Oiled timber rails.mat");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(materials + "Dressed blue grey stone.mat");

        Transform CreateGroup(string label, Vector3 position)
        {
            var group = new GameObject(label).transform;
            group.SetParent(staging, false);
            group.position = position;
            return group;
        }

        void Piece(Transform group, string label, Vector3 offset, Vector3 size, Material material, bool contact = false)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = label;
            piece.transform.SetParent(group, false);
            piece.transform.localPosition = offset;
            piece.transform.localScale = size;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (contact) piece.layer = 10;
            else UnityEngine.Object.DestroyImmediate(piece.GetComponent<Collider>());
        }

        var plinth = CreateGroup("One-image mounting stand | empty proxy", datum.position);
        Piece(plinth, "Base", new(0,.055f,0), new(1.56f,.11f,.97f), timber);
        Piece(plinth, "Recess", new(0,.148f,0), new(1.43f,.076f,.86f), timber);
        Piece(plinth, "Top", new(0,.233f,0), new(1.51f,.094f,.93f), timber);

        var table = CreateGroup("Front layer | empty provisional table", new Vector3(0,3.635f,46.15f));
        Piece(table, "Tabletop", new(0,.713f,0), new(1.56f,.084f,.59f), timber);
        Piece(table, "Apron", new(0,.625f,0), new(1.44f,.09f,.49f), timber);
        foreach (float x in new[]{-.65f,.65f})
            foreach (float z in new[]{-.20f,.20f})
                Piece(table, "Leg", new(x,.32f,z), new(.10f,.64f,.10f), timber);

        var boundary = CreateGroup("Visitor boundary | floor inlay and contact", new Vector3(0,3.638f,45.50f));
        Piece(boundary, "Stone floor joint", new(0,.007f,0), new(4.2f,.014f,.095f), stone);
        var contact = new GameObject("Central restricted footprint");
        contact.layer = 10;
        contact.transform.SetParent(boundary, false);
        contact.transform.localPosition = new Vector3(0,.55f,1.72f);
        contact.AddComponent<BoxCollider>().size = new Vector3(4.20f,1.10f,3.44f);

        near.approach = new Vector3(0,3.641f,44.20f);
        near.anchor.position = near.approach;
        near.radius = .77f;
        near.pitch = -4;
        near.clearView = true;
        near.label = new[]{"Quan sát khu thờ", "View the sanctuary", "观赏供奉区"};

        var stand = CreateGroup("Standing salute | trial", new Vector3(0,3.641f,42.55f));
        var salute = new TempleExperience.Spot
        {
            id = "sanctuary-salute", anchor = stand, approach = stand.position, radius = .9f,
            height = .25f, pitch = 7, faceView = true, standSalute = true,
            label = new[]{"Chắp tay (bản thử)", "Join palms (preview)", "合掌（预览）"}
        };
        experience.spots = experience.spots.Append(salute).ToArray();

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save temple programme");
    }

    public static void SmokeTempleProgramme() => Review("programme");

    private static IEnumerator ReviewProgramme(UXApp app, MP1Journey journey, string profile)
    {
        var steps = WalkProgramme(app, journey, profile);
        while (steps.MoveNext())
        {
            if (steps.Current is IEnumerator step)
                while (step.MoveNext()) yield return null;
            else yield return null;
        }
    }

    private static IEnumerator WalkProgramme(UXApp app, MP1Journey journey, string profile)
    {
        var experience = app.GetComponent<TempleExperience>();
        var controller = app.actor;
        var actor = controller.transform;
        var rig = actor.GetComponentInChildren<VisitorLocomotion>().GetComponent<Animator>();
        var left = rig.GetBoneTransform(HumanBodyBones.LeftHand);
        var right = rig.GetBoneTransform(HumanBodyBones.RightHand);
        bool portrait = File.ReadAllText(profile).Contains("\"male\"");
        int width = portrait ? 540 : 960, height = portrait ? 960 : 540;
        app.TestMode = true;
        app.OverrideViewport(width, height, new Rect(20,15,width-40,height-40));
        var target = RenderTexture.GetTemporary(width,height,24);
        app.view.targetTexture = target;
        app.Prefs.movementSpeed = 6.4f;
        string label = portrait ? "male" : "female";

        void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
            Debug.Log("Temple programme: " + message);
        }
        IEnumerator Wait(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until) yield return null;
        }
        IEnumerator Move(float x, float z, float seconds = 8, bool reaches = true)
        {
            var goal = new Vector2(x,z);
            float until = Time.unscaledTime + seconds;
            float Error() => Vector2.Distance(goal,new Vector2(actor.position.x,actor.position.z));
            while (Time.unscaledTime < until && Error() > .13f)
            {
                var direction = Quaternion.Euler(0,-app.Follow.ViewYaw,0) * new Vector3(x-actor.position.x,0,z-actor.position.z);
                app.Router.Value = Vector2.ClampMagnitude(new Vector2(direction.x,direction.z) * .95f,1);
                yield return null;
            }
            app.Router.Value = Vector2.zero;
            app.Motor.HardStop();
            if (reaches) Check(Error() < .20f,$"walked to {x:F2}/{z:F2}");
        }
        void Frame(string id)
        {
            var active = RenderTexture.active;
            var image = new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,width,height),0,0);
                image.Apply();
                File.WriteAllBytes(Evidence + "Views/temple-programme-" + label + "-" + id + ".png",image.EncodeToPNG());
            }
            finally { RenderTexture.active = active; UnityEngine.Object.Destroy(image); }
        }
        void Tap(Button button)
        {
            Check(button.gameObject.activeInHierarchy, "visible control " + button.GetComponentInChildren<Text>().text);
            var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(button.gameObject, click, ExecuteEvents.pointerClickHandler);
        }
        Place(app,new Vector3(0,3.641f,33.5f));
        actor.rotation = Quaternion.identity;
        yield return Wait(.6f);
        Check(journey.Nearest == JourneyPlaces.Index("hall") && journey.Buttons.ContainsKey("info"), "updated hall card available");
        Tap(journey.Buttons["info"]);
        Check(journey.PanelOpen && !app.ActivityOpen, "hall card opens without starting activity");
        Tap(journey.Buttons["close"]);
        journey.OpenMapPoint(JourneyPlaces.Index("sanctuary-practice"));
        Check(!journey.PanelOpen, "unapproved worship text hidden");
        Check(JourneyPlaces.All.Count(p => p.status == ContentStatus.Review) == 3 &&
            JourneyPlaces.All.Where(p => p.published).All(p => p.body.Length == 3), "three review cards stay unpublished");

        yield return Move(0,42.55f);
        yield return Wait(.65f);
        Vector3 feet = actor.position;
        float idleGap = Vector3.Distance(left.position,right.position);
        float zoom = app.Follow.ZoomGoal;
        Tap(experience.Primary);
        yield return Wait(1.4f);
        Check(experience.Current == TempleExperience.Activity.Salute && app.ActivityOpen &&
            Vector3.Distance(feet,actor.position) < .016f &&
            Vector3.Angle(actor.forward,Vector3.forward) < 2, "salute active and facing the dais");
        float gap = Vector3.Distance(left.position,right.position);
        Check(gap < .135f && gap < idleGap * .65f, $"hands joined at chest ({gap:F3} m versus {idleGap:F3} m)");
        Check(Mathf.Abs(left.position.y-right.position.y) < .06f && left.position.y > actor.position.y + 1.05f,
            "both hands held above waist");
        var frameAvatar = app.view.WorldToViewportPoint(actor.position + Vector3.up * 1.4f);
        var frameDais = app.view.WorldToViewportPoint(new Vector3(0,4.24f,48.13f));
        Check(frameAvatar.x > .08f && frameAvatar.x < .74f && frameDais.x > .26f && frameDais.x < .94f,
            $"salute frames visitor and dais ({frameAvatar.x:F2}/{frameDais.x:F2})");
        Frame("salute");
        Tap(experience.Primary);
        yield return Wait(.65f);
        Check(!app.ActivityOpen && app.Router.Value == Vector2.zero &&
            Mathf.Abs(app.Follow.ZoomGoal - zoom) < .01f &&
            Vector3.Distance(left.position,right.position) > gap + .12f, "tap End restores hands, zoom and input");

        Tap(experience.Primary);
        yield return Wait(.45f);
        experience.SendMessage("OnApplicationPause",true);
        yield return Wait(.45f);
        Check(!app.ActivityOpen && experience.Current == TempleExperience.Activity.None, "background cancels salute");
        yield return Move(0,44.20f);
        yield return Wait(.45f);
        Tap(experience.Primary);
        yield return Wait(1.2f);
        Check(experience.Current == TempleExperience.Activity.Viewing && app.Follow.AvatarHidden, "near observation clears avatar occlusion");
        var platform = app.view.WorldToViewportPoint(new Vector3(0,4.20f,48.13f));
        Check(platform.x > .25f && platform.x < .75f && platform.y > .15f && platform.y < .85f, "platform inside activity frame");
        Frame("view");
        Tap(experience.Primary);
        yield return Move(0,46.8f,1.3f,false);
        Check(actor.position.z <= 45.51f, $"foot stops before marked boundary ({actor.position.z:F3})");
        yield return Move(0,44.7f);
        yield return Move(3.35f,44.7f);
        yield return Move(3.35f,46.8f);
        yield return Move(3.35f,44.7f);
        yield return Move(-3.35f,44.7f);
        yield return Move(-3.35f,46.8f);
        Check(!app.ActivityOpen && journey.State.visited.Length == 0, "both side aisles open and no visit progress recorded");
        app.view.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
    }
}
