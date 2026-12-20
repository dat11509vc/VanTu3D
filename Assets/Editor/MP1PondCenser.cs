using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string PondCenserFolder = "Assets/LotusPond/Censer/";
    const string PondCenserName = "MP1 | Chiwei open censer at Quan Am pond";

    public static void InstallAndReviewPondCenser()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var statue = GameObject.Find(PondStatueName);
        var water = GameObject.Find("Pond__Water")?.GetComponent<Renderer>();
        if (!statue || !water)
            throw new InvalidOperationException("The existing Quan Am statue and water are required.");

        if (GameObject.Find(PondCenserName) is GameObject prior)
            UnityEngine.Object.DestroyImmediate(prior);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PondCenserFolder + "ChiweiCenser.fbx");
        if (!prefab) throw new InvalidOperationException("The selected original FBX is missing.");
        var root = new GameObject(PondCenserName);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
        var surfaces = root.GetComponentsInChildren<MeshRenderer>();
        int triangles = surfaces.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3);
        if (surfaces.Length != 5 || triangles != 11545)
            throw new InvalidOperationException($"The selected release must contain five meshes and 11,545 triangles, got {surfaces.Length} and {triangles}.");
        foreach (var surface in surfaces)
            surface.sharedMaterial = PondCenserMaterial();

        const float width = .72f;
        var original = PondCenserBounds(surfaces);
        float scale = width / Mathf.Max(original.size.x, original.size.z);
        model.transform.localScale *= scale;
        root.transform.rotation = Quaternion.Euler(0, 90, 0);
        var fitted = PondCenserBounds(surfaces);
        var center = new Vector2(-42.38f, statue.transform.position.z - 1.65f);
        var baseSize = new Vector3(.96f,.27f,.80f);
        if (center.x - baseSize.x*.5f < water.bounds.max.x + .65f ||
            center.x + baseSize.x*.5f > -41.65f)
            throw new InvalidOperationException($"Censer base must fit between bank and path. Position {center}, water edge {water.bounds.max.x:F3}.");

        Physics.SyncTransforms();
        float floor = CourtyardFloor(center);
        foreach (int x in new[] {-1,1})
        foreach (int z in new[] {-1,1})
        {
            var offset = new Vector2(x*baseSize.x*.44f, z*baseSize.z*.44f);
            if (Mathf.Abs(CourtyardFloor(center+offset)-floor) > .045f)
                throw new InvalidOperationException($"Censer unsupported at {center+offset}, floor {floor:F3}.");
        }
        root.transform.position = new Vector3(center.x,floor,center.y);
        model.transform.position += new Vector3(-fitted.center.x, baseSize.y-fitted.min.y, -fitted.center.z);
        fitted = PondCenserBounds(surfaces);
        var bodyRenderers = surfaces.Where(r => !r.name.StartsWith("xiang_low", StringComparison.Ordinal)).ToArray();
        var body = PondCenserBounds(bodyRenderers);
        var contact = root.AddComponent<BoxCollider>();
        float solidTop = body.max.y-floor;
        contact.center = Vector3.up*solidTop*.5f;
        contact.size = new Vector3(baseSize.z,solidTop,baseSize.x);
        if (Mathf.Abs(fitted.min.y-floor-baseSize.y) > .002f || body.size.y < .43f || body.size.y > .53f)
            throw new InvalidOperationException($"Unexpected installed silhouette {fitted.size:F3}, body {body.size:F3}, floor {floor:F3}.");

        var shoreStone = AssetDatabase.LoadAssetAtPath<Material>("Assets/LotusPond/Cut bank.mat");
        if (!shoreStone) throw new InvalidOperationException("Missing existing pond stone material.");
        var masonry = new Assembly((_,_) => Color.white);
        masonry.Beam(new Vector3(0,-.025f,0),new Vector3(0,.065f,0), baseSize.z,baseSize.x,.033f);
        masonry.Beam(new Vector3(0,.065f,0),new Vector3(0,.213f,0), .72f,.86f,.029f);
        masonry.Beam(new Vector3(0,.213f,0),new Vector3(0,baseSize.y,0), .78f,.93f,.030f);
        masonry.Store(root.transform,"Pond censer stone support",shoreStone,PondCenserFolder.TrimEnd('/'));

        const string notices = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string credit = "Chinese Incense Burner-LowPory-Material test — chiwei";
        if (!File.ReadAllText(notices).Contains(credit))
        {
            File.AppendAllText(notices, "\n" + credit +
                "\nSource: https://sketchfab.com/3d-models/chinese-incense-burner-lowpory-material-test-69dbb96caea84dcab6ac8fa83af78ff9" +
                "\nCC BY 4.0: https://creativecommons.org/licenses/by/4.0/" +
                "\nAdaptation: imported as FBX, packed source material channels for URP, uniform scene placement.\n");
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the censer in MP1Visit.");
        Debug.Log($"POND CENSER INSTALLED x={fitted.center.x:F3} z={fitted.center.z:F3} y={floor:F3} scale={scale:F5} bounds={fitted.size:F3} body={body.size:F3} triangles={triangles}");
        Review("pond-censer");
    }

    static Bounds PondCenserBounds(MeshRenderer[] surfaces)
    {
        var bounds = surfaces[0].bounds;
        foreach (var surface in surfaces.Skip(1)) bounds.Encapsulate(surface.bounds);
        return bounds;
    }

    static Material PondCenserMaterial()
    {
        const string assetPath = PondCenserFolder + "ChiweiCenser.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (material) return material;

        Texture2D Texture(string fileName, bool srgb, bool normal = false, bool alpha = false)
        {
            string path = PondCenserFolder + fileName;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new InvalidOperationException("Missing original source map " + path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Chiwei original incense burner" };
        material.SetTexture("_BaseMap", Texture("xianglu_t_baseColor.jpeg", true));
        material.SetTexture("_BumpMap", Texture("xianglu_t_normal.png", false, normal:true));
        var packed = Texture("ChiweiCenserMetallicSmoothness.png", false, alpha:true);
        material.SetTexture("_MetallicGlossMap", packed);
        material.SetTexture("_OcclusionMap", packed);
        material.SetTexture("_EmissionMap", Texture("xianglu_t_emissive.jpeg", true));
        material.SetColor("_EmissionColor", Color.white);
        material.SetFloat("_OcclusionStrength", .5f);
        material.SetFloat("_Smoothness", 1f);
        material.SetFloat("_Cull", 0f);
        foreach (string feature in new[] {"_NORMALMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP","_EMISSION"})
            material.EnableKeyword(feature);
        AssetDatabase.CreateAsset(material, assetPath);
        return material;
    }

    static IEnumerator ComparePondCenser(UXApp app)
    {
        var root = GameObject.Find(PondCenserName);
        var statue = GameObject.Find(PondStatueName);
        var contact = root ? root.GetComponent<BoxCollider>() : null;
        var stone = root ? root.transform.Find("Pond censer stone support") : null;
        if (!contact || !stone || !statue) throw new InvalidOperationException("Saved scene is missing the pond censer and support.");
        float z = root.transform.position.z;
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        Place(app,new Vector3(-40,.05f,z-5));
        var motor = new LocalMotor(app.actor) { Speed=3.2f };
        var path = new[] {new Vector2(-40,z), new Vector2(-41.3f,z), new Vector2(-40,z), new Vector2(-40,z+5)};
        var rows = new System.Collections.Generic.List<string> {"stage,x,z,foot_y"};
        for (int i=0;i<path.Length;i++)
        {
            bool arrived = false;
            for (int step=0;step<300;step++)
            {
                var pos=app.actor.transform.position;
                var delta=path[i]-new Vector2(pos.x,pos.z);
                if(delta.sqrMagnitude<.12f*.12f)
                {
                    motor.HardStop();
                    rows.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.z:F3},{pos.y:F3}"));
                    arrived=true;
                    break;
                }
                motor.SetIntent(delta.normalized,0);
                motor.Tick(1f/60f);
                if(step%8==0) yield return null;
            }
            if(!arrived) throw new InvalidOperationException($"Pond walk stopped before {path[i]:F2} at {app.actor.transform.position:F3}.");

            if(i!=1) continue;
            var start=new Vector3(-40,.49f,z);
            if(!contact.Raycast(new Ray(start,Vector3.left),out var hit,4) || hit.distance<1.65f)
                throw new InvalidOperationException("Pond incense burner blocks the walkway or has no side contact.");
            for(int push=0;push<65;push++)
            {
                motor.SetIntent(Vector2.left,0);
                motor.Tick(1f/60f);
                if(push%8==0) yield return null;
            }
            motor.HardStop();
            var stopped=app.actor.transform.position;
            if(stopped.x < -41.91f || stopped.x > -41.40f || Mathf.Abs(stopped.y-.025f)>.045f)
                throw new InvalidOperationException($"Censer contact stopped the visitor at an unexpected position {stopped:F3}.");
            rows.Add(FormattableString.Invariant($"contact,{stopped.x:F3},{stopped.z:F3},{stopped.y:F3}"));
            for(int settle=0;settle<24;settle++) yield return null;
            var view=app.view;
            view.transform.position=new Vector3(-39.82f,2.02f,z-4.45f);
            view.transform.LookAt(Vector3.Lerp(root.transform.position,statue.transform.position,.38f)+Vector3.up*1.12f);
            view.fieldOfView=57;
            Picture(view,"pond-censer-route",1440,810);
            view.transform.position=new Vector3(-40.23f,1.62f,z-2.12f);
            view.transform.LookAt(root.transform.position+Vector3.up*.63f);
            view.fieldOfView=48;
            Picture(view,"pond-censer-detailed",1100,880);
        }
        File.WriteAllLines(Evidence+"pond-censer-route.csv",rows);
        Debug.Log("POND CENSER ROUTE COMPLETE (approach, side stop, return and continue on the existing path).");
    }
}
