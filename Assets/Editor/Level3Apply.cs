using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level3Apply {
 static T[] All<T>() where T:Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
 static GameObject Find(string n)=>All<Transform>().FirstOrDefault(t=>t.name==n)?.gameObject;
 static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>(true); if(rs.Length==0)return new Bounds(go.transform.position,Vector3.one); var b=rs[0].bounds; foreach(var r in rs.Skip(1)) b.Encapsulate(r.bounds); return b;}
 static void EnsureBox(GameObject go){if(go.GetComponentsInChildren<Collider>(true).Length>0)return; var rs=go.GetComponentsInChildren<Renderer>(true); if(rs.Length==0)return; var b=BoundsOf(go); var c=go.AddComponent<BoxCollider>(); c.center=go.transform.InverseTransformPoint(b.center); c.size=new Vector3(b.size.x/Mathf.Max(go.transform.lossyScale.x,.0001f),b.size.y/Mathf.Max(go.transform.lossyScale.y,.0001f),b.size.z/Mathf.Max(go.transform.lossyScale.z,.0001f));}
 static bool Inside(Vector3 p)=>p.x>=-6.0f&&p.x<=6.0f&&p.z>=-2.0f&&p.z<=12.0f;
 public static void Apply(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Nivel3.unity",OpenSceneMode.Single);
  var roots=scene.GetRootGameObjects(); var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
  // Retire residuos industriales colocados fuera del cuarto jugable; se conservan como assets.
  foreach(var t in all){string n=t.name; bool old=n.IndexOf("Mega",StringComparison.OrdinalIgnoreCase)>=0||n.StartsWith("TuberiaTecho",StringComparison.OrdinalIgnoreCase)||n.StartsWith("MarcaPiso",StringComparison.OrdinalIgnoreCase)||n.StartsWith("AdvertenciaMega",StringComparison.OrdinalIgnoreCase); if(old && t.parent!=null && !Inside(t.position)) t.gameObject.SetActive(false);}
  // Arquitectura y obstáculos grandes: colliders de caja ligeros.
  foreach(var t in all){if(!t.gameObject.activeInHierarchy)continue; string n=t.name.ToLowerInvariant(); if(n.Contains("pared")||n.Contains("columna")||n.Contains("pilar")||n.Contains("estanteria_metalica")||n.Contains("maquina")||n.Contains("barril")||n.Contains("caja_")) EnsureBox(t.gameObject);}
  foreach(var t in all){ if(t.name=="Tuberia_Izquierda"||t.name=="Tuberia_Derecha"){var b=BoundsOf(t.gameObject); if(b.min.y<0f) t.position += Vector3.up * (-b.min.y);}}
  var player=Find("NP_DesktopPlayer_Normalizado"); var cc=player?player.GetComponent<CharacterController>():null; if(cc){cc.height=1.8f;cc.radius=.25f;cc.center=new Vector3(0,.9f,0);cc.stepOffset=.25f;}
  var spider=Find("NP_WolfSpider_Nivel3_Patrol"); var patrol=spider?spider.GetComponent<Level3SpiderPatrolV2>():null;
  if(spider&&patrol){patrol.moveSpeed=.13f; patrol.patrolHalfDistance=1.8f; patrol.maxRouteDistanceFromSpawn=4f; patrol.maxVerticalDeviation=.8f; if(patrol.pointA)patrol.pointA.position=new Vector3(-2.2f,.18f,5f); if(patrol.pointB)patrol.pointB.position=new Vector3(-.8f,.18f,5f);
    var vr=patrol.visualRoot?patrol.visualRoot:spider.transform.Find("Visual_WolfSpider"); if(vr){var b=BoundsOf(vr.gameObject); vr.position += new Vector3(spider.transform.position.x-b.center.x, spider.transform.position.y-b.min.y, spider.transform.position.z-b.center.z); patrol.visualRoot=vr;}
  }
  // Estimulos visuales estaticos, sin lógica ni generación en runtime.
  var existing=all.Where(t=>t.name.StartsWith("Arana_Estimulo_",StringComparison.Ordinal)).Select(t=>t.gameObject).ToArray(); foreach(var e in existing) UnityEngine.Object.DestroyImmediate(e);
  if(spider&&patrol&&patrol.visualRoot){var positions=new[]{new Vector3(-3.5f,.18f,8.4f),new Vector3(3.4f,.18f,8.4f)}; for(int i=0;i<positions.Length;i++){var copy=UnityEngine.Object.Instantiate(spider, spider.transform.parent); copy.name="Arana_Estimulo_"+(i+1); copy.transform.position=positions[i]; foreach(var m in copy.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(m); foreach(var c in copy.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c); foreach(var a in copy.GetComponentsInChildren<Animator>(true)) a.enabled=false;}}
  var cp=All<FinalBasementCheckpoints>().FirstOrDefault(); if(cp&&spider)cp.spider=spider.transform;
  var calm=All<Level3AdaptiveCalmV2>().FirstOrDefault(); if(calm&&spider){calm.spiderTarget=spider.transform;calm.spiderPatrol=patrol;}
  // Luces decorativas fuera de la sala no participan en runtime; se eliminan sombras de apoyo no esenciales.
  foreach(var l in All<Light>()){if(l.type!=LightType.Directional&&!Inside(l.transform.position)) l.enabled=false; if(l.type!=LightType.Directional&&l.name.IndexOf("Mega",StringComparison.OrdinalIgnoreCase)>=0) l.shadows=LightShadows.None;}
  EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("Level3Apply: Nivel3 guardado; limpieza, ruta, arañas estáticas y colliders aplicados.");
 }
}
