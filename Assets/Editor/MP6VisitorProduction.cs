using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.MP1;
using VanTu.UX00R02B;

public static class MP6VisitorProduction
{
    private const string Folder = "Assets/GableApproach/Visitors/R04Production/";
    private const string Baseline = "Assets/GableApproach/Visitors/";
    private const string Prefix = "R04Visitor_";
    private static readonly string[] Bodies = { CharacterProfile.Male, CharacterProfile.Female };
    private static readonly string[] Hair = { "short", "shoulder", "tied" };
    private static readonly string[] Outfits = { "lay-blue", "linen", "long-tunic" };

    // The old prefab and motion files stay usable as a baseline. Only the existing scene's
    // two Character Creation references change after both replacement prefabs are checked.
    public static void Install()
    {
        Build();
        var scene = EditorSceneManager.OpenScene(MP1VisitorAssets.Visit);
        var creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
        if (!creation || !creation.app) throw new InvalidOperationException("Missing MP1 Character Creation.");
        creation.male = LoadAppearance(CharacterProfile.Male);
        creation.female = LoadAppearance(CharacterProfile.Female);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the visitor references in MP1Visit.");
    }

    public static void Build()
    {
        AssetDatabase.Refresh();
        foreach (var body in Bodies) BuildBody(body);
        AssetDatabase.SaveAssets();
    }

