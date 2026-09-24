using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level12Review
{
    static readonly string[] SceneNames={"Nivel1","Nivel2"};
    static T[] All<T>() where T:Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    static GameObject Find(string name)=>All<Transform>().FirstOrDefault(t=>t.name==name)?.gameObject;
    public static void Audit()
    {
        var output=new StringBuilder();
        foreach(var name in SceneNames)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Single);
            output.AppendLine("SCENE "+name);
            var cameras=All<Camera>();
            output.AppendLine("CAMERAS "+string.Join(" | ",cameras.Select(c=>c.name+" active="+c.isActiveAndEnabled+" pos="+c.transform.position)));
            output.AppendLine("LISTENERS "+string.Join(" | ",All<AudioListener>().Select(a=>a.name+" active="+a.isActiveAndEnabled)));
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if(root.name.Contains("Water",StringComparison.OrdinalIgnoreCase) || root.name.Contains("Agua",StringComparison.OrdinalIgnoreCase) || root.name.Contains("Ocean",StringComparison.OrdinalIgnoreCase) || root.name.Contains("Mar",StringComparison.OrdinalIgnoreCase))
                    output.AppendLine("WATER_CANDIDATE "+root.name+" active="+root.activeInHierarchy);
            }
            if(name=="Nivel1")
            {
                foreach(var n in new[]{"NP_Cierre_Consultorio","NP_ENV_NIVEL1_CONSULTORIO","Consultorio_Moderno","NP_DesktopPlayer_Normalizado"})
                {
                    var go=Find(n); if(!go){output.AppendLine("MISSING_OBJECT "+n);continue;}
                    var rends=go.GetComponentsInChildren<Renderer>(true);
                    if(rends.Length>0){var b=rends[0].bounds; foreach(var r in rends) b.Encapsulate(r.bounds); output.AppendLine("BOUNDS "+n+" "+b+" colliders="+go.GetComponentsInChildren<Collider>(true).Length);}
                }
                var shell=Find("NP_Cierre_Consultorio");
                if(shell) output.AppendLine("SHELL_CHILDREN "+shell.transform.childCount+" "+string.Join(",",shell.GetComponentsInChildren<Transform>(true).Select(t=>t.name)));
            }
            if(name=="Nivel2")
            {
                var spider=Find("NP_WolfSpider_Nivel2_Static"); var zone=Find("NP_Nivel2_Limite_DistanciaSegura");
                output.AppendLine("SPIDER "+(spider?spider.transform.position.ToString():"MISSING")+" active="+(spider&&spider.activeInHierarchy)+" renderers="+(spider?spider.GetComponentsInChildren<Renderer>(true).Length:0)+" animators="+(spider?spider.GetComponentsInChildren<Animator>(true).Length:0));
                if(zone) { var safe=zone.GetComponent<NeuroPhobiaLevel2SafeDistance>(); output.AppendLine("SAFE min="+safe.minimumDistance+" target="+(safe.spiderTarget?safe.spiderTarget.name:"NULL")); }
                var gaze=All<NeuroPhobiaLevel2StableGaze>().FirstOrDefault(); if(gaze) output.AppendLine("GAZE seconds="+gaze.requiredSeconds+" renderer="+(gaze.spiderRenderer?gaze.spiderRenderer.name:"NULL"));
                output.AppendLine("ROCKS "+string.Join(" | ",All<Transform>().Where(t=>t.name.IndexOf("Roca",StringComparison.OrdinalIgnoreCase)>=0).Select(t=>t.name+" active="+t.gameObject.activeInHierarchy+" pos="+t.position+" collider="+(t.GetComponentInChildren<Collider>(true)!=null))));
            }
        }
        File.WriteAllText("RevisionEvidence/level12-audit.txt",output.ToString());
        Debug.Log(output.ToString());
    }
}
