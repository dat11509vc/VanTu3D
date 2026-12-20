using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.MP1;
using VanTu.UX00R02B;

public static class MP1VisitorAssets
{
    internal const string Visit = "Assets/GableApproach/MP1Visit.unity";
    private const string Folder = "Assets/GableApproach/Visitors/";
    private static readonly string[] Hair = { "short", "shoulder", "tied" };
    private static readonly string[] Outfits = { "lay-blue", "linen", "long-tunic" };
    private static readonly string[] Clips =
    {
        "Idle", "Walk Forward", "Walk Backward", "Strafe Left", "Strafe Right", "Run",
        "Turn Left", "Turn Right", "Stair Ascend", "Stair Descend", "Start", "Stop"
    };

    public static void Build()
    {
        foreach (string body in new[] { CharacterProfile.Male, CharacterProfile.Female })
        {
            string path = Folder + "MP1Visitor_" + body;
            var importer = (ModelImporter)AssetImporter.GetAtPath(path + ".fbx");
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();

            var sources = importer.defaultClipAnimations;
            foreach (var clip in sources)
            {
                clip.name = clip.takeName.Split('|').Last();
                clip.loopTime = !new[] { "Turn Left", "Turn Right", "Start", "Stop" }.Contains(clip.name);
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.lockRootRotation = true;
            }
            if (!Clips.OrderBy(x => x).SequenceEqual(sources.Select(clip => clip.name).OrderBy(x => x)))
                throw new InvalidOperationException(body + " imported takes: " +
                    string.Join(", ", sources.Select(clip => clip.takeName)));
            importer.clipAnimations = sources;
            importer.SaveAndReimport();

            var imported = AssetDatabase.LoadAllAssetsAtPath(path + ".fbx");
            var avatar = imported.OfType<Avatar>().SingleOrDefault();
            if (!avatar || !avatar.isValid || !avatar.isHuman)
                throw new InvalidOperationException("Invalid Humanoid avatar for " + body);
            var motions = imported.OfType<AnimationClip>()
                .Where(clip => Clips.Contains(clip.name)).ToDictionary(clip => clip.name);
            if (motions.Count != Clips.Length || motions.Values.Any(clip => clip.length <= 0))
                throw new InvalidOperationException("Missing animation curves for " + body);
            var controller = BuildController(path + ".controller", motions);
            BuildPrefab(path, body, avatar, controller);
        }
        AssetDatabase.SaveAssets();
    }

    public static void AttachToVisit()
    {
        var scene = EditorSceneManager.OpenScene(Visit);
        var app = UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var male = LoadAppearance(CharacterProfile.Male);
        var female = LoadAppearance(CharacterProfile.Female);
        if (!app || !male || !female || !app.actor || !app.view)
            throw new InvalidOperationException("MP1 entry point or visitor prefabs are missing.");
        var creation = app.GetComponent<CharacterCreation>();
        if (!creation)
            creation = app.gameObject.AddComponent<CharacterCreation>();
        creation.app = app;
        creation.male = male;
        creation.female = female;
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("MP1 scene save failed.");
    }

    private static VisitorAppearance LoadAppearance(string body)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "MP1Visitor_" + body + ".prefab");
        return prefab ? prefab.GetComponent<VisitorAppearance>() : null;
    }

    private static AnimatorController BuildController(string path, Dictionary<string, AnimationClip> clips)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller)
            return controller;

        controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
        var machine = controller.layers[0].stateMachine;
        var movement = machine.AddState("Locomotion");
        machine.defaultState = movement;
        var tree = new BlendTree
        {
            name = "Locomotion directions",
            blendType = BlendTreeType.FreeformCartesian2D,
            blendParameter = "MoveX",
            blendParameterY = "MoveY"
        };
        AssetDatabase.AddObjectToAsset(tree, controller);
        movement.motion = tree;
        tree.AddChild(clips["Idle"], Vector2.zero);
        tree.AddChild(clips["Walk Forward"], new Vector2(0, .52f));
        tree.AddChild(clips["Run"], Vector2.up);
        tree.AddChild(clips["Walk Backward"], Vector2.down);
        tree.AddChild(clips["Strafe Left"], Vector2.left);
        tree.AddChild(clips["Strafe Right"], Vector2.right);
        foreach (string name in Clips.Skip(6))
            machine.AddState(name).motion = clips[name];
        return controller;
    }

    private static void BuildPrefab(string path, string body, Avatar avatar, AnimatorController controller)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".fbx");
        var actor = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        try
        {
            actor.name = "MP1 Visitor " + body;
            var animator = actor.GetComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skin.Length != 7 || skin.Any(mesh => !mesh.rootBone || mesh.bones.Length == 0))
                throw new InvalidOperationException("Incomplete skin for " + body);

            var appearance = actor.AddComponent<VisitorAppearance>();
            appearance.bodyId = body;
            appearance.hairstyles = MakeOptions(skin, "Hair_", Hair);
            appearance.outfits = MakeOptions(skin, "Clothing_", Outfits);
            foreach (string hair in Hair)
            foreach (string outfit in Outfits)
                if (!appearance.Apply(hair, outfit) || skin.Count(mesh => mesh.gameObject.activeSelf) != 3)
                    throw new InvalidOperationException("Incorrect appearance for " + body);
            bool male = body == CharacterProfile.Male;
            appearance.Apply(male ? "short" : "shoulder", male ? "lay-blue" : "long-tunic");

            PrefabUtility.SaveAsPrefabAsset(actor, path + ".prefab", out bool saved);
            if (!saved)
                throw new InvalidOperationException("Prefab save failed for " + body);
            Debug.Log($"MP1 visitor {body}: Humanoid, {skin.Length} skins, {Clips.Length} clips, 9 options. " +
                $"Active vertices: {skin.Where(mesh => mesh.gameObject.activeSelf).Sum(mesh => mesh.sharedMesh.vertexCount)}.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(actor);
        }
    }

    private static VisitorAppearance.Option[] MakeOptions(SkinnedMeshRenderer[] skin, string prefix, string[] ids)
    {
        return ids.Select(id => new VisitorAppearance.Option
        {
            id = id,
            renderer = skin.Single(mesh => mesh.name == prefix + id)
        }).ToArray();
    }
}
