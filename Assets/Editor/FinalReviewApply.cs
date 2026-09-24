using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using Object = UnityEngine.Object;

public static class FinalReviewApply
{
    static readonly string[] Scenes = { "MainMenu", "Nivel1", "Nivel2", "Nivel3", "Nivel4", "Nivel5" };
    static readonly List<string> Changes = new List<string>();
    static Material wall, floor, accent;
    static T[] All<T>() where T:Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    static GameObject Named(string name) => All<Transform>().FirstOrDefault(t=>t.name==name)?.gameObject;
    static T Add<T>(GameObject go) where T:Component => go.GetComponent<T>() ?? go.AddComponent<T>();
    public static void Apply()
    {
        Directory.CreateDirectory("RevisionEvidence");
        // Preserva cada GUID y los archivos .meta de la carpeta anidada.
        if(AssetDatabase.IsValidFolder("Assets/Assets"))
        {
            string error=AssetDatabase.MoveAsset("Assets/Assets","Assets/LegacyOrbTools");
            if(!string.IsNullOrEmpty(error)) throw new Exception(error);
            Changes.Add("Carpeta anidada movida con AssetDatabase.MoveAsset a Assets/LegacyOrbTools; sin eliminación.");
        }
        wall = Material("Pared",new Color(.62f,.68f,.68f));
        floor = Material("Piso",new Color(.24f,.28f,.29f));
        accent = Material("Detalle",new Color(.16f,.35f,.37f));
        ConfigureXR();
        foreach(string name in Scenes)
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Single);
            if(name=="MainMenu") Menu();
            else if(name=="Nivel1") Level1();
            else if(name=="Nivel2") Level2();
            else if(name=="Nivel3") Level3();
            else Rebuild(name=="Nivel4"?4:5);
            Common(name);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new Exception("No se pudo guardar "+name);
            Changes.Add("Escena guardada mediante API: "+scene.path);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllLines("RevisionEvidence/applied-changes.txt",Changes);
        Debug.Log("FinalReviewApply: cambios guardados.");
    }
    static Material Material(string name, Color color)
    {
        const string dir="Assets/RevisionFinalMaterials";
        if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets","RevisionFinalMaterials");
        string path=dir+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat) { mat=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat,path); }
        mat.color=color; mat.enableInstancing=true; return mat;
    }
    static void ConfigureXR()
    {
        foreach(var target in new[]{BuildTargetGroup.Standalone,BuildTargetGroup.Android})
        {
            var general=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(target);
            if(!general || !general.Manager) throw new Exception("Configuración XR ausente: "+target);
            bool auto=target==BuildTargetGroup.Android;
            general.InitManagerOnStart=auto;
            general.Manager.automaticLoading=auto;
            general.Manager.automaticRunning=auto;
            EditorUtility.SetDirty(general); EditorUtility.SetDirty(general.Manager);
            Changes.Add("XR "+target+": inicio automático="+auto+"; loaders="+string.Join(",",general.Manager.activeLoaders.Select(l=>l.name)));
        }
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel32;
        EditorBuildSettings.scenes=Scenes.Select(n=>new EditorBuildSettingsScene("Assets/Scenes/"+n+".unity",true)).ToArray();
    }
    static void Common(string name)
    {
        var services=Named("NP_Revision_Services") ?? new GameObject("NP_Revision_Services");
        Add<FinalReviewSceneServices>(services).level=name=="MainMenu"?0:int.Parse(name.Substring(5));
        var selector=All<NeuroPhobiaControlModeSelector>().FirstOrDefault();
        var xr=All<XROrigin>().FirstOrDefault();
        if(selector && xr)
        {
            selector.xrOrigin=xr.gameObject;
            xr.transform.localScale=Vector3.one;
            if(selector.desktopPlayer)
            {
                xr.transform.position=selector.desktopPlayer.transform.position;
                xr.transform.rotation=selector.desktopPlayer.transform.rotation;
                var cc=selector.desktopPlayer.GetComponent<CharacterController>();
                if(cc) { cc.height=1.8f; cc.radius=.25f; cc.center=new Vector3(0,.9f,0); cc.stepOffset=.25f; }
                var camera=selector.desktopPlayer.GetComponentInChildren<Camera>(true);
                selector.desktopCamera=camera;
                if(camera) { camera.transform.localPosition=new Vector3(0,1.65f,0); camera.nearClipPlane=.05f; }
            }
            var xrcc=xr.GetComponent<CharacterController>();
            if(xrcc) { xrcc.height=1.8f; xrcc.radius=.25f; xrcc.center=new Vector3(0,.9f,0); xrcc.stepOffset=.25f; }
            if(xr.CameraFloorOffsetObject) xr.CameraFloorOffsetObject.transform.localPosition=Vector3.zero;
            if(xr.Camera) { xr.Camera.transform.localPosition=new Vector3(0,1.65f,0); xr.Camera.nearClipPlane=.05f; }
            xr.gameObject.SetActive(false);
        }
        var legacy=Named("DesktopTestRig"); if(legacy) legacy.SetActive(false);
        foreach(var canvas in All<Canvas>())
        {
            if(canvas.renderMode!=RenderMode.WorldSpace) Add<FinalReviewCanvas>(canvas.gameObject);
            var scaler=canvas.GetComponent<CanvasScaler>();
            if(scaler) { scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); }
        }
        // Una luz principal con sombras; las luces de relleno siguen iluminando.
        var shadowLights=All<Light>().Where(l=>l.isActiveAndEnabled && l.shadows!=LightShadows.None).OrderByDescending(l=>l.type==LightType.Directional).ThenByDescending(l=>l.intensity).ToArray();
        for(int i=1;i<shadowLights.Length;i++) { shadowLights[i].shadows=LightShadows.None; Changes.Add(name+": sombras de relleno desactivadas en "+shadowLights[i].name); }
        foreach(var r in All<Renderer>().Where(r=>r.gameObject.activeInHierarchy))
        {
            if(r.bounds.size.magnitude < .3f) r.shadowCastingMode=ShadowCastingMode.Off;
            foreach(var mat in r.sharedMaterials) if(mat && mat.shader==null) Changes.Add("MATERIAL DUDOSO "+name+"/"+r.name);
        }
        // Repara exclusivamente referencias de sprite nulas de UI: Image sin sprite usa un rectángulo válido.
        foreach(var image in All<Image>())
        {
            var so=new SerializedObject(image); var p=so.FindProperty("m_Sprite");
            if(p!=null && p.objectReferenceValue==null && p.objectReferenceInstanceIDValue!=0)
            { p.objectReferenceValue=null; so.ApplyModifiedPropertiesWithoutUndo(); Changes.Add(name+": sprite UI roto limpiado en "+image.name); }
        }
        var mainCamera=selector?selector.desktopCamera:null;
        foreach(var camera in All<Camera>()) if(mainCamera) { camera.enabled=camera==mainCamera; if(camera!=mainCamera && camera.CompareTag("MainCamera")) camera.tag="Untagged"; }
        if(mainCamera) mainCamera.tag="MainCamera";
        foreach(var listener in All<AudioListener>()) listener.enabled=mainCamera && listener.gameObject==mainCamera.gameObject;
        foreach(var mc in All<MetricsCollector>().Where(m=>m.gameObject.activeInHierarchy).Skip(1)) { mc.enabled=false; Changes.Add(name+": recolector redundante desactivado "+mc.name); }
    }
    static void Menu()
    {
        var xr=All<XROrigin>().First();
        var desktop=Named("NP_DesktopPlayer_Normalizado");
        if(!desktop)
        {
            desktop=new GameObject("NP_DesktopPlayer_Normalizado");
            desktop.transform.position=xr.transform.position;
            desktop.AddComponent<CharacterController>();
            var camera=new GameObject("DesktopCamera"); camera.transform.SetParent(desktop.transform,false);
            camera.AddComponent<Camera>(); camera.AddComponent<AudioListener>();
        }
        var selector=Add<NeuroPhobiaControlModeSelector>(Named("NP_Seleccion_Modo_Control")??new GameObject("NP_Seleccion_Modo_Control"));
        selector.desktopPlayer=desktop; selector.xrOrigin=xr.gameObject;
        // Climb no se utiliza; elimina la referencia rota de su lista, sin borrar componentes.
        foreach(var component in All<MonoBehaviour>().Where(c=>c && c.GetType().Name=="ClimbProvider"))
        {
            var so=new SerializedObject(component); var list=so.FindProperty("m_ProvidersToDisable");
            if(list!=null && list.isArray)
                for(int i=list.arraySize-1;i>=0;i--)
                    if(list.GetArrayElementAtIndex(i).objectReferenceValue==null) list.DeleteArrayElementAtIndex(i);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 size, Material mat)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
        go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=mat;
        GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.OccluderStatic);
        return go;
    }
    static void Shell(Transform root,float width,float depth,float height)
    {
        Cube("Piso",root,new Vector3(0,-.1f,0),new Vector3(width,.2f,depth),floor);
        Cube("Techo",root,new Vector3(0,height+.1f,0),new Vector3(width,.2f,depth),wall);
        Cube("Pared norte",root,new Vector3(0,height/2,depth/2),new Vector3(width,height,.2f),wall);
        Cube("Pared sur",root,new Vector3(0,height/2,-depth/2),new Vector3(width,height,.2f),wall);
        Cube("Pared oeste",root,new Vector3(-width/2,height/2,0),new Vector3(.2f,height,depth),wall);
        Cube("Pared este",root,new Vector3(width/2,height/2,0),new Vector3(.2f,height,depth),wall);
    }
    static void Level1()
    {
        // Cerramiento exterior al consultorio existente, sin añadir estímulos 3D.
        if(!Named("NP_Cierre_Consultorio"))
        {
            var root=new GameObject("NP_Cierre_Consultorio"); root.transform.position=new Vector3(-.85f,0,-41.6f);
            Shell(root.transform,12,24,6);
        }
        var junk=Named("cubitosuwu"); if(junk) { junk.SetActive(false); Changes.Add("Nivel1: grupo cubitosuwu desactivado, conservado."); }
    }
    static void Level2()
    {
        var spider=Named("NP_WolfSpider_Nivel2_Static");
        if(!spider) throw new Exception("Araña Nivel2 ausente");
        foreach(var b in spider.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled=false;
        foreach(var a in spider.GetComponentsInChildren<Animator>(true)) a.enabled=false;
        var gaze=All<NeuroPhobiaLevel2StableGaze>().First();
        gaze.requiredSeconds=30; gaze.gazeGraceSeconds=0;
        gaze.spiderRenderer=spider.GetComponentsInChildren<Renderer>().OrderByDescending(r=>r.bounds.size.sqrMagnitude).First();
        var zone=All<NeuroPhobiaLevel2SafeDistance>().First(); zone.minimumDistance=8; zone.spiderTarget=spider.transform;
        var selector=All<NeuroPhobiaControlModeSelector>().First();
        Vector3 start=spider.transform.position+Vector3.back*10; start.y=0;
        selector.desktopPlayer.transform.position=start;
        selector.desktopPlayer.transform.rotation=Quaternion.identity;
        zone.desktopPlayer=selector.desktopPlayer; zone.xrOrigin=selector.xrOrigin;
        foreach(var old in All<MonoBehaviour>().Where(c=>c is Level2SafeDistanceController || c is Level2GazeTimer || c is Level2ScreenGazeFlow)) old.enabled=false;
        var junk=Named("cubitosuwu"); if(junk) junk.SetActive(false);
        Changes.Add("Nivel2: bosque conservado; araña inmóvil; inicio a 10m; exclusión 8m; mirada continua 30s.");
    }
    static TMP_Text HUD(string title)
    {
        var go=new GameObject("HUD_Principal_Revision",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(FinalReviewCanvas));
        go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var panel=new GameObject("Panel",typeof(RectTransform),typeof(Image)); panel.transform.SetParent(go.transform,false);
        var pr=(RectTransform)panel.transform; pr.anchorMin=new Vector2(.025f,.62f); pr.anchorMax=new Vector2(.45f,.97f); pr.offsetMin=pr.offsetMax=Vector2.zero;
        panel.GetComponent<Image>().color=new Color(.025f,.045f,.065f,.9f);
        var text=new GameObject("Objetivo",typeof(RectTransform),typeof(TextMeshProUGUI)); text.transform.SetParent(panel.transform,false);
        var rect=(RectTransform)text.transform; rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=new Vector2(24,20); rect.offsetMax=new Vector2(-24,-20);
        var tmp=text.GetComponent<TextMeshProUGUI>(); tmp.text=title; tmp.fontSize=30; tmp.color=Color.white; tmp.textWrappingMode=TextWrappingModes.Normal; tmp.raycastTarget=false;
        // Retorno explícito disponible tanto por ratón como mirar+gatillo.
        var back=new GameObject("Volver al menú",typeof(RectTransform),typeof(Image),typeof(Button),typeof(SceneButtonLoader));
        back.transform.SetParent(go.transform,false);
        var br=(RectTransform)back.transform; br.anchorMin=new Vector2(.025f,.04f); br.anchorMax=new Vector2(.20f,.105f); br.offsetMin=br.offsetMax=Vector2.zero;
        back.GetComponent<Image>().color=new Color(.12f,.3f,.34f);
        var label=new GameObject("Texto",typeof(RectTransform),typeof(TextMeshProUGUI)); label.transform.SetParent(back.transform,false);
        var lr=(RectTransform)label.transform; lr.anchorMin=Vector2.zero; lr.anchorMax=Vector2.one; lr.offsetMin=lr.offsetMax=Vector2.zero;
        var lt=label.GetComponent<TextMeshProUGUI>(); lt.text="Volver al menú"; lt.fontSize=26; lt.alignment=TextAlignmentOptions.Center; lt.raycastTarget=false;
        var loader=back.GetComponent<SceneButtonLoader>();
        var so=new SerializedObject(loader);
        var property=so.FindProperty("sceneName"); if(property!=null) { property.stringValue="MainMenu"; so.ApplyModifiedPropertiesWithoutUndo(); }
        UnityEditor.Events.UnityEventTools.AddPersistentListener(back.GetComponent<Button>().onClick, loader.LoadMainMenu);
        return tmp;
    }
    public static void LoadSceneFromButton(string scene) { Time.timeScale=1; SceneManager.LoadScene(scene); }
    static void Level3()
    {
        foreach(var old in All<MonoBehaviour>().Where(c=>c is NPLevel3RealOrbs || c is Level3OrbSequenceFlow || c is Level3ProgressControllerV2 || c is Level3SpiderVisibilityGuard)) old.enabled=false;
        foreach(var name in new[]{"NP_NIVEL3_ORBES_REALES","NP_ORBES_NIVEL3","cubitosuwu"}) { var go=Named(name); if(go) go.SetActive(false); }
        var spider=Named("NP_WolfSpider_Nivel3_Patrol"); var patrol=spider.GetComponent<Level3SpiderPatrolV2>();
        spider.transform.position=new Vector3(-1.5f,.18f,5);
        if(patrol.pointA) patrol.pointA.position=new Vector3(-2.2f,.18f,5);
        if(patrol.pointB) patrol.pointB.position=new Vector3(-.8f,.18f,5);
        patrol.moveSpeed=.13f;
        var oldMover=spider.GetComponent<AranaController>(); if(oldMover) oldMover.enabled=false;
        Add<FinalSpiderObstacleGuard>(spider).radius=.18f;
        var flow=Add<FinalBasementCheckpoints>(new GameObject("NP_Checkpoints_Final"));
        flow.spider=spider.transform; flow.status=HUD("SÓTANO"); flow.metrics=All<MetricsCollector>().First(m=>m.gameObject.activeInHierarchy);
        var calm=All<Level3AdaptiveCalmV2>().First(); calm.spiderTarget=spider.transform; calm.spiderPatrol=patrol; calm.metricsCollector=flow.metrics;
        foreach(var light in All<Light>().Where(l=>l.name.StartsWith("LuzIndustrialExtra_"))) light.enabled=false;
        Changes.Add("Nivel3: CP1 3m / CP2 1m; una sola patrulla; luces industriales redundantes desactivadas.");
    }
    static GameObject Prop(string exact,Transform parent,Vector3 position,float maxSize,bool collision=true)
    {
        string path=AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p)==exact);
        if(path==null) { Changes.Add("PROP AUSENTE "+exact); return null; }
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        go.transform.SetParent(parent,false); go.transform.localPosition=position;
        var renderers=go.GetComponentsInChildren<Renderer>();
        if(renderers.Length>0)
        {
            var bounds=renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            float max=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            if(max>0) go.transform.localScale*=maxSize/max;
            bounds=renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            go.transform.position+=new Vector3(position.x+parent.position.x-bounds.center.x,position.y+parent.position.y-bounds.min.y,position.z+parent.position.z-bounds.center.z);
            if(collision && go.GetComponentsInChildren<Collider>().Length==0)
            {
                bounds=renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                var col=go.AddComponent<BoxCollider>(); col.center=go.transform.InverseTransformPoint(bounds.center);
                col.size=new Vector3(bounds.size.x/go.transform.lossyScale.x,bounds.size.y/go.transform.lossyScale.y,bounds.size.z/go.transform.lossyScale.z);
            }
        }
        return go;
    }
    static GameObject SpiderCopy(GameObject template,Transform root,Vector3 pos,float size)
    {
        var go=Object.Instantiate(template,root); go.name="Araña"; go.transform.position=pos; go.SetActive(true);
        foreach(var b in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
        foreach(var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach(var a in go.GetComponentsInChildren<Animator>(true)) a.enabled=false;
        var renderers=go.GetComponentsInChildren<Renderer>(true); var bounds=renderers[0].bounds;
        foreach(var r in renderers) bounds.Encapsulate(r.bounds);
        go.transform.localScale*=size/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
        bounds=renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
        go.transform.position+=new Vector3(pos.x-bounds.center.x,pos.y-bounds.min.y,pos.z-bounds.center.z);
        return go;
    }
    static void Rebuild(int level)
    {
        var selector=All<NeuroPhobiaControlModeSelector>().First();
        var template=Named(level==4?"NP_Spider_Level4":"NP_Spider_Level5_Central");
        if(!template) throw new Exception("Modelo existente de araña ausente");
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if(root==selector.gameObject || root==selector.desktopPlayer || root==selector.xrOrigin || root.GetComponent<UnityEngine.EventSystems.EventSystem>()) continue;
            root.SetActive(false);
        }
        var environment=new GameObject(level==4?"NP_Laboratorio_Final":"NP_Apartamento_Final");
        Shell(environment.transform,12,12,3.2f);
        RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=new Color(.45f,.47f,.49f);
        for(int i=0;i<4;i++)
        {
            var light=new GameObject("Luz techo "+i).AddComponent<Light>(); light.transform.SetParent(environment.transform);
            light.transform.position=new Vector3(i%2==0?-3:3,2.8f,i<2?-3:3); light.type=LightType.Point; light.range=9; light.intensity=1.8f; light.shadows=LightShadows.None;
        }
        selector.desktopPlayer.transform.position=new Vector3(0,0,-3.7f);
        selector.desktopPlayer.transform.rotation=Quaternion.identity;
        var metrics=environment.AddComponent<MetricsCollector>(); metrics.level=level;
        var hud=HUD(level==4?"LABORATORIO · TERRARIO":"APARTAMENTO");
        if(level==4)
        {
            Cube("Mesa de laboratorio",environment.transform,new Vector3(0,.5f,0),new Vector3(2.4f,1,1.3f),accent);
            Cube("Base terrario",environment.transform,new Vector3(0,1.05f,0),new Vector3(1.4f,.1f,.85f),floor);
            // Marcos finos permiten ver la araña sin materiales transparentes costosos.
            foreach(float x in new[]{-.7f,.7f}) foreach(float z in new[]{-.42f,.42f})
                Cube("Marco terrario",environment.transform,new Vector3(x,1.4f,z),new Vector3(.035f,.6f,.035f),accent);
            var lidPivot=new GameObject("Bisagra tapa"); lidPivot.transform.SetParent(environment.transform); lidPivot.transform.position=new Vector3(0,1.72f,.43f);
            Cube("Tapa terrario",lidPivot.transform,new Vector3(0,0,-.43f),new Vector3(1.45f,.045f,.9f),accent);
            var button=Cube("Botón apertura",environment.transform,new Vector3(.92f,1.12f,-.48f),new Vector3(.22f,.12f,.22f),accent);
            var spider=SpiderCopy(template,environment.transform,new Vector3(0,1.11f,0),.48f);
            var flow=environment.AddComponent<FinalTerrariumSession>(); flow.spider=spider.transform; flow.lid=lidPivot.transform; flow.handle=button.GetComponent<Collider>(); flow.status=hud; flow.metrics=metrics;
            Prop("ShelvesTallA",environment.transform,new Vector3(-4,0,3.5f),2.3f);
            Prop("TableRectangleMedium",environment.transform,new Vector3(3.5f,0,3.5f),2.2f);
            Prop("Mug",environment.transform,new Vector3(3.5f,.8f,3.5f),.15f,false);
            Changes.Add("Nivel4: casa/escalera/orbes desactivados; laboratorio con mesa, terrario y contacto PC/RV.");
        }
        else
        {
            // Dormitorio y baño al norte; sala y cocina al sur, conectados mediante vanos de 1.4m.
            Cube("Tabique habitaciones",environment.transform,new Vector3(0,1.6f,3),new Vector3(.18f,3.2f,6),wall);
            foreach(float x in new[]{-5f,-1f,1f,5f})
                Cube("Frente habitación",environment.transform,new Vector3(x,1.6f,0),new Vector3(2,3.2f,.18f),wall);
            foreach(float x in new[]{-3f,3f})
                Cube("Dintel",environment.transform,new Vector3(x,2.85f,0),new Vector3(2,.7f,.18f),wall);
            Prop("SofaDouble",environment.transform,new Vector3(-4.5f,0,-3.8f),2.3f);
            Prop("TableRectangleShort",environment.transform,new Vector3(-3,0,-3.8f),1.3f);
            Prop("BedDouble",environment.transform,new Vector3(-3,0,3.5f),2.5f);
            Prop("(Prb)Toilet",environment.transform,new Vector3(4.5f,0,4.5f),.85f);
            Prop("(Prb)KitchenSink",environment.transform,new Vector3(4.7f,0,-3),1.3f);
            Prop("(Prb)Stove",environment.transform,new Vector3(4.7f,0,-4.5f),1.1f);
            var fridge=Prop("(Prb)Fridge",environment.transform,new Vector3(4.8f,0,-1.3f),1.8f);
            Prop("LampTall",environment.transform,new Vector3(-5,0,-1.6f),1.7f);
            var taskManager=environment.AddComponent<TaskManager>(); taskManager.metricsCollector=metrics;
            var lamp=new GameObject("Lámpara con interruptor").AddComponent<Light>(); lamp.transform.SetParent(environment.transform); lamp.transform.position=new Vector3(-5,1.7f,-1.6f); lamp.range=4; lamp.intensity=1.2f; lamp.enabled=false;
            var lampTarget=Cube("TASK_LAMP",environment.transform,new Vector3(-5.8f,1.2f,-1.6f),new Vector3(.12f,.25f,.2f),accent).AddComponent<FinalDomesticTask>(); lampTarget.taskId="TASK_LAMP"; lampTarget.lamp=lamp;
            var hinge=new GameObject("TASK_DOOR"); hinge.transform.SetParent(environment.transform); hinge.transform.position=new Vector3(-4,0,0);
            Cube("Hoja puerta",hinge.transform,new Vector3(.85f,1.05f,0),new Vector3(1.7f,2.1f,.09f),accent);
            var door=hinge.AddComponent<FinalDomesticTask>(); door.taskId="TASK_DOOR"; door.movablePart=hinge.transform;
            var fridgeTask=fridge.AddComponent<FinalDomesticTask>(); fridgeTask.taskId="TASK_FRIDGE";
            var fridgeHinge=new GameObject("Puerta nevera"); fridgeHinge.transform.SetParent(fridge.transform,true); fridgeHinge.transform.position=new Vector3(4.35f,.1f,-1.85f);
            Cube("Panel nevera",fridgeHinge.transform,new Vector3(.4f,.75f,0),new Vector3(.8f,1.5f,.04f),wall); fridgeTask.movablePart=fridgeHinge.transform;
            var window=Cube("TASK_WINDOW",environment.transform,new Vector3(0,1.7f,-5.86f),new Vector3(2,1.2f,.04f),Material("Ventana",new Color(.45f,.73f,.86f))).AddComponent<FinalDomesticTask>(); window.taskId="TASK_WINDOW";
            var flow=environment.AddComponent<FinalDomesticSession>(); flow.tasks=taskManager; flow.targets=new[]{lampTarget,door,fridgeTask,window}; flow.status=hud;
            var spawn=environment.AddComponent<SpawnManager>(); spawn.spiders=new GameObject[5];
            var positions=new[]{new Vector3(-5.1f,.02f,-4.8f),new Vector3(5.25f,.02f,3),new Vector3(3.5f,.02f,-4.8f),new Vector3(-4.8f,.02f,4.5f),new Vector3(1.5f,.02f,4.8f)};
            for(int i=0;i<5;i++)
            {
                var spider=SpiderCopy(template,environment.transform,positions[i],.14f);
                var roam=spider.AddComponent<Level5SpiderRoam>(); roam.roamRadius=.45f; roam.moveSpeed=.08f;
                var guard=spider.AddComponent<FinalSpiderObstacleGuard>(); guard.radius=.06f; guard.probeHeight=.09f;
                spawn.spiders[i]=spider;
            }
            Changes.Add("Nivel5: fábrica/orbes desactivados; apartamento con sala, cocina, cuarto y baño; cuatro tareas; 1–5 arañas.");
        }
    }
    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64,"Builds/Windows/NeuroPhobia.exe");
    public static void BuildAndroid() => Build(BuildTarget.Android,"Builds/Android/NeuroPhobia.apk");
    static void Build(BuildTarget target,string output)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes.Select(n=>"Assets/Scenes/"+n+".unity").ToArray(),locationPathName=output,target=target,options=BuildOptions.None});
        File.WriteAllText("RevisionEvidence/build-"+target+".txt",report.summary.result+"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings+"\nBytes: "+report.summary.totalSize);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Build falló: "+target);
    }
}

