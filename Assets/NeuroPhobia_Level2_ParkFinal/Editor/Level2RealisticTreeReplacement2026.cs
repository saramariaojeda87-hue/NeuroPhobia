#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class Level2RealisticTreeReplacement2026
{
    private const string ScenePath = "Assets/Scenes/Nivel2.unity";
    private const string EnvironmentName = "NP_ENV_NIVEL2_PARQUE_GRANDE_FINAL";
    private const string OldTreesName = "02_ARBOLES";
    private const string NewTreesName = "09_ARBOLES_REALISTAS";

    private static readonly string[] PrefabPaths =
    {
        "Assets/Realistic Tree/Prefabs/URP/Birch/Birch 2.prefab",
        "Assets/Realistic Tree/Prefabs/URP/Birch/Birch 7.prefab",
        "Assets/Realistic Tree/Prefabs/URP/Ash/Ash 3.prefab",
        "Assets/Realistic Tree/Prefabs/URP/Ash/Ash 6.prefab",
        "Assets/Realistic Tree/Prefabs/URP/Spruce/Spruce 4.prefab",
        "Assets/Realistic Tree/Prefabs/URP/Spruce/Spruce 8.prefab",
        "Assets/Realistic Tree/Prefabs/URP/Chestnut/Chestnut 2.prefab",
        "Assets/Realistic Tree/Prefabs/URP/Chestnut/Chestnut 5.prefab"
    };

    // Posiciones locales irregulares en el perimetro. El corredor central x=[-7,7]
    // entre el spawn y la roca/arana queda libre.
    private static readonly Vector3[] LocalPositions =
    {
        new Vector3(-23.8f, 0f, -18.1f), new Vector3(-20.9f, 0f, -12.7f),
        new Vector3(-24.7f, 0f, -6.5f),  new Vector3(-21.6f, 0f, -0.8f),
        new Vector3(-24.2f, 0f, 5.1f),   new Vector3(-20.5f, 0f, 10.6f),
        new Vector3(-23.4f, 0f, 16.4f),  new Vector3(-18.4f, 0f, 20.2f),
        new Vector3(23.1f, 0f, -17.4f),  new Vector3(20.2f, 0f, -11.6f),
        new Vector3(24.6f, 0f, -5.2f),   new Vector3(21.4f, 0f, 0.7f),
        new Vector3(23.7f, 0f, 6.2f),    new Vector3(20.7f, 0f, 12.1f),
        new Vector3(24.1f, 0f, 17.8f),   new Vector3(18.7f, 0f, 20.7f),
        new Vector3(-13.9f, 0f, 21.7f),  new Vector3(-8.8f, 0f, 20.6f),
        new Vector3(8.5f, 0f, 21.4f),    new Vector3(13.7f, 0f, 22.0f),
        new Vector3(-17.6f, 0f, -20.4f), new Vector3(-10.4f, 0f, -21.5f),
        new Vector3(10.8f, 0f, -20.8f),  new Vector3(17.1f, 0f, -19.7f),
        new Vector3(-16.4f, 0f, 5.8f),   new Vector3(16.8f, 0f, 8.4f)
    };

    [MenuItem("Tools/NeuroPhobia/Nivel 2/Reemplazar arboles por Realistic Tree", priority = 195)]
    public static void Apply()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject environment = Find(scene, EnvironmentName);
        GameObject spider = Find(scene, "NP_WolfSpider_Nivel2_Static");
        GameObject rock = Find(scene, "Roca_Realista");
        GameObject player = Find(scene, "NP_DesktopPlayer_Normalizado");
        GameObject oldTrees = FindChild(environment, OldTreesName);

        Require(environment != null && environment.activeInHierarchy, "Falta el entorno activo de Nivel 2.");
        Require(spider != null && spider.activeInHierarchy, "Falta la arana principal activa.");
        Require(rock != null && rock.activeInHierarchy, "Falta la roca principal activa.");
        Require(player != null && player.activeInHierarchy, "Falta el spawn/jugador PC activo.");
        Require(oldTrees != null, "No se encontro el grupo de arboles anterior 02_ARBOLES.");

        var protectedTransforms = CaptureProtected(scene);
        ValidateGameplay(scene, spider);

        var prefabs = PrefabPaths.Select(LoadPrefab).ToArray();
        int packageLodCount = prefabs.Count(p => p.GetComponentInChildren<LODGroup>(true) != null);
        if (packageLodCount != 0)
            Debug.Log("[Nivel2Trees] Prefabs seleccionados con LODGroup: " + packageLodCount);
        else
            Debug.LogWarning("[Nivel2Trees] El paquete importado no incluye LODGroup en los prefabs URP seleccionados.");

        Transform previous = environment.transform.Find(NewTreesName);
        if (previous != null)
            UnityEngine.Object.DestroyImmediate(previous.gameObject);

        GameObject groupObject = new GameObject(NewTreesName);
        groupObject.transform.SetParent(environment.transform, false);
        oldTrees.SetActive(false);

        for (int i = 0; i < LocalPositions.Length; i++)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i % prefabs.Length], scene);
            Require(instance != null, "No se pudo instanciar " + PrefabPaths[i % prefabs.Length]);
            instance.name = string.Format("ARBOL_REALISTA_{0:00}_{1}", i + 1, prefabs[i % prefabs.Length].name);
            instance.transform.SetParent(groupObject.transform, false);
            instance.transform.localPosition = LocalPositions[i];
            instance.transform.localRotation = Quaternion.Euler(0f, (i * 137.5f + (i % 4) * 17f) % 360f, 0f);
            float scale = 0.76f + (i % 7) * 0.055f;
            instance.transform.localScale = Vector3.one * scale;

            foreach (ParticleSystem particle in instance.GetComponentsInChildren<ParticleSystem>(true))
                particle.gameObject.SetActive(false);
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            bool allowShadow = i % 4 == 0 && LocalPositions[i].z < 18f;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer) continue;
                renderer.shadowCastingMode = allowShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            Require(DistanceToSightLine(instance.transform.localPosition) >= 7.5f,
                "Un arbol invadio el corredor visual central: " + instance.name);
        }

        Require(groupObject.transform.childCount == LocalPositions.Length, "Cantidad inesperada de arboles nuevos.");
        Require(!oldTrees.activeSelf && groupObject.activeSelf, "Estado incorrecto de los grupos de arboles.");
        AssertProtectedUnchanged(protectedTransforms);
        ValidateGameplay(scene, spider);

        EditorUtility.SetDirty(environment);
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene), "No se pudo guardar Nivel2.unity.");
        Debug.Log("[Nivel2Trees] APPLY_OK count=" + LocalPositions.Length +
                  " oldGroup=" + OldTreesName + " disabled=true newGroup=" + NewTreesName +
                  " package=Assets/Realistic Tree/Prefabs/URP lodInSelectedPrefabs=" + packageLodCount);
        foreach (string path in PrefabPaths) Debug.Log("[Nivel2Trees] PREFAB=" + path);
    }

    public static void Audit()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject environment = Find(scene, EnvironmentName);
        GameObject oldTrees = FindChild(environment, OldTreesName);
        GameObject newTrees = FindChild(environment, NewTreesName);
        GameObject spider = Find(scene, "NP_WolfSpider_Nivel2_Static");
        GameObject rock = Find(scene, "Roca_Realista");

        Require(environment != null && environment.activeInHierarchy, "Entorno activo ausente.");
        Require(oldTrees != null && !oldTrees.activeSelf, "02_ARBOLES debe quedar desactivado.");
        Require(newTrees != null && newTrees.activeInHierarchy, "09_ARBOLES_REALISTAS debe quedar activo.");
        Require(newTrees.transform.childCount == LocalPositions.Length, "La cantidad de arboles no coincide.");
        Require(spider != null && rock != null && spider.activeInHierarchy && rock.activeInHierarchy,
            "Roca o arana no estan visibles.");

        int particlesActive = newTrees.GetComponentsInChildren<ParticleSystem>(false).Length;
        int collidersEnabled = newTrees.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
        int treesWithLod = newTrees.transform.Cast<Transform>()
            .Count(t => t.GetComponentInChildren<LODGroup>(true) != null);
        int linkedPrefabInstances = newTrees.transform.Cast<Transform>()
            .Count(t => PrefabUtility.GetPrefabInstanceStatus(t.gameObject) == PrefabInstanceStatus.Connected);
        int missingScripts = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        ValidateGameplay(scene, spider);

        Require(particlesActive == 0, "Hay particulas activas en los arboles.");
        Require(collidersEnabled == 0, "Hay colliders activos en los arboles nuevos.");
        Require(treesWithLod == LocalPositions.Length, "No todos los arboles conservaron su LODGroup.");
        Require(linkedPrefabInstances == LocalPositions.Length, "No todos los arboles conservaron su vinculo de prefab.");
        Require(missingScripts == 0, "Nivel 2 contiene Missing Scripts: " + missingScripts);
        Debug.Log("[Nivel2Trees] AUDIT_OK count=" + newTrees.transform.childCount +
                  " oldDisabled=" + !oldTrees.activeSelf + " particlesActive=" + particlesActive +
                  " collidersEnabled=" + collidersEnabled + " treesWithLOD=" + treesWithLod +
                  " linkedPrefabs=" + linkedPrefabInstances + " missingScripts=" + missingScripts +
                  " spider=" + spider.transform.position.ToString("F4") +
                  " rock=" + rock.transform.position.ToString("F4"));
        Debug.Log("[Nivel2Trees] ACTIVE_ROOT_CHILDREN=" + string.Join(",",
            environment.transform.Cast<Transform>().Select(t => t.name + "=" + t.gameObject.activeSelf)));
    }

    private static Dictionary<string, TransformState> CaptureProtected(Scene scene)
    {
        string[] names =
        {
            "NP_WolfSpider_Nivel2_Static", "Roca_Realista", "NP_DesktopPlayer_Normalizado",
            "NP_Nivel2_Limite_DistanciaSegura", "NP_Nivel2_MiradaEstable", "NP_Seleccion_Modo_Control",
            "CanvasHUD_Nivel2", "NP_UI_NIVEL2_FIJA"
        };
        return names.Select(name => Find(scene, name)).Where(go => go != null)
            .ToDictionary(go => go.name, go => new TransformState(go));
    }

    private static void AssertProtectedUnchanged(Dictionary<string, TransformState> states)
    {
        foreach (KeyValuePair<string, TransformState> pair in states)
            Require(pair.Value.Matches(), "Se altero el objeto protegido: " + pair.Key);
    }

    private static void ValidateGameplay(Scene scene, GameObject spider)
    {
        NeuroPhobiaLevel2SafeDistance safe = UnityEngine.Object
            .FindObjectsByType<NeuroPhobiaLevel2SafeDistance>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault();
        NeuroPhobiaLevel2StableGaze gaze = UnityEngine.Object
            .FindObjectsByType<NeuroPhobiaLevel2StableGaze>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault();
        NeuroPhobiaControlModeSelector selector = UnityEngine.Object
            .FindObjectsByType<NeuroPhobiaControlModeSelector>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault();
        Require(safe != null && Mathf.Approximately(safe.minimumDistance, 8f) && safe.spiderTarget == spider.transform,
            "La distancia segura o su target cambiaron.");
        Require(gaze != null && Mathf.Approximately(gaze.requiredSeconds, 30f) && gaze.spiderRenderer != null,
            "El temporizador de 30 s o la referencia visual cambiaron.");
        Require(selector != null && selector.desktopPlayer != null && selector.xrOrigin != null && selector.desktopCamera != null,
            "El selector PC/RV perdio referencias.");
        Require(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == "Assets/Scenes/Nivel3.unity"),
            "Nivel3 no esta habilitado para la transicion.");
    }

    private static GameObject LoadPrefab(string path)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Require(prefab != null, "No se encontro el prefab: " + path);
        return prefab;
    }

    private static float DistanceToSightLine(Vector3 point)
    {
        Vector2 a = new Vector2(-0.35f, -1.81f); // spawn mundial (0,0,0) en local del entorno
        Vector2 b = new Vector2(-0.08f, 8.14f);  // arana mundial (~0.27, 9.96)
        Vector2 p = new Vector2(point.x, point.z);
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    private static GameObject Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child.gameObject;
        return null;
    }

    private static GameObject FindChild(GameObject parent, string name)
    {
        if (parent == null) return null;
        Transform child = parent.transform.Find(name);
        return child != null ? child.gameObject : null;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class TransformState
    {
        private readonly GameObject target;
        private readonly Transform parent;
        private readonly Vector3 position;
        private readonly Quaternion rotation;
        private readonly Vector3 scale;
        private readonly bool activeSelf;

        public TransformState(GameObject gameObject)
        {
            target = gameObject;
            parent = gameObject.transform.parent;
            position = gameObject.transform.position;
            rotation = gameObject.transform.rotation;
            scale = gameObject.transform.localScale;
            activeSelf = gameObject.activeSelf;
        }

        public bool Matches()
        {
            return target != null && target.transform.parent == parent && target.transform.position == position &&
                   target.transform.rotation == rotation && target.transform.localScale == scale &&
                   target.activeSelf == activeSelf;
        }
    }
}
#endif
