using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class Level12Details
{
 public static void Audit(){
  var sb=new StringBuilder();
  foreach(var name in new[]{"Nivel1","Nivel2"}){
   EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Single); sb.AppendLine("SCENE "+name);
   foreach(var root in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.parent==null)){
    if(name=="Nivel1" && (root.name.Contains("ENV")||root.name.Contains("Consultorio")||root.name.Contains("Cierre")))
      sb.AppendLine("ROOT "+root.name+" children="+string.Join(",",root.Cast<Transform>().Select(x=>x.name)));
    if(name=="Nivel2" && (root.name.Contains("ENV")||root.name.Contains("PARQUE")||root.name.Contains("JARDIN")))
      sb.AppendLine("ROOT "+root.name+" children="+string.Join(",",root.Cast<Transform>().Select(x=>x.name)));
   }
   if(name=="Nivel2"){
    var spider=GameObject.Find("NP_WolfSpider_Nivel2_Static"); var rock=GameObject.Find("Roca_Realista");
    foreach(var go in new[]{spider,rock}){var rs=go?go.GetComponentsInChildren<Renderer>(true):Array.Empty<Renderer>(); if(rs.Length>0){var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);sb.AppendLine("BOUNDS "+go.name+" "+b+" scale="+go.transform.lossyScale);}}
    foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>Vector3.Distance(new Vector3(t.position.x,0,t.position.z),new Vector3(0,0,10))<5 && t.name!=spider.name))
      sb.AppendLine("NEAR_SPIDER "+t.name+" pos="+t.position+" active="+t.gameObject.activeInHierarchy);
   }
  }
  File.WriteAllText("RevisionEvidence/level12-details.txt",sb.ToString());
 }
}
