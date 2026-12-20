using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.MP1;
using VanTu.UX00R02B;

public static class MP1JourneyProduction {
 public const string Main="Assets/GableApproach/MP1Visit.unity",Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/";
 public static void Attach(){
  var scene=EditorSceneManager.OpenScene(Main);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||app.GetComponent<MP1Journey>())throw new Exception("Unexpected journey integration state");
  AudioClip Clip(string name){string path="Assets/GableApproach/Exploration/Audio/"+name+".wav";var importer=(AudioImporter)AssetImporter.GetAtPath(path);if(!importer)throw new Exception(path);var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.65f;importer.defaultSampleSettings=settings;importer.forceToMono=true;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<AudioClip>(path);}
  var journey=app.gameObject.AddComponent<MP1Journey>();journey.app=app;journey.wind=Clip("GardenWind");journey.water=Clip("PondWater");journey.bird=Clip("GardenBird");journey.step=Clip("StoneStep");journey.discovery=Clip("DiscoveryWood");journey.bellSound=Clip("BellResponse");
  if(!UnityEngine.Object.FindAnyObjectByType<AudioListener>())app.view.gameObject.AddComponent<AudioListener>();
  EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Root+"journey-integrated.txt","Six discovery points, independent local journal, optional guidance and original ambient audio integrated into current MP1Visit. No architecture, closed door, character profile or LocalMotor edit.\n");
 }
}
