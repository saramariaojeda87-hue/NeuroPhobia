using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static class Level12Apply
{
    static T[] All<T>() where T:Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    static GameObject Find(string name)=>All<Transform>().FirstOrDefault(t=>t.name==name)?.gameObject;
    static Material WallMaterial()
    {
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/RevisionFinalMaterials/Pared.mat");
        if(mat) return mat;
        return AssetDatabase.LoadAssetAtPath<Material>("Assets/RevisionFinalMaterials/Piso.mat");
    }
    static GameObject Cube(string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name; go.transform.SetParent(parent,false); go.transform.localPosition=localPosition; go.transform.localScale=localScale;
        if(material) go.GetComponent<Renderer>().sharedMaterial=material;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic);
        return go;
    }
    static Bounds BoundsOf(GameObject go)
    {
        var rs=go.GetComponentsInChildren<Renderer>(true);
        var b=rs[0].bounds; foreach(var r in rs.Skip(1)) b.Encapsulate(r.bounds); return b;
    }
    static void EnsureBoundsCollider(GameObject go)
    {
        if(go.GetComponentsInChildren<Collider>(true).Length>0) return;
        var rs=go.GetComponentsInChildren<Renderer>(true); if(rs.Length==0) return;
        var b=BoundsOf(go); var c=go.AddComponent<BoxCollider>();
        c.center=go.transform.InverseTransformPoint(b.center);
        c.size=new Vector3(b.size.x/Mathf.Max(go.transform.lossyScale.x,.0001f),b.size.y/Mathf.Max(go.transform.lossyScale.y,.0001f),b.size.z/Mathf.Max(go.transform.lossyScale.z,.0001f));
    }
    public static void Apply()
    {
        ApplyLevel1();
        ApplyLevel2();
        AssetDatabase.SaveAssets();
        Debug.Log("Level12Apply: escenas Nivel1 y Nivel2 guardadas.");
    }
    static void ApplyLevel1()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Nivel1.unity",OpenSceneMode.Single);
        var shell=Find("NP_Cierre_Consultorio");
        if(shell)
        {
            var mat=WallMaterial();
            var corners=new[]{new Vector3(-6.0f,.0f,-12.0f),new Vector3(6.0f,0,-12.0f),new Vector3(-6.0f,0,12.0f),new Vector3(6.0f,0,12.0f)};
            for(int i=0;i<corners.Length;i++)
                if(!shell.transform.Cast<Transform>().Any(t=>t.name=="Esquina_Cierre_"+i))
                    Cube("Esquina_Cierre_"+i,shell.transform,corners[i]+Vector3.up*3f,new Vector3(.28f,6.0f,.28f),mat);
            var environment=Find("NP_ENV_NIVEL1_CONSULTORIO");
            if(environment)
            {
                foreach(var child in environment.transform.Cast<Transform>().ToArray())
                {
                    if(!child.gameObject.activeInHierarchy) continue;
                    string n=child.name.ToLowerInvariant();
                    if(n.Contains("piso")||n.Contains("pared")||n.Contains("techo")||n.Contains("luz")||n.Contains("canvas")||n.Contains("card")||n.Contains("spider")) continue;
                    if(n.Contains("mesa")||n.Contains("silla")||n.Contains("camilla")||n.Contains("mueble")||n.Contains("gabinete")||n.Contains("armario")||n.Contains("escritorio")||n.Contains("sofa"))
                        EnsureBoundsCollider(child.gameObject);
                }
            }
        }
        var player=Find("NP_DesktopPlayer_Normalizado"); var cc=player?player.GetComponent<CharacterController>():null;
        if(cc){cc.height=1.8f;cc.radius=.25f;cc.center=new Vector3(0,.9f,0);cc.stepOffset=.25f;}
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    static void ApplyLevel2()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Nivel2.unity",OpenSceneMode.Single);
        var spider=Find("NP_WolfSpider_Nivel2_Static"); var rock=Find("Roca_Realista");
        if(spider && rock)
        {
            var rb=BoundsOf(rock);
            var p=spider.transform.position;
            p.x=rb.center.x; p.z=rb.center.z; p.y=rb.max.y+.02f; spider.transform.position=p;
            var collider=rock.GetComponent<Collider>();
            if(!collider)
            {
                var bc=rock.AddComponent<BoxCollider>(); bc.center=rock.transform.InverseTransformPoint(rb.center);
                bc.size=new Vector3(rb.size.x/Mathf.Max(rock.transform.lossyScale.x,.0001f),rb.size.y/Mathf.Max(rock.transform.lossyScale.y,.0001f),rb.size.z/Mathf.Max(rock.transform.lossyScale.z,.0001f));
            }
            var animator=spider.GetComponentInChildren<Animator>(true); if(animator) animator.enabled=false;
            var idle=spider.GetComponent<Level2SpiderIdleLife>();
            if(idle)
            {
                var so=new SerializedObject(idle);
                so.FindProperty("useAnimator").boolValue=false;
                so.FindProperty("verticalAmplitude").floatValue=0f;
                so.FindProperty("rotationAmplitude").floatValue=0f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var gaze=All<NeuroPhobiaLevel2StableGaze>().FirstOrDefault();
            if(gaze){gaze.requiredSeconds=30f;gaze.spiderRenderer=spider.GetComponentsInChildren<Renderer>(true).OrderByDescending(r=>r.bounds.size.sqrMagnitude).FirstOrDefault();}
            var safe=All<NeuroPhobiaLevel2SafeDistance>().FirstOrDefault();
            if(safe){safe.minimumDistance=8f;safe.spiderTarget=spider.transform;}
        }
        foreach(var t in All<Transform>())
        {
            string n=t.name.ToLowerInvariant();
            if((n.Contains("agua")||n.Contains("water")||n.Contains("ocean")||n.Contains("mar")) && t.gameObject.activeSelf)
                t.gameObject.SetActive(false);
            if(Vector3.Distance(new Vector3(t.position.x,0,t.position.z),new Vector3(rock.transform.position.x,0,rock.transform.position.z))<2.5f &&
               (n.Contains("tree")||n.Contains("arbol")||n.Contains("arbusto")||n.Contains("bush")||n.Contains("shrub")))
                t.gameObject.SetActive(false);
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
}
