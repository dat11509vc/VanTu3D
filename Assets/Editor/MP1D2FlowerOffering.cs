using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string D2OfferingName="D2 | cúc vàng và bình gốm Việt";

    public static void InstallAndReviewD2FlowerOffering()
    {
        EditorSceneManager.OpenScene(Scene);
        var detail=EditorSceneManager.OpenScene(EastWorshipScene,OpenSceneMode.Additive);
        var altar=detail.GetRootGameObjects().Single(root=>root.name==ApprovedEast);
        var boundary=altar.transform.Find("D2 | visitor boundary");
        if(!boundary) throw new InvalidOperationException("Missing the current visitor boundary.");
        var table=altar.transform.Find("ConsoleTable").gameObject;
        var tableBounds=NorthWorshipBounds(table);
        var previous=altar.transform.Find(D2OfferingName);
        if(previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        const string fillName="D2 | light across offerings";
        var previousFill=altar.transform.Find(fillName);
        if(previousFill) UnityEngine.Object.DestroyImmediate(previousFill.gameObject);
        var root=new GameObject(D2OfferingName);
        root.transform.SetParent(altar.transform,false);
        var vase=OfferingSurface(false);
        var flower=OfferingSurface(true);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(EastWorshipFolder+"D2FlowerOffering.fbx");
        if(!model) throw new InvalidOperationException("The inspected FBX is unavailable.");
        var fixedObjects=altar.transform.Cast<Transform>()
            .Where(child=>child.name==NorthWorshipCenser||child.name==NorthWorshipLamp)
            .Select(child=>NorthWorshipBounds(child.gameObject)).ToArray();
        if(fixedObjects.Length!=3) throw new InvalidOperationException("The existing censer and both lamps must be present.");
        foreach(var (x,yaw) in new[]{(54.60f,18f),(55.40f,-22f)})
        {
            const float z=-22.588f;
            float support=NorthWorshipTop(table,z,x);
            if(support<1.64f||support>1.75f) throw new InvalidOperationException($"Missing contact for vase at {x:F2}.");
            var item=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
            item.transform.rotation=Quaternion.Euler(0,yaw,0);
            var filters=item.GetComponentsInChildren<MeshFilter>();
            if(filters.Length!=2) throw new InvalidOperationException("The exact vase and chrysanthemum meshes are expected.");
            var pot=filters.Single(filter=>filter.name.StartsWith("Mia102199Vase",StringComparison.Ordinal));
            var stem=filters.Single(filter=>filter.name.StartsWith("KhsChrysanthemum",StringComparison.Ordinal));
            VerifyOfferingMesh(pot,64000,vase);
            VerifyOfferingMesh(stem,8938,flower);
            var pottery=pot.GetComponent<MeshRenderer>();
            var baseBounds=pottery.bounds;
            item.transform.position+=new Vector3(x,support,z)-new Vector3(baseBounds.center.x,baseBounds.min.y,baseBounds.center.z);
            baseBounds=pottery.bounds;
            var combined=NorthWorshipBounds(item);
            if(Mathf.Abs(baseBounds.size.y-.272f)>.005f || Mathf.Abs(combined.size.y-.539f)>.007f ||
                baseBounds.min.z<tableBounds.min.z+.025f || baseBounds.max.z>tableBounds.max.z-.025f ||
                fixedObjects.Any(other=>combined.Intersects(other)))
                throw new InvalidOperationException($"Offering too close to an existing object or table edge: {combined}.");
            Debug.Log($"D2 FLOWER ON TABLE x={x:F2}, y={support:F3}, full height {combined.size.y:F3}; checked nearby objects.");
        }
        PlaceWorshipLight(altar.transform,fillName,new Vector3(54.64f,3.00f,-23.85f),
            new Vector3(55,1.89f,-22.60f),2.55f,64,3.2f);
        WriteWorshipCredit("Assets/StreamingAssets/ThirdPartyNotices.txt","Chrysanthemum — Korea Heritage Service [KHS]",
            "https://sketchfab.com/3d-models/chrysanthemum-dbd44831caae4625834665c86e63af25",
            "Converted to FBX and URP, original UV, masked artwork displayed with its original alpha, uniformly scaled and combined with a Mia vase as separate meshes.");
        SaveWorshipDetail(detail);
        Review("d2-flower-offering");
    }

    static void VerifyOfferingMesh(MeshFilter filter,int triangles,Material material)
    {
        var mesh=filter.sharedMesh;
        if(mesh.triangles.Length!=triangles*3||mesh.uv.Length!=mesh.vertexCount)
            throw new InvalidOperationException("The imported offering does not match its release: "+filter.name);
        filter.GetComponent<MeshRenderer>().sharedMaterial=material;
    }

    static Material OfferingSurface(bool plant)
    {
        string path=EastWorshipFolder+(plant?"OfferingFlower":"OfferingVase")+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material) return material;
        Texture2D Load(string file,bool srgb,bool alpha,bool normal=false)
        {
            string image=EastWorshipFolder+file;
            var importer=(TextureImporter)AssetImporter.GetAtPath(image);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=srgb;
            importer.alphaSource=alpha?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
            importer.alphaIsTransparency=plant&&file=="OfferingFlower_baseColor.png";
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(image);
        }
        material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap",Load(plant?"OfferingFlower_baseColor.png":"OfferingVaseBase.jpg",true,plant));
        material.SetTexture("_BumpMap",Load(plant?"OfferingFlower_normal.png":"OfferingVaseNormal.png",false,false,true));
        var packed=Load(plant?"OfferingFlowerPacked.png":"OfferingVasePacked.png",false,true);
        material.SetTexture("_MetallicGlossMap",packed);
        material.SetFloat("_Cull",0);
        material.SetFloat("_Smoothness",1);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_NORMALMAP");
        if(plant)
        {
            material.SetFloat("_Surface",1);
            material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite",0);
            material.SetOverrideTag("RenderType","Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue=(int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster",false);
        }
        else
        {
            material.SetTexture("_OcclusionMap",packed);
            material.EnableKeyword("_OCCLUSIONMAP");
        }
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static IEnumerator CompareD2FlowerOffering(UXApp app)
    {
        var east=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();
        Place(app,new Vector3(55,.956f,-24.46f));
        float deadline=Time.realtimeSinceStartup+24;
        while(!east.Bound&&Time.realtimeSinceStartup<deadline)yield return null;
        var arrangement=GameObject.Find(D2OfferingName);
        if(!east.Bound||!arrangement||arrangement.scene.path!=EastWorshipScene||
            arrangement.GetComponentsInChildren<MeshRenderer>().Length!=4||
            arrangement.GetComponentsInChildren<Collider>().Length!=0)
            throw new InvalidOperationException("Unexpected arrangement after loading the saved D2 scene in Play Mode.");
        var camera=app.view;
        var clearance=camera.GetComponent<SiteCameraClearance>();
        var d2Proxy=clearance.obstacles.Where(obstacle=>obstacle.name.StartsWith("D2 |"))
            .Select(obstacle=>obstacle.GetComponent<Renderer>().bounds).ToArray();
        app.Follow.Pinch(810,810);
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        var settle=TurnWorshipCamera(app,clearance,d2Proxy,0,8);
        while(settle.MoveNext())yield return null;
        arrangement.SetActive(false);
        Picture(camera,"d2-flower-offering-before",1440,810);
        arrangement.SetActive(true);
        Picture(camera,"d2-flower-offering-after",1440,810);
        Place(app,new Vector3(55.28f,.941f,-23.73f));
        app.OverrideViewport(900,1100,new Rect(0,0,900,1100));
        settle=TurnWorshipCamera(app,clearance,d2Proxy,6,29);
        while(settle.MoveNext())yield return null;
        Picture(camera,"d2-flower-offering-close",900,1100);
        Debug.Log("D2 FLOWER OFFERING COMPLETE: stage loaded, four renderers, no new colliders.");
    }
}
