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
    const string NT1TableOfferingRoot = "NT1 | mâm quả và chén sứ";

    public static void ReviewSavedNT1TableOfferings() => Review("nt1-table-offerings");

    public static void InstallAndReviewNT1TableOfferings()
    {
        EditorSceneManager.OpenScene(Scene);
        var detail=EditorSceneManager.OpenScene(NorthDetail,OpenSceneMode.Additive);
        var altar=detail.GetRootGameObjects().Single(root=>root.name==NorthWorshipRoot);
        if(!altar.transform.Find("NT1 | visitor boundary")||!altar.transform.Find(ApprovedTablet))
            throw new InvalidOperationException("The public boundary and the collective long vị must be present.");
        var table=altar.transform.Find("ConsoleTable").gameObject;
        var tableBounds=NorthWorshipBounds(table);
        var fixedObjects=altar.transform.Cast<Transform>()
            .Where(child=>child.name==NorthWorshipCenser||child.name==ApprovedTablet||
                child.name.StartsWith(NorthWorshipLamp,StringComparison.Ordinal))
            .Select(child=>NorthWorshipBounds(child.gameObject)).ToList();
        if(fixedObjects.Count!=4) throw new InvalidOperationException("Missing existing NT1 censer, tablet or lamps.");
        var previous=altar.transform.Find(NT1TableOfferingRoot);
        if(previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var root=new GameObject(NT1TableOfferingRoot);
        root.transform.SetParent(altar.transform,false);

        var plate=NT1OfferingModel(root.transform,"NT1OfferingFruitPlate");
        plate.transform.rotation=Quaternion.Euler(0,159,0);
        var surfaces=plate.GetComponentsInChildren<MeshFilter>();
        if(surfaces.Length!=2) throw new InvalidOperationException("Expected the original plate and bunch.");
        var dish=surfaces.Single(filter=>filter.name.StartsWith("OriginalPlate",StringComparison.Ordinal));
        var bananas=surfaces.Single(filter=>filter.name.StartsWith("OriginalBananas",StringComparison.Ordinal));
        VerifyOfferingMesh(dish,2112,NT1OfferingMaterial("NT1OfferingPlate","jpg"));
        VerifyOfferingMesh(bananas,25876,NT1OfferingMaterial("NT1OfferingBananas","jpg"));
        PlaceNT1OfferingItem(plate,dish,table,tableBounds,fixedObjects,-.445f,82.622f);

        var cupMaterial=NT1OfferingMaterial("NT1OfferingCup","png");
        foreach(float x in new[]{.287f,.398f,.509f})
        {
            var cup=NT1OfferingModel(root.transform,"NT1OfferingPorcelainCup");
            var cupMesh=cup.GetComponentsInChildren<MeshFilter>().Single();
            VerifyOfferingMesh(cupMesh,4734,cupMaterial);
            PlaceNT1OfferingItem(cup,cupMesh,table,tableBounds,fixedObjects,x,82.614f);
        }
        const string notices="Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string credit="Carved Wooden Plate — Jan Martens / Poly Haven";
        if(!File.ReadAllText(notices).Contains(credit))
            File.AppendAllText(notices,$"\n{credit}\nhttps://polyhaven.com/a/carved_wooden_plate\n"+
                "\nBananas — Alexander Shulha / Poly Haven\nhttps://polyhaven.com/a/bananas\n"+
                "CC0 1.0: https://polyhaven.com/license\nOriginal meshes (plate and bunch); FBX and URP channel mapping, uniform scale and placement.\n");
        WriteWorshipCredit(notices,"Unhyun_ White Porcelain Cup — National Heritage Administration (Korea Heritage Service)",
            "https://sketchfab.com/3d-models/unhyun--white-porcelain-cup-9aba1631cbcb493ea2c0f810deaeca9d",
            "Original cup mesh, converted to FBX and URP and placed at uniform scale.");
        SaveWorshipDetail(detail);
        Review("nt1-table-offerings");
    }

    static Material NT1OfferingMaterial(string tag,string extension)
    {
        var material=NorthWorshipMaterial(tag,$"{tag}Base.{extension}",$"{tag}Normal.{extension}",tag+"Packed.png");
        material.SetTexture("_OcclusionMap",material.GetTexture("_MetallicGlossMap"));
        material.EnableKeyword("_OCCLUSIONMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject NT1OfferingModel(Transform parent,string asset)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(NorthWorshipFolder+asset+".fbx");
        if(!prefab) throw new InvalidOperationException("Missing verified model "+asset);
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
    }

    static void PlaceNT1OfferingItem(GameObject item,MeshFilter foot,GameObject table,Bounds tableBounds,
        System.Collections.Generic.List<Bounds> neighbors,float x,float z)
    {
        var baseRenderer=foot.GetComponent<MeshRenderer>();
        var baseBounds=baseRenderer.bounds;
        float support=NorthWorshipTop(table,z,x);
        if(support<1.26f||support>1.32f) throw new InvalidOperationException("Missing tabletop contact.");
        item.transform.position+=new Vector3(x,support,z)-new Vector3(baseBounds.center.x,baseBounds.min.y,baseBounds.center.z);
        var result=NorthWorshipBounds(item);
        if(result.min.z<tableBounds.min.z+.028f||result.max.z>tableBounds.max.z-.028f||
            result.min.x<tableBounds.min.x+.025f||result.max.x>tableBounds.max.x-.025f||
            neighbors.Any(other=>result.Intersects(other)))
            throw new InvalidOperationException($"Offering overlaps an existing object at x {x:F3}: {result}.");
        neighbors.Add(result);
        Debug.Log($"NT1 TABLE OFFERING {foot.name} center ({x:F3},{support:F3},{z:F3}); size {result.size:F3}.");
    }

    static IEnumerator CompareNT1TableOfferings(UXApp app)
    {
        var north=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();
        Place(app,new Vector3(0,.506f,80.78f));
        float deadline=Time.realtimeSinceStartup+23;
        while(!north.Bound&&Time.realtimeSinceStartup<deadline)yield return null;
        var offerings=GameObject.Find(NT1TableOfferingRoot);
        if(!north.Bound||!offerings||offerings.scene.path!=NorthDetail||
            offerings.GetComponentsInChildren<MeshRenderer>().Length!=5||
            offerings.GetComponentsInChildren<Collider>().Length!=0)
            throw new InvalidOperationException("The saved NT1 offerings did not load as expected.");
        var clearance=app.view.GetComponent<SiteCameraClearance>();
        var bounds=clearance.obstacles.Where(o=>o.name.StartsWith("NT1 |"))
            .Select(o=>o.GetComponent<Renderer>().bounds).ToArray();
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        app.Follow.Pinch(810,810);
        var settle=TurnWorshipCamera(app,clearance,bounds,0,10);
        while(settle.MoveNext())yield return null;
        offerings.SetActive(false);
        Picture(app.view,"nt1-table-offerings-before",1440,810);
        offerings.SetActive(true);
        Picture(app.view,"nt1-table-offerings-after",1440,810);
        Place(app,new Vector3(0,.507f,81.50f));
        settle=TurnWorshipCamera(app,clearance,bounds,0,25);
        while(settle.MoveNext())yield return null;
        Picture(app.view,"nt1-table-offerings-close",1440,810);
        Debug.Log("NT1 TABLE OFFERINGS COMPLETE: selected source meshes loaded before the rail, no new colliders.");
    }
}
