using System.IO;
using System.Linq;
using UnityEditor;
public static partial class SLEditor {
 public static void Deps(){
  var files=new[]{Main,TimberEditor.East,TimberEditor.Pond,"Assets/StoneCourt/Resources/StoneCourtDetail.asset"}.SelectMany(s=>AssetDatabase.GetDependencies(s,true)).Distinct().OrderBy(v=>v);
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),files);
 }
}