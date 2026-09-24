using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class Level3Audit {
 static T[] All<T>() where T:Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
 static string F(float v)=>v.ToString("F2");
 public static void Run(){
  var sb=new StringBuilder(); var sc=EditorSceneManager.OpenScene("Assets/Scenes/Nivel3.unity",OpenSceneMode.Single); sb.AppendLine("SCENE Nivel3");
  var roots=sc.GetRootGameObjects(); sb.AppendLine("ROOTS "+string.Join(" | ",roots.Select(r=>r.name+" active="+r.activeInHierarchy)));
  foreach(var root in roots){ if(root.name.Contains("NIVEL3")||root.name.Contains("DECORACION")){ sb.AppendLine("CHILDREN "+root.name+" => "+string.Join(" | ",root.transform.Cast<Transform>().Select(c=>c.name+"@"+c.position))); }}
  var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
  sb.AppendLine("OBJECT_COUNT "+all.Length+" COLLIDERS "+All<Collider>().Count(c=>c.enabled)+" LIGHTS "+All<Light>().Count(l=>l.enabled)+" CAMERAS "+All<Camera>().Count(c=>c.isActiveAndEnabled)+" LISTENERS "+All<AudioListener>().Count(a=>a.isActiveAndEnabled));
  foreach(var t in all.Where(t=>t.name.IndexOf("spider",StringComparison.OrdinalIgnoreCase)>=0||t.name.StartsWith("Arana_Estimulo_",StringComparison.OrdinalIgnoreCase)||t.GetComponent<Level3SpiderPatrolV2>()!=null||t.GetComponent<FinalBasementCheckpoints>()!=null||t.GetComponent<Level3AdaptiveCalmV2>()!=null||t.GetComponent<Level3HUD>()!=null||t.name.IndexOf("checkpoint",StringComparison.OrdinalIgnoreCase)>=0||t.name.StartsWith("CP",StringComparison.OrdinalIgnoreCase))) sb.AppendLine("KEY "+t.name+" active="+t.gameObject.activeInHierarchy+" pos="+t.position+" comps="+string.Join(",",t.GetComponents<Component>().Where(c=>c!=null).Select(c=>c.GetType().Name)));
  var spiders=all.Select(t=>t.GetComponent<Level3SpiderPatrolV2>()).Where(x=>x!=null).ToArray(); sb.AppendLine("PATROLS "+spiders.Length);
  foreach(var p in spiders) sb.AppendLine("PATROL "+p.name+" A="+(p.pointA?p.pointA.name+"@"+p.pointA.position.ToString():"NULL")+" B="+(p.pointB?p.pointB.name+"@"+p.pointB.position.ToString():"NULL")+" speed="+p.moveSpeed+" anim="+(p.animator?p.animator.name:"NULL"));
  var h=All<Level3HUD>().FirstOrDefault(); if(h) sb.AppendLine("HUD instruction="+(h.instructionText?h.instructionText.name:"NULL")+" checkpoint="+(h.checkpointText?h.checkpointText.name:"NULL")+" warning="+(h.warningText?h.warningText.name:"NULL")+" completion="+(h.completionText?h.completionText.name:"NULL"));
  var cp=All<FinalBasementCheckpoints>().FirstOrDefault(); if(cp) sb.AppendLine("FINAL_CP spider="+(cp.spider?cp.spider.name:"NULL")+" status="+(cp.status?cp.status.name:"NULL"));
  var calm=All<Level3AdaptiveCalmV2>().FirstOrDefault(); if(calm) sb.AppendLine("CALM spider="+(calm.spiderTarget?calm.spiderTarget.name:"NULL")+" patrol="+(calm.spiderPatrol?calm.spiderPatrol.name:"NULL")+" overlay="+(calm.breathingOverlay?calm.breathingOverlay.name:"NULL"));
  foreach(var t in all.Where(t=>t.GetComponent<Renderer>()!=null).OrderBy(t=>t.position.y).Take(150)){var r=t.GetComponent<Renderer>(); if(r.enabled) sb.AppendLine("RENDER "+t.name+" pos="+t.position+" boundsMin="+r.bounds.min+" max="+r.bounds.max);}
  int missing=0; foreach(var t in all){int m=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject); if(m>0){missing+=m;sb.AppendLine("MISSING "+t.name+" count="+m);}}
  sb.AppendLine("MISSING_TOTAL "+missing);
  Directory.CreateDirectory("RevisionEvidence"); File.WriteAllText("RevisionEvidence/level3-audit-initial.txt",sb.ToString()); Debug.Log(sb.ToString());
 }
}

