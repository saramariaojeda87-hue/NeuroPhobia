using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
public static class FinalReviewPolish
{
    static T[] All<T>() where T:Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    static GameObject Named(string name)=>All<Transform>().FirstOrDefault(t=>t.name==name && t.gameObject.activeInHierarchy)?.gameObject;
    static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 size,Material mat)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false);
        go.transform.localPosition=pos; go.transform.localScale=size; go.GetComponent<Renderer>().sharedMaterial=mat; return go;
    }
    public static void Apply()
    {
        var report=new StringBuilder();
        foreach(string name in new[]{"MainMenu","Nivel1","Nivel2","Nivel3","Nivel4","Nivel5"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Single);
            if(name=="Nivel4" || name=="Nivel5")
            {
                // Los componentes movibles no pueden formar parte de static batching.
                foreach(var t in All<Transform>().Where(t=>t.gameObject.activeInHierarchy &&
                    (t.name=="Tapa terrario" || t.name=="Hoja puerta" || t.name=="Panel nevera")))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
            }
            if(name=="Nivel3")
            {
                var flow=All<FinalBasementCheckpoints>().First();
                var activeMetrics=All<MetricsCollector>().First(m=>m.isActiveAndEnabled);
                flow.metrics=activeMetrics; activeMetrics.level=3; activeMetrics.spider=flow.spider;
                var calm=All<Level3AdaptiveCalmV2>().First(); calm.metricsCollector=activeMetrics;
                if(calm.breathingOverlay)
                {
                    var canvas=calm.breathingOverlay.GetComponent<Canvas>();
                    if(canvas && !canvas.GetComponent<FinalReviewCanvas>()) canvas.gameObject.AddComponent<FinalReviewCanvas>();
                    var rt=calm.breathingOverlay.transform as RectTransform; if(rt) rt.localScale=Vector3.one;
                }
            }
            if(name=="Nivel4")
            {
                var root=Named("NP_Laboratorio_Final").transform;
                var glass=AssetDatabase.LoadAssetAtPath<Material>("Assets/RevisionFinalMaterials/Vidrio.mat");
                if(!glass)
                {
                    glass=new Material(Shader.Find("Universal Render Pipeline/Lit")); glass.color=new Color(.7f,.85f,.9f,.15f);
                    glass.SetFloat("_Surface",1); glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                    glass.SetFloat("_ZWrite",0); glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glass.renderQueue=3000;
                    AssetDatabase.CreateAsset(glass,"Assets/RevisionFinalMaterials/Vidrio.mat");
                }
                if(!Named("Cristal posterior"))
                {
                    Box("Cristal posterior",root,new Vector3(0,1.4f,.43f),new Vector3(1.4f,.6f,.015f),glass);
                    Box("Cristal izquierdo",root,new Vector3(-.7f,1.4f,0),new Vector3(.015f,.6f,.86f),glass);
                    Box("Cristal derecho",root,new Vector3(.7f,1.4f,0),new Vector3(.015f,.6f,.86f),glass);
                }
            }
            if(name=="Nivel5")
            {
                var root=Named("NP_Apartamento_Final").transform;
                var south=root.Find("Pared sur");
                if(south && south.gameObject.activeSelf)
                {
                    south.gameObject.SetActive(false);
                    var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/RevisionFinalMaterials/Pared.mat");
                    Box("Sur izquierda ventana",root,new Vector3(-3.5f,1.6f,-6),new Vector3(5,3.2f,.2f),material);
                    Box("Sur derecha ventana",root,new Vector3(3.5f,1.6f,-6),new Vector3(5,3.2f,.2f),material);
                    Box("Antepecho ventana",root,new Vector3(0,.55f,-6),new Vector3(2,1.1f,.2f),material);
                    Box("Dintel ventana",root,new Vector3(0,2.75f,-6),new Vector3(2,.9f,.2f),material);
                    var glass=AssetDatabase.LoadAssetAtPath<Material>("Assets/RevisionFinalMaterials/Vidrio.mat");
                    Named("TASK_WINDOW").GetComponent<Renderer>().sharedMaterial=glass;
                }
            }
            // Añade cajas únicamente a piezas arquitectónicas conocidas sin collider.
            foreach(var filter in All<MeshFilter>().Where(m=>m.gameObject.activeInHierarchy && m.sharedMesh &&
                (m.name.StartsWith("Pared") || m.name.StartsWith("Columna") || m.name.StartsWith("Pilar"))))
            {
                if(filter.GetComponent<Collider>()) continue;
                var box=filter.gameObject.AddComponent<BoxCollider>(); box.center=filter.sharedMesh.bounds.center; box.size=filter.sharedMesh.bounds.size;
                report.AppendLine(name+": BoxCollider añadido a "+filter.name);
            }
            var active=All<Renderer>().Where(r=>r.gameObject.activeInHierarchy).ToArray();
            report.AppendLine(name+": renderers="+active.Length+"; lights="+All<Light>().Count(l=>l.isActiveAndEnabled)+"; shadow lights="+All<Light>().Count(l=>l.isActiveAndEnabled && l.shadows!=LightShadows.None));
            foreach(var filter in All<MeshFilter>().Where(m=>m.gameObject.activeInHierarchy && m.sharedMesh && m.sharedMesh.vertexCount>50000))
                report.AppendLine("MESH_REVISAR "+name+"/"+filter.name+" vertices="+filter.sharedMesh.vertexCount);
            foreach(var renderer in active.Where(r=>r.sharedMaterials.Any(m=>m==null)))
                report.AppendLine("MATERIAL_AUSENTE "+name+"/"+renderer.name);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture && (texture.width>2048 || texture.height>2048)) report.AppendLine("TEXTURA_REVISAR "+path+" "+texture.width+"x"+texture.height);
        }
        File.WriteAllText("RevisionEvidence/performance-audit.txt",report.ToString());
        AssetDatabase.SaveAssets();
    }
}