    private static VisitorAppearance LoadAppearance(string body)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + Prefix + body + ".prefab");
        if (!asset || !asset.TryGetComponent<VisitorAppearance>(out var appearance))
            throw new InvalidOperationException("Missing production prefab for " + body);
        return appearance;
    }

    private static void BuildBody(string body)
    {
        var baseName = Folder + Prefix + body;
        var model = baseName + ".fbx";
        var importer = AssetImporter.GetAtPath(model) as ModelImporter;
        var reference = AssetImporter.GetAtPath(Baseline + "MP1Visitor_" + body + ".fbx") as ModelImporter;
        if (!importer || !reference) throw new InvalidOperationException("Missing visitor FBX for " + body);

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.optimizeGameObjects = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        var human = importer.humanDescription;
        // Exported rig uses the established bone identifiers at new joint positions. Preserve
        // the current imported skeleton, but apply known required Humanoid slot associations.
        human.human = reference.humanDescription.human;
        human.hasTranslationDoF = true;
        importer.humanDescription = human;
        importer.SaveAndReimport();

        var controller = BuildController(body, baseName, importer);
        var imported = AssetDatabase.LoadAllAssetsAtPath(model);
        var avatar = imported.OfType<Avatar>().SingleOrDefault();
        if (!avatar || !avatar.isHuman || !avatar.isValid)
            throw new InvalidOperationException("Cannot resolve a valid production Humanoid for " + body);
        var actor = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model));
        try
        {
            actor.name = body == CharacterProfile.Male ? "R04 Visitor male" : "R04 Visitor female";
            var animator = actor.GetComponent<Animator>();
            if (!animator) throw new InvalidOperationException("Production root has no Animator for " + body);
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skin.Length != 7 || skin.Any(item => !item.rootBone || item.bones.Length == 0 || !item.sharedMesh))
                throw new InvalidOperationException("Expected seven bound production skins for " + body);

            var appearance = actor.AddComponent<VisitorAppearance>();
            appearance.bodyId = body;
            appearance.hairstyles = Options(skin, "Hair_", Hair);
            appearance.outfits = Options(skin, "Clothing_", Outfits);
            BindMaterials(skin, body);
            var hairAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + body + "-hair.png");
            foreach (var option in appearance.hairstyles)
            {
                if (!option.renderer.sharedMaterials.Any(material => material.GetTexture("_BaseMap") == hairAtlas) ||
                    option.renderer is not SkinnedMeshRenderer hairRenderer ||
                    hairRenderer.sharedMesh.uv.Length != hairRenderer.sharedMesh.vertexCount)
                    throw new InvalidOperationException("Missing authored hair UVs or texture for " + body + "/" + option.id);
            }
            foreach (string hair in Hair)
            foreach (string outfit in Outfits)
            {
                if (!appearance.Apply(hair, outfit) || skin.Count(item => item.gameObject.activeSelf) != 3)
                    throw new InvalidOperationException("Broken appearance combination " + body + "/" + hair + "/" + outfit);
            }
            appearance.Apply(body == CharacterProfile.Male ? "short" : "tied",
                body == CharacterProfile.Male ? "lay-blue" : "long-tunic");
            var combined = skin.Where(item => item.gameObject.activeSelf).Select(item => item.bounds).ToArray();
            Bounds bounds = combined[0];
            foreach (var item in combined.Skip(1)) bounds.Encapsulate(item);
            if (bounds.min.y < -.1f || bounds.min.y > .12f || bounds.max.y < 1.4f || bounds.max.y > 1.96f)
                throw new InvalidOperationException($"Wrong visitor scale or floor for {body}: {bounds.min}–{bounds.max}");
            PrefabUtility.SaveAsPrefabAsset(actor, baseName + ".prefab", out bool saved);
            if (!saved) throw new InvalidOperationException("Cannot save production visitor " + body);
            Debug.Log($"R04 visitor {body}: Humanoid validated; all nine selections; visible height {bounds.size.y:F2} m; vertices {skin.Where(x => x.gameObject.activeSelf).Sum(x => x.sharedMesh.vertexCount)}.");
        }
        finally { UnityEngine.Object.DestroyImmediate(actor); }
    }

    private static RuntimeAnimatorController BuildController(string body, string baseName, ModelImporter importer)
    {
        var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(Baseline + "MP1Visitor_" + body + ".controller");
        if (!source || source.layers.Length != 1 || !source.layers[0].iKPass)
            throw new InvalidOperationException("Expected a retargetable in-place controller for " + body);
        var known = source.animationClips.Select(clip => clip.name).ToHashSet();
        var takes = importer.defaultClipAnimations;
        string MotionName(ModelImporterClipAnimation clip)
        {
            string name = clip.takeName.Split('|').Last();
            if (name.StartsWith(body + " · ", StringComparison.Ordinal))
                name = name.Substring(body.Length + 3);
            return name;
        }
        var matching = takes.Where(clip => known.Contains(MotionName(clip)))
            .GroupBy(MotionName).Select(group => group.First()).ToArray();
        if (!known.SetEquals(matching.Select(MotionName)))
        {
            Debug.LogWarning($"R04 {body} uses the project's existing in-place Humanoid clips. Imported take names: " +
                string.Join(", ", takes.Select(clip => clip.takeName)));
            return source;
        }

        foreach (var clip in matching)
        {
            clip.name = MotionName(clip);
            clip.loopTime = clip.name is not ("Turn Left" or "Turn Right" or "Start" or "Stop");
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.lockRootRotation = true;
        }
        importer.clipAnimations = matching;
        importer.SaveAndReimport();
        var clips = AssetDatabase.LoadAllAssetsAtPath(baseName + ".fbx").OfType<AnimationClip>()
            .Where(clip => known.Contains(clip.name)).ToDictionary(clip => clip.name);
        if (!known.SetEquals(clips.Keys))
            throw new InvalidOperationException("R04 motion takes failed import for " + body);
        var path = baseName + ".overrideController";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (!controller)
        {
            controller = new AnimatorOverrideController(source);
            AssetDatabase.CreateAsset(controller, path);
        }
        var replacements = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        controller.GetOverrides(replacements);
        for (int i = 0; i < replacements.Count; i++)
        {
            var original = replacements[i].Key;
            replacements[i] = new KeyValuePair<AnimationClip, AnimationClip>(original, clips[original.name]);
        }
        controller.ApplyOverrides(replacements);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static VisitorAppearance.Option[] Options(SkinnedMeshRenderer[] skin, string prefix, IEnumerable<string> ids) =>
        ids.Select(id =>
        {
            var name = prefix + id;
            var renderer = skin.SingleOrDefault(mesh => mesh.name == name ||
                (mesh.name.StartsWith(name + ".", StringComparison.Ordinal) &&
                 mesh.name.Substring(name.Length + 1).All(char.IsDigit)));
            if (!renderer)
                throw new InvalidOperationException($"Expected {name}; imported skins: " +
                    string.Join(", ", skin.Select(mesh => mesh.name)));
            return new VisitorAppearance.Option { id = id, renderer = renderer };
        }).ToArray();

    public static void MatchHandMaterials()
    {
        foreach (var body in Bodies)
        {
            var hands = AssetDatabase.LoadAssetAtPath<Material>(Folder + "R04 " + body + " · Hands.mat");
            if (!hands) throw new InvalidOperationException("Missing R04 hands for " + body);
            ApplyHandMaterial(hands, body);
        }
        AssetDatabase.SaveAssets();
    }

    private static void ApplyHandMaterial(Material hands, string body)
    {
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + body + "-skin.png");
        if (!atlas) throw new InvalidOperationException("Missing R04 skin atlas for " + body);
        // Sample the atlas's unpainted edge. This keeps the face, neck and hands on
        // the same sRGB texture path and avoids an FBX material colour-space mismatch.
        hands.SetColor("_BaseColor", Color.white);
        hands.SetTexture("_BaseMap", atlas);
        hands.SetTextureScale("_BaseMap", Vector2.zero);
        hands.SetTextureOffset("_BaseMap", new Vector2(.02f,.98f));
        EditorUtility.SetDirty(hands);
    }

    private static void BindMaterials(IEnumerable<SkinnedMeshRenderer> skin, string body)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("URP Lit shader missing.");
        var imported = new Dictionary<string, Material>();
        foreach (var renderer in skin)
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                var source = slots[i];
                if (!source) throw new InvalidOperationException("Missing material slot on " + renderer.name);
                string key = source.name;
                if (!imported.TryGetValue(key, out var urp))
                {
                    foreach (var c in Path.GetInvalidFileNameChars()) key = key.Replace(c, '_');
                    string path = Folder + "R04 " + key + ".mat";
                    urp = AssetDatabase.LoadAssetAtPath<Material>(path);
                    var baseColor = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") :
                        source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                    var texture = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") :
                        source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
                    string materialName = source.name.Replace('_', ' ');
                    bool isEye = materialName.EndsWith(" Eye surface", StringComparison.OrdinalIgnoreCase);
                    bool isHair = materialName.EndsWith(" Chestnut hair", StringComparison.OrdinalIgnoreCase) ||
                        materialName.EndsWith(" Walnut hair", StringComparison.OrdinalIgnoreCase);
                    string textureName = materialName.EndsWith(" Skin", StringComparison.OrdinalIgnoreCase)
                        ? body + "-skin.png"
                        : isEye ? body + "-eyes.png"
                        : isHair ? body + "-hair.png"
                        : Outfits.Select(outfit => new { outfit, Material = outfit.Replace('_',' ') + " weave" })
                            .Where(pair => materialName.EndsWith(pair.Material, StringComparison.OrdinalIgnoreCase))
                            .Select(pair => body + "-" + pair.outfit + "-weave.png").FirstOrDefault();
                    if (textureName != null)
                    {
                        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + textureName);
                        if (!atlas) throw new InvalidOperationException("Missing authored texture " + textureName);
                        texture = atlas;
                        // The source texture contains the base palette, so do not tint it a second time.
                        baseColor = Color.white;
                    }
                    if (!urp)
                    {
                        urp = new Material(shader);
                        AssetDatabase.CreateAsset(urp, path);
                    }
                    urp.SetColor("_BaseColor", baseColor);
                    urp.SetTexture("_BaseMap", texture);
                    urp.SetFloat("_Metallic", 0);
                    urp.SetFloat("_Smoothness", isEye ? .31f : isHair ? .12f : .22f);
                    if (materialName.EndsWith(" Hands", StringComparison.OrdinalIgnoreCase))
                        ApplyHandMaterial(urp, body);
                    EditorUtility.SetDirty(urp);
                    imported.Add(source.name, urp);
                }
                slots[i] = urp;
            }
            renderer.sharedMaterials = slots;
        }
    }
}
