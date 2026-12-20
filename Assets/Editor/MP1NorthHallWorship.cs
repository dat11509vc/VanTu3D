using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string NorthWorshipFolder = "Assets/NorthHall/Worship/";
    const string NorthWorshipRoot = "NT1 | lower table for the ancestor hall";
    const string NorthWorshipUpper = "NT1 | upper altar review";
    const string NorthWorshipFigure = "AncestorHunnuDamo";
    const string NorthWorshipLight = "NT1 | bounced daylight on upper altar";
    const float NorthWorshipFigureHeight = 1.08f;
    const float NorthWorshipFigurePreviousHeight = .62f;
    const string NorthWorshipCenser = "AncestorKcdfCenser";
    const string NorthWorshipLamp = "AncestorUnhyunCandlestick";
    const string NorthDetail = "Assets/NorthHall/NT1Close.unity";

    public static void InstallAndReviewNorthWorshipTable()
    {
        EditorSceneManager.OpenScene(Scene);
        var detail = EditorSceneManager.OpenScene(NorthDetail, OpenSceneMode.Additive);
        if (detail.GetRootGameObjects().First().name != "NT1 | close exterior")
            throw new InvalidOperationException("The original exterior must remain the first root used by the residency component.");
        foreach (var previous in detail.GetRootGameObjects().Where(o => o.name == NorthWorshipRoot))
            UnityEngine.Object.DestroyImmediate(previous);
        var root = new GameObject(NorthWorshipRoot);
        SceneManager.MoveGameObjectToScene(root,detail);

        var position = new Vector3(0, .45f, 82.63f);
        Physics.SyncTransforms();
        foreach (float x in new[] {-.98f,0f,.98f})
        foreach (float z in new[] {82.43f,82.83f})
        {
            if (!Physics.Raycast(new Vector3(x,.81f,z),Vector3.down,out var hit,.52f,
                                 Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || Mathf.Abs(hit.point.y-position.y)>.032f)
                throw new InvalidOperationException($"NT1 ground does not support the table at ({x},{z}).");
        }
        var material = NorthWorshipMaterial();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NorthWorshipFolder+"ConsoleTable.fbx");
        if (!prefab) throw new InvalidOperationException("Could not import the verified source bytes.");
        var console = (GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
        console.transform.localScale *= 1.33f;
        var renderer = console.GetComponentInChildren<MeshRenderer>();
        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
        if (mesh.triangles.Length/3 != 13648 || mesh.uv.Length != mesh.vertexCount)
            throw new InvalidOperationException("Incorrect NT1 console mesh or UVs.");
        renderer.sharedMaterial = material;
        var bounds = renderer.bounds;
        root.transform.position = position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        bounds = renderer.bounds;
        if (Mathf.Abs(bounds.size.x-2.287f)>.035f || Mathf.Abs(bounds.size.y-.879f)>.025f)
            throw new InvalidOperationException($"Incorrect source console scale {bounds.size}.");
        var contact = root.AddComponent<BoxCollider>();
        contact.center = root.transform.InverseTransformPoint(bounds.center);
        contact.size = bounds.size;
        Debug.Log($"NT1 WORSHIP TABLE at {position:F3}, size {bounds.size:F3}, 13648 triangles, uniform x1.33.");

        const string notices = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string credit = "Chinese Console Table — Kirill Sannikov / Poly Haven";
        if (!File.ReadAllText(notices).Contains(credit))
            File.AppendAllText(notices,"\n"+credit+"\nhttps://polyhaven.com/a/chinese_console_table\nCC0 1.0: https://polyhaven.com/license\n");

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(detail);
        if (!EditorSceneManager.SaveScene(detail)) throw new InvalidOperationException("Could not save the ancestor hall detail.");
        if (!EditorSceneManager.CloseScene(detail,true)) throw new InvalidOperationException("Could not close the additive authoring scene.");
        Review("north-worship-table");
    }

    public static void InstallAndReviewNorthWorshipUpper()
    {
        var cabinetMaterial = NorthWorshipMaterial("AncestorUpperCabinet", "AncestorUpperCabinetBase.jpg",
            "AncestorUpperCabinetNormal.jpg", "AncestorUpperCabinetMetalSmooth.png");
        var figureMaterial = NorthWorshipMaterial("AncestorHunnuDamo", "AncestorHunnuDamoBase.jpeg",
            "AncestorHunnuDamoNormal.png", "AncestorHunnuDamoMetalSmooth.png");
        EditorSceneManager.OpenScene(Scene);
        var detail = EditorSceneManager.OpenScene(NorthDetail, OpenSceneMode.Additive);
        if (detail.GetRootGameObjects().First().name != "NT1 | close exterior" ||
            !detail.GetRootGameObjects().Any(o => o.name == NorthWorshipRoot))
            throw new InvalidOperationException("Expected the exterior and the saved lower table.");
        foreach (var old in detail.GetRootGameObjects().Where(o=>o.name==NorthWorshipUpper))
            UnityEngine.Object.DestroyImmediate(old);
        var upper = new GameObject(NorthWorshipUpper);
        SceneManager.MoveGameObjectToScene(upper,detail);
        Vector3 basePosition = new(0,.45f,83.92f);
        Physics.SyncTransforms();
        foreach(float x in new[] {-1.11f,0f,1.11f})
        foreach(float z in new[] {83.67f,84.17f})
            if(!Physics.Raycast(new Vector3(x,.82f,z),Vector3.down,out var hit,.53f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y-.45f)>.035f)
                throw new InvalidOperationException($"No level floor for the rear cabinet at {x:F2}, {z:F2}.");
        var cabinet = PlaceNorthWorshipSource(upper.transform,"AncestorUpperCabinet",cabinetMaterial,6775,
            basePosition, .55f, false, 180);
        var cabinetBounds = NorthWorshipBounds(cabinet);
        if(cabinetBounds.size.y<1.06f || cabinetBounds.size.y>1.16f ||
           cabinetBounds.min.z<83.48f || cabinetBounds.max.z>84.48f)
            throw new InvalidOperationException($"Upper cabinet overlaps the room or lower table: {cabinetBounds}.");
        float shelf = NorthWorshipTop(cabinet,basePosition.z);
        if(shelf<1.45f || shelf>1.57f) throw new InvalidOperationException($"Could not measure a stable tabletop: {shelf:F3}.");
        var solid = upper.AddComponent<BoxCollider>();
        solid.center=cabinetBounds.center;
        solid.size=cabinetBounds.size;
        var figure = PlaceNorthWorshipSource(upper.transform,NorthWorshipFigure,figureMaterial,114490,
            new Vector3(0,shelf,basePosition.z), NorthWorshipFigureHeight, true, 90);
        var figureBounds = NorthWorshipBounds(figure);
        CheckNorthFigureFit(figure, cabinet, shelf);

        const string notices = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string credit = "Chinese Commode — Kirill Sannikov / Poly Haven";
        if (!File.ReadAllText(notices).Contains(credit))
            File.AppendAllText(notices,"\n"+credit+"\nhttps://polyhaven.com/a/chinese_commode\nCC0 1.0: https://polyhaven.com/license\n"+
                "\nBodhidharma Boxwood Carving — sculpture by Liang Fengzhu; digitized and released by HUNNU Culture Heritage Digital Center\n"+
                "https://sketchfab.com/3d-models/bodhidharma-boxwood-carving-bbbc241848e646fa9f02742d009897cf\n"+
                "CC BY 4.0: https://creativecommons.org/licenses/by/4.0/\nAdaptation: FBX format, original texture channels mapped to URP, uniform display scale.\n");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(detail);
        if(!EditorSceneManager.SaveScene(detail) || !EditorSceneManager.CloseScene(detail,true))
            throw new InvalidOperationException("Could not save the NT1 rear assembly.");
        Debug.Log($"NT1 WORSHIP UPPER cabinet {cabinetBounds.size:F3}, support y={shelf:F3}, figure {figureBounds.size:F3}.");
        Review("north-worship-table");
    }

    public static void ResizeAndReviewNorthWorshipFigure()
    {
        EditorSceneManager.OpenScene(Scene);
        var detail = EditorSceneManager.OpenScene(NorthDetail, OpenSceneMode.Additive);
        var upper = detail.GetRootGameObjects().Single(root => root.name == NorthWorshipUpper);
        var figure = upper.transform.Find(NorthWorshipFigure).gameObject;
        var cabinet = upper.transform.Find("AncestorUpperCabinet").gameObject;
        var original = NorthWorshipBounds(figure);
        float support = NorthWorshipTop(cabinet, original.center.z, original.center.x);
        ResizeNorthWorshipFigure(figure, NorthWorshipFigureHeight);
        CheckNorthFigureFit(figure, cabinet, support);
        var resized = NorthWorshipBounds(figure);
        EditorSceneManager.MarkSceneDirty(detail);
        if (!EditorSceneManager.SaveScene(detail) || !EditorSceneManager.CloseScene(detail, true))
            throw new InvalidOperationException("Could not save the NT1 figure transform.");
        Debug.Log($"NT1 FIGURE RESIZED from {original.size:F3} to {resized.size:F3}; support y={support:F3}.");
        Review("north-worship-figure");
    }

    public static void InstallAndReviewNorthWorshipLight()
    {
        EditorSceneManager.OpenScene(Scene);
        var detail = EditorSceneManager.OpenScene(NorthDetail, OpenSceneMode.Additive);
        var upper = detail.GetRootGameObjects().Single(root => root.name == NorthWorshipUpper);
        var previous = upper.transform.Find(NorthWorshipLight);
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var source = new GameObject(NorthWorshipLight);
        source.transform.SetParent(upper.transform, false);
        source.transform.position = new Vector3(-.48f, 2.87f, 81.82f);
        source.transform.LookAt(new Vector3(0, 2.13f, 83.92f));
        var light = source.AddComponent<Light>();
        light.type = LightType.Spot;
        light.range = 3.20f;
        light.spotAngle = 47;
        light.innerSpotAngle = 32;
        light.intensity = 6.4f;
        light.color = new Color(.99f, .97f, .93f);
        light.shadows = LightShadows.None;
        light.lightmapBakeType = LightmapBakeType.Realtime;
        EditorSceneManager.MarkSceneDirty(detail);
        if (!EditorSceneManager.SaveScene(detail) || !EditorSceneManager.CloseScene(detail, true))
            throw new InvalidOperationException("Could not save the NT1 local light.");
        Review("north-worship-light");
    }

    static void ResizeNorthWorshipFigure(GameObject figure, float height)
    {
        var before = NorthWorshipBounds(figure);
        figure.transform.localScale *= height / before.size.y;
        var after = NorthWorshipBounds(figure);
        figure.transform.position += new Vector3(before.center.x - after.center.x, before.min.y - after.min.y,
            before.center.z - after.center.z);
    }

    static void CheckNorthFigureFit(GameObject figure, GameObject cabinet, float support)
    {
        var bounds = NorthWorshipBounds(figure);
        var surface = NorthWorshipBounds(cabinet);
        if (Mathf.Abs(bounds.size.y - NorthWorshipFigureHeight) > .004f ||
            Mathf.Abs(bounds.min.y - support) > .002f ||
            bounds.min.z < surface.min.z + .09f || bounds.max.z > surface.max.z - .09f ||
            bounds.min.x < surface.min.x + .09f || bounds.max.x > surface.max.x - .09f)
            throw new InvalidOperationException($"The tabletop and figure do not fit: {bounds}.");
        foreach (float x in new[] { bounds.min.x, bounds.max.x })
        foreach (float z in new[] { bounds.min.z, bounds.max.z })
            if (Mathf.Abs(NorthWorshipTop(cabinet, z, x) - support) > .025f)
                throw new InvalidOperationException($"The figure envelope extends past the usable tabletop at ({x:F3}, {z:F3}).");
    }

    public static void InstallAndReviewNorthWorshipCenser()
    {
        var material = NorthWorshipMaterial(NorthWorshipCenser,"AncestorKcdfCenserBase.jpeg",
            "AncestorKcdfCenserNormal.jpeg",null,1f-.957705149f);
        EditorSceneManager.OpenScene(Scene);
        var detail = EditorSceneManager.OpenScene(NorthDetail,OpenSceneMode.Additive);
        var table = detail.GetRootGameObjects().Single(o=>o.name==NorthWorshipRoot);
        if(!detail.GetRootGameObjects().Any(o=>o.name==NorthWorshipUpper))
            throw new InvalidOperationException("Save the rear altar before the censer.");
        var previous=table.transform.Find(NorthWorshipCenser);
        if(previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        Vector3 center = new(0,NorthWorshipTop(table,82.63f),82.63f);
        if(center.y<1.27f || center.y>1.33f)
            throw new InvalidOperationException($"Could not find center of NT1 table: {center.y:F3}.");
        var censer = PlaceNorthWorshipSource(table.transform,NorthWorshipCenser,material,100000,
            center,.27f,true,0);
        var bounds=NorthWorshipBounds(censer);
        if(bounds.size.z>.33f || bounds.min.y<center.y-.001f)
            throw new InvalidOperationException($"Censer does not fit the original table: {bounds}.");
        const string notices = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string credit = "KCDF Incense Burner — Korea Craft & Design Foundation";
        if(!File.ReadAllText(notices).Contains(credit))
            File.AppendAllText(notices,"\n"+credit+"\nhttps://sketchfab.com/3d-models/kcdf-incense-burner-8413e44a5b6143e28c9832ba0ffb71e7\n"+
                "CC BY 4.0: https://creativecommons.org/licenses/by/4.0/\nAdaptation: FBX format, original texture channels mapped to URP, uniform display scale.\n");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(detail);
        if(!EditorSceneManager.SaveScene(detail) || !EditorSceneManager.CloseScene(detail,true))
            throw new InvalidOperationException("Could not save the NT1 censer.");
        Debug.Log($"NT1 WORSHIP CENSER sizes {bounds.size:F3}, support {center:F3}.");
        Review("north-worship-table");
    }

    public static void InstallAndReviewNorthWorshipLamps()
    {
        var material = NorthWorshipMaterial(NorthWorshipLamp, "AncestorUnhyunCandlestickBase.png",
            "AncestorUnhyunCandlestickNormal.png", "AncestorUnhyunCandlestickMetalSmooth.png");
        material.SetTexture("_OcclusionMap", material.GetTexture("_MetallicGlossMap"));
        material.EnableKeyword("_OCCLUSIONMAP");
        EditorUtility.SetDirty(material);
        EditorSceneManager.OpenScene(Scene);
        var detail = EditorSceneManager.OpenScene(NorthDetail, OpenSceneMode.Additive);
        var table = detail.GetRootGameObjects().Single(o => o.name == NorthWorshipRoot);
        if (!table.transform.Find(NorthWorshipCenser))
            throw new InvalidOperationException("Expected the existing censer between the candlesticks.");
        var source = table.transform.Find("ConsoleTable");
        if (!source)
            throw new InvalidOperationException("Could not locate the original table instance.");
        var surface = NorthWorshipBounds(source.gameObject);
        foreach (var previous in table.transform.Cast<Transform>().Where(t => t.name.StartsWith(NorthWorshipLamp, StringComparison.Ordinal)).ToArray())
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
        foreach (float x in new[] { -.77f, .77f })
        {
            const float z = 82.63f;
            float height = NorthWorshipTop(source.gameObject, z, x);
            if (height < 1.27f || height > 1.33f)
                throw new InvalidOperationException($"No tabletop contact at ({x:F3}, {z:F3}).");
            var lamp = PlaceNorthWorshipSource(table.transform, NorthWorshipLamp, material, 41088,
                new Vector3(x, height, z), .40f, true, 0);
            lamp.name += x < 0 ? " | west" : " | east";
            var bounds = NorthWorshipBounds(lamp);
            if (bounds.min.z < surface.min.z + .06f || bounds.max.z > surface.max.z - .06f ||
                bounds.min.x < surface.min.x + .06f || bounds.max.x > surface.max.x - .06f ||
                Mathf.Abs(bounds.min.y - height) > .002f)
                throw new InvalidOperationException($"The candlestick overhangs the table: {bounds}.");
            Debug.Log($"NT1 CANDLESTICK {lamp.name}, footprint {bounds.size:F3}, contact ({x:F3}, {height:F3}, {z:F3}).");
        }
        const string notices = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string credit = "Unhyun_ Candlestick_01 — National Heritage Administration (Korea Heritage Service)";
        if (!File.ReadAllText(notices).Contains(credit))
            File.AppendAllText(notices, "\n" + credit + "\nhttps://sketchfab.com/3d-models/unhyun--candlestick-01-a725920044c748af81abab735f8e8cf1\n"+
                "CC BY 4.0: https://creativecommons.org/licenses/by/4.0/\nAdaptation: FBX format, original texture channels mapped to URP, uniform display scale.\n");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(detail);
        if (!EditorSceneManager.SaveScene(detail) || !EditorSceneManager.CloseScene(detail, true))
            throw new InvalidOperationException("Could not save the NT1 candlesticks.");
        Review("north-worship-table");
    }

    static float NorthWorshipTop(GameObject model,float z,float x=0)
    {
        var temporary = new List<MeshCollider>();
        try
        {
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var surface = filter.gameObject.AddComponent<MeshCollider>();
                surface.sharedMesh=filter.sharedMesh;
                temporary.Add(surface);
            }
            Physics.SyncTransforms();
            var ray=new Ray(new Vector3(x,2.20f,z),Vector3.down);
            return temporary.Select(c=>c.Raycast(ray,out var hit,1.2f) && hit.normal.y>.8f ? hit.point.y : 0).Max();
        }
        finally
        {
            foreach(var collider in temporary) UnityEngine.Object.DestroyImmediate(collider);
        }
    }

    static GameObject PlaceNorthWorshipSource(Transform parent,string asset,Material material,int triangles,
        Vector3 position,float desiredScale,bool byHeight,float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NorthWorshipFolder+asset+".fbx");
        if(!prefab) throw new InvalidOperationException("Missing source model "+asset);
        var holder = new GameObject(asset);
        holder.transform.SetParent(parent,false);
        holder.transform.rotation=Quaternion.Euler(0,yaw,0);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab,holder.transform);
        var renderers=model.GetComponentsInChildren<MeshRenderer>();
        var meshes=model.GetComponentsInChildren<MeshFilter>().Select(m=>m.sharedMesh);
        if(meshes.Sum(m=>m.triangles.Length/3)!=triangles || meshes.Any(m=>m.uv.Length!=m.vertexCount))
            throw new InvalidOperationException("Triangle or UV check failed for "+asset);
        foreach(var renderer in renderers) renderer.sharedMaterial=material;
        var original=NorthWorshipBounds(holder);
        holder.transform.localScale *= byHeight ? desiredScale/original.size.y : desiredScale;
        var bounds=NorthWorshipBounds(holder);
        holder.transform.position+=position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        return holder;
    }

    static Bounds NorthWorshipBounds(GameObject model)
    {
        var renderers=model.GetComponentsInChildren<MeshRenderer>();
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static Material NorthWorshipMaterial(string asset = "ConsoleTable",
        string diffuse = "chinese_console_table_diff_1k.jpg", string normal = "chinese_console_table_nor_gl_1k.jpg",
        string mask = "ConsoleTableMetallicSmoothness.png",float smoothness=1)
    {
        string path = NorthWorshipFolder+asset+".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        Texture2D Load(string fileName, bool srgb, TextureImporterType type, TextureImporterAlphaSource alpha)
        {
            string asset = NorthWorshipFolder+fileName;
            var importer = (TextureImporter)AssetImporter.GetAtPath(asset);
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.alphaSource = alpha;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
        }
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap",Load(diffuse,true,TextureImporterType.Default,TextureImporterAlphaSource.None));
        material.SetTexture("_BumpMap",Load(normal,false,TextureImporterType.NormalMap,TextureImporterAlphaSource.None));
        material.SetFloat("_Cull",0);
        material.SetFloat("_Metallic",0);
        material.SetFloat("_Smoothness",smoothness);
        material.EnableKeyword("_NORMALMAP");
        if(mask!=null)
        {
            material.SetTexture("_MetallicGlossMap",Load(mask,false,TextureImporterType.Default,TextureImporterAlphaSource.FromInput));
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static IEnumerator CompareNorthWorshipTable(UXApp app, bool figureOnly, bool lightOnly)
    {
        var residency = UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();
        if (!residency) throw new InvalidOperationException("Missing NT1 runtime streaming.");
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        Place(app,new Vector3(0,.05f,74.1f));
        float deadline = Time.realtimeSinceStartup+22;
        while (!residency.Bound && Time.realtimeSinceStartup<deadline) yield return null;
        var table = GameObject.Find(NorthWorshipRoot);
        if (!residency.Bound || !table || table.scene.name != NorthHallResidency.DetailScene)
            throw new InvalidOperationException("The installed console did not load through NT1 streaming.");
        var upper = GameObject.Find(NorthWorshipUpper);
        var censer = table.transform.Find(NorthWorshipCenser);
        var lamps = table.transform.Cast<Transform>()
            .Where(t => t.name.StartsWith(NorthWorshipLamp, StringComparison.Ordinal)).OrderBy(t => t.position.x).ToArray();
        if (lamps.Length != 0 && (lamps.Length != 2 ||
            Mathf.Abs(lamps[0].position.x + lamps[1].position.x) > .003f ||
            lamps.Any(lamp => lamp.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3) != 41088)))
            throw new InvalidOperationException("Expected the exact lamp model on both sides of the censer.");
        if(censer && (censer.position.z<82.4f || censer.position.z>82.9f ||
            censer.GetComponentsInChildren<MeshRenderer>().Length!=1))
            throw new InvalidOperationException("Expected the saved KCDF censer on the front table.");
        var upperCollider=upper ? upper.GetComponent<BoxCollider>() : null;
        if(upper && (!upperCollider || !upperCollider.Raycast(new Ray(new Vector3(0,1.1f,83.1f),Vector3.forward),out var upperHit,1.3f) ||
                     upperHit.point.z<83.48f || upper.GetComponentsInChildren<MeshRenderer>().Length!=5))
            throw new InvalidOperationException("The saved rear group does not match its scene or contact bounds.");
        var contact = table.GetComponent<BoxCollider>();
        if (!contact || !contact.Raycast(new Ray(new Vector3(0,.99f,81.3f),Vector3.forward),out var tableHit,2) ||
            tableHit.point.z <82.36f)
            throw new InvalidOperationException("The table collision does not agree with its front depth.");

        if (figureOnly || lightOnly)
        {
            var figure = upper.transform.Find(NorthWorshipFigure).gameObject;
            var meshes = figure.GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh);
            if (meshes.Sum(mesh => mesh.triangles.Length / 3) != 114490 ||
                meshes.Any(mesh => mesh.uv.Length != mesh.vertexCount) ||
                Mathf.Abs(NorthWorshipBounds(figure).size.y - NorthWorshipFigureHeight) > .004f)
                throw new InvalidOperationException("The streamed figure does not match the resized source.");
            if (lightOnly)
            {
                var altarLight = upper.transform.Find(NorthWorshipLight).GetComponent<Light>();
                if (altarLight.type != LightType.Spot || !altarLight.enabled || altarLight.shadows != LightShadows.None)
                    throw new InvalidOperationException("The streamed NT1 spotlight must be enabled without shadows.");
                CaptureNorthWorshipLight(app, altarLight);
                Debug.Log("NT1 LIGHT REVIEW COMPLETE: light verified in loaded NT1Close, altar colliders intact.");
            }
            else
            {
                CaptureNorthWorshipFigure(app, figure);
                Debug.Log("NT1 FIGURE REVIEW COMPLETE: streamed source mesh with the new scale, unchanged supporting colliders.");
            }
            yield break;
        }

        var motor = new LocalMotor(app.actor) { Speed=3.2f };
        var rows = new List<string> {"stage,x,z,foot_y"};
        for(int i=0;i<170;i++)
        {
            motor.SetIntent(Vector2.up,0);
            motor.Tick(1f/60);
            if(i%8==0) yield return null;
        }
        motor.HardStop();
        var stopped = app.actor.transform.position;
        if (stopped.z<78.10f || stopped.z>79.0f || stopped.y<.43f)
            throw new InvalidOperationException($"Unexpected use of the existing NT1 threshold: {stopped:F3}.");
        rows.Add(FormattableString.Invariant($"porch-door,{stopped.x:F3},{stopped.z:F3},{stopped.y:F3}"));

        var camera = app.view;
        camera.transform.position = new Vector3(3.6f,2.12f,74.75f);
        camera.transform.LookAt(new Vector3(0,3.1f,79f));
        camera.fieldOfView = 59;
        Picture(camera,"nt1-worship-porch",1440,810);

        // Interior cameras and this temporary bounce light are review-only. The door stays closed.
        var light = CreateNorthWorshipReviewLight();
        yield return null;
        camera.transform.position = new Vector3(.03f,1.96f,79.63f);
        camera.transform.LookAt(new Vector3(0,1.10f,82.7f));
        camera.fieldOfView = 51;
        if(upper)
        {
            camera.transform.LookAt(new Vector3(0,1.40f,83.1f));
            upper.SetActive(false);
            Picture(camera,"nt1-worship-upper-before",1440,810);
            upper.SetActive(true);
            Picture(camera,"nt1-worship-upper-after",1440,810);
            camera.transform.position=new Vector3(1.98f,2.08f,81.46f);
            camera.transform.LookAt(new Vector3(0,1.60f,83.54f));
            camera.fieldOfView=52;
            Picture(camera,"nt1-worship-upper-oblique",1200,900);
            camera.transform.position=new Vector3(.05f,1.88f,82.63f);
            camera.transform.LookAt(new Vector3(0,1.82f,83.92f));
            camera.fieldOfView=37;
            app.OverrideViewport(800,880,new Rect(0,0,800,880));
            Picture(camera,"nt1-worship-damo-face-hands",800,880);
            app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
            if (lamps.Length == 2)
            {
                camera.transform.position = new Vector3(.0f, 1.89f, 80.72f);
                camera.transform.LookAt(new Vector3(0, 1.43f, 83.1f));
                camera.fieldOfView = 55;
                foreach (var lamp in lamps) lamp.gameObject.SetActive(false);
                Picture(camera, "nt1-worship-lamps-before", 1440, 810);
                foreach (var lamp in lamps) lamp.gameObject.SetActive(true);
                Picture(camera, "nt1-worship-lamps-after", 1440, 810);
            }
            if(censer)
            {
                camera.transform.position=new Vector3(.64f,1.91f,81.84f);
                camera.transform.LookAt(NorthWorshipBounds(censer.gameObject).center);
                camera.fieldOfView=41;
                Picture(camera,"nt1-worship-kcdf-censer",1100,880);
            }
        }
        else
        {
            table.SetActive(false);
            Picture(camera,"nt1-worship-inside-before",1440,810);
            table.SetActive(true);
            Picture(camera,"nt1-worship-inside",1440,810);
            camera.transform.position=new Vector3(1.82f,1.88f,80.89f);
            camera.transform.LookAt(new Vector3(0,1.03f,82.63f));
            camera.fieldOfView=53;
            Picture(camera,"nt1-worship-table-detail",1200,900);
        }
        UnityEngine.Object.Destroy(light.gameObject);

        for(int i=0;i<95;i++)
        {
            motor.SetIntent(Vector2.down,0);
            motor.Tick(1f/60);
            if(i%8==0) yield return null;
        }
        motor.HardStop();
        var end=app.actor.transform.position;
        if(end.z>74.3f || end.y>.11f)
            throw new InvalidOperationException($"Could not return to HC2 from the NT1 porch: {end:F3}.");
        rows.Add(FormattableString.Invariant($"back-to-court,{end.x:F3},{end.z:F3},{end.y:F3}"));
        File.WriteAllLines(Evidence+"nt1-worship-route.csv",rows);
        Debug.Log("NT1 WORSHIP REVIEW COMPLETE: streamed table and collider, closed door held, return to HC2 confirmed.");
    }

    static Light CreateNorthWorshipReviewLight()
    {
        var light = new GameObject("NT1 editor reference fill").AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 6;
        light.intensity = 3.8f;
        light.color = new Color(.99f, .94f, .85f);
        light.transform.position = new Vector3(-.9f, 2.48f, 80.65f);
        return light;
    }

    static void CaptureNorthWorshipFigure(UXApp app, GameObject figure)
    {
        var camera = app.view;
        camera.transform.position = new Vector3(0, 1.89f, 80.72f);
        camera.transform.LookAt(new Vector3(0, 1.65f, 83.1f));
        camera.fieldOfView = 55;
        Picture(camera, "nt1-worship-damo-scale-scene-light", 1440, 810);
        var light = CreateNorthWorshipReviewLight();
        var position = figure.transform.position;
        var scale = figure.transform.localScale;
        ResizeNorthWorshipFigure(figure, NorthWorshipFigurePreviousHeight);
        Picture(camera, "nt1-worship-damo-scale-before", 1440, 810);
        figure.transform.localScale = scale;
        figure.transform.position = position;
        Picture(camera, "nt1-worship-damo-scale-after", 1440, 810);
        light.transform.position = new Vector3(-.55f, 2.66f, 82.2f);
        app.OverrideViewport(900, 1100, new Rect(0, 0, 900, 1100));
        camera.transform.position = new Vector3(.36f, 2.12f, 82.64f);
        camera.transform.LookAt(new Vector3(0, 2.20f, 83.92f));
        camera.fieldOfView = 34;
        Picture(camera, "nt1-worship-damo-scale-face-hands", 900, 1100);
        UnityEngine.Object.Destroy(light.gameObject);
    }

    static void CaptureNorthWorshipLight(UXApp app, Light light)
    {
        var camera = app.view;
        camera.transform.position = new Vector3(0, 1.89f, 80.72f);
        camera.transform.LookAt(new Vector3(0, 1.65f, 83.1f));
        camera.fieldOfView = 55;
        light.enabled = false;
        Picture(camera, "nt1-worship-light-before", 1440, 810);
        light.enabled = true;
        Picture(camera, "nt1-worship-light-after", 1440, 810);

        app.OverrideViewport(900, 1100, new Rect(0, 0, 900, 1100));
        camera.transform.position = new Vector3(.24f, 2.03f, 81.40f);
        camera.transform.LookAt(new Vector3(0, 2.10f, 83.92f));
        camera.fieldOfView = 39;
        Picture(camera, "nt1-worship-light-portrait", 900, 1100);

        app.OverrideViewport(1440, 810, new Rect(0, 0, 1440, 810));
        camera.transform.position = new Vector3(3.6f, 2.12f, 74.75f);
        camera.transform.LookAt(new Vector3(0, 3.1f, 79f));
        camera.fieldOfView = 59;
        light.enabled = false;
        Picture(camera, "nt1-worship-light-porch-before", 1440, 810);
        light.enabled = true;
        Picture(camera, "nt1-worship-light-porch-after", 1440, 810);
    }
}
