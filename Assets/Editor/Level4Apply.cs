using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level4Apply {
 static T[] All<T>() where T:Component=>UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None);
 static GameObject Find(string n)=>All<Transform>().FirstOrDefault(t=>t.name==n)?.gameObject;
 static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)return new Bounds(go.transform.position,Vector3.one);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
 static void Box(GameObject go){if(go.GetComponentsInChildren<Collider>(true).Length>0)return;var rs=go.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)return;var b=BoundsOf(go);var c=go.AddComponent<BoxCollider>();c.center=go.transform.InverseTransformPoint(b.center);c.size=new Vector3(b.size.x/Mathf.Max(go.transform.lossyScale.x,.0001f),b.size.y/Mathf.Max(go.transform.lossyScale.y,.0001f),b.size.z/Mathf.Max(go.transform.lossyScale.z,.0001f));}
 public static void Apply(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Nivel4.unity",OpenSceneMode.Single);
  var house=Find("Old House scene"); if(house) house.SetActive(true);
  foreach(var t in All<Transform>()){if(t.name.StartsWith("bathroomFloor",StringComparison.OrdinalIgnoreCase))t.gameObject.SetActive(true);}
  // Mantener la casa y ocultar únicamente la carcasa de laboratorio superpuesta.
  var lab=Find("NP_Laboratorio_Final"); if(lab){foreach(var child in lab.transform.Cast<Transform>()){string n=child.name.ToLowerInvariant();if(n=="piso"||n=="techo"||n.StartsWith("pared ")||n.StartsWith("luz techo"))child.gameObject.SetActive(false);if(n=="mesa de laboratorio")child.name="Mesa_Exposicion_Terrario";}}
  var light0=Find("Luz techo 0"); var light1=Find("Luz techo 1"); if(light0)light0.SetActive(true); if(light1)light1.SetActive(true);
  // El sistema antiguo de puntos/orbes queda desactivado solo en Nivel4.
  foreach(var rootName in new[]{"NP_LEVEL4_FINAL","Nivel4_AutoSetup","CaveSpider_Nivel4_Terrario","NP_Level4_Controller","NP_Level4_HUD","CanvasHUD_Nivel4"}){var go=Find(rootName);if(go)go.SetActive(false);}
  foreach(var t in All<Transform>()){string n=t.name.ToLowerInvariant();if(n.Contains("orb")||n.Contains("orbe")||n.Contains("circle")||n.Contains("circulo"))t.gameObject.SetActive(false);}
  // Una sola araña visual dentro del terrario: conserva la variante con material principal.
  var spider=Find("Araña"); if(spider){foreach(var t in spider.transform.Cast<Transform>().Where(t=>t.name=="Visual_WolfSpider (1)"||t.name=="Visual_WolfSpider (2)"||t.name=="Visual_WolfSpider (3)"))t.gameObject.SetActive(false);Box(spider);foreach(var a in spider.GetComponentsInChildren<Animator>(true)){a.enabled=true;a.speed=0f;}}
  // Base, vidrio, tapa y botón/manija siempre tienen colisión.
  foreach(var t in All<Transform>()){string n=t.name.ToLowerInvariant();if(n.Contains("terrario")||n.Contains("base terrario")||n.Contains("marco terrario")||n.Contains("cristal")||n.Contains("tapa terrario")||n.Contains("bisagra tapa")||n.Contains("botón apertura"))Box(t.gameObject);}
  // Casa: colliders ligeros para arquitectura y muebles grandes activos.
  foreach(var t in All<Transform>()){if(!t.gameObject.activeInHierarchy)continue;string n=t.name.ToLowerInvariant();if(n.Contains("wall")||n.Contains("pared")||n.Contains("door")||n.Contains("doorway")||n.Contains("window")||n.Contains("table")||n.Contains("mesa")||n.Contains("sofa")||n.Contains("couch")||n.Contains("chair")||n.Contains("shelf")||n.Contains("bookcase")||n.Contains("fireplace")||n.Contains("stairs")||n.Contains("bed")||n.Contains("cabinet"))Box(t.gameObject);}
  var session=All<FinalTerrariumSession>().FirstOrDefault();if(session&&spider){session.spider=spider.transform;session.requiredSeconds=10f;}
  var selector=Find("NP_Seleccion_Modo_Control"); if(selector)selector.SetActive(true);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("Level4Apply: casa conservada, terrario activo y sistema observacion-apertura-contacto configurado.");
 }
}
