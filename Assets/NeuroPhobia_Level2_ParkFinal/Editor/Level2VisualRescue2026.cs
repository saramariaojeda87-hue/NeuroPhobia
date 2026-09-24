#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level2VisualRescue2026
{
    private const string ScenePath = "Assets/Scenes/Nivel2.unity";
    private const string EnvironmentName = "NP_ENV_NIVEL2_PARQUE_GRANDE_FINAL";
    private const string RescueName = "09_RESCATE_VISUAL_REALISTA";
    private const string MaterialFolder = "Assets/NeuroPhobia_Level2_ParkFinal/Generated/Materials";
    private const string ExternalRoot = "Assets/External/VisualRebuild/Nivel2";
    private const string FernPath = ExternalRoot + "/Models/Fern02/fern_02_2k.fbx";

    private const string ForestDiffuse = ExternalRoot + "/Textures/ForestGround01/forrest_ground_01_diff_1k.jpg";
    private const string ForestNormal = ExternalRoot + "/Textures/ForestGround01/forrest_ground_01_nor_gl_1k.exr";
    private const string ForestAo = ExternalRoot + "/Textures/ForestGround01/forrest_ground_01_ao_1k.jpg";
    private const string PathDiffuse = ExternalRoot + "/Textures/GrassPath03/grass_path_3_diff_1k.jpg";
    private const string PathNormal = ExternalRoot + "/Textures/GrassPath03/grass_path_3_nor_gl_1k.exr";
    private const string PathAo = ExternalRoot + "/Textures/GrassPath03/grass_path_3_ao_1k.jpg";
    private const string FernDiffuse = ExternalRoot + "/Models/Fern02/Textures/fern_02_diff_2k.jpg";
    private const string FernNormal = ExternalRoot + "/Models/Fern02/Textures/fern_02_nor_gl_2k.exr";
    private const string FernAlpha = ExternalRoot + "/Models/Fern02/Textures/fern_02_alpha_2k.png";

    private static readonly string[] CriticalObjects =
    {
        EnvironmentName,
        "Roca_Realista",
        "NP_WolfSpider_Nivel2_Static",
        "NP_Nivel2_Limite_DistanciaSegura",
        "NP_Nivel2_MiradaEstable",
        "NP_DesktopPlayer_Normalizado",
        "NP_UI_NIVEL2_FIJA",
        "NP_Seleccion_Modo_Control"
    };

    [MenuItem("Tools/NeuroPhobia/Nivel 2/Aplicar rescate visual controlado 2026", priority = 194)]
    public static void Apply()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureNormalMap(ForestNormal);
        ConfigureNormalMap(PathNormal);
        ConfigureNormalMap(FernNormal);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject environment = Find(scene, EnvironmentName);
        GameObject spider = Find(scene, "NP_WolfSpider_Nivel2_Static");
        GameObject rock = Find(scene, "Roca_Realista");
        GameObject player = Find(scene, "NP_DesktopPlayer_Normalizado");

        if (environment == null || spider == null || rock == null || player == null)
            throw new InvalidOperationException("Nivel2 no contiene el entorno, jugador, roca o araña requeridos.");
        if (!environment.activeSelf || !spider.activeSelf || !rock.activeSelf)
            throw new InvalidOperationException("El entorno, la roca o la araña no están activos; se canceló el rescate.");

        Transform spiderParent = spider.transform.parent;
        Transform rockParent = rock.transform.parent;
        Vector3 spiderPosition = spider.transform.position;
        Quaternion spiderRotation = spider.transform.rotation;
        Vector3 spiderScale = spider.transform.localScale;
        Vector3 rockPosition = rock.transform.position;
        Quaternion rockRotation = rock.transform.rotation;
        Vector3 rockScale = rock.transform.localScale;

        Material ground = ConfigureSurfaceMaterial(
            MaterialFolder + "/M_N2_Cesped.mat", ForestDiffuse, ForestNormal, ForestAo,
            new Color(.82f, .88f, .78f, 1f), new Vector2(12f, 10f), .06f);
        Material path = ConfigureSurfaceMaterial(
            MaterialFolder + "/M_N2_Camino.mat", PathDiffuse, PathNormal, PathAo,
            new Color(.90f, .88f, .82f, 1f), new Vector2(4f, 18f), .08f);
        Material fern = ConfigureFernMaterial();

        ApplyMaterialByName(environment.transform, "Suelo_Parque_60x50", ground);
        ApplyMaterialByName(environment.transform, "Terreno_Cesped", ground);
        foreach (string name in new[] { "Camino", "Sendero", "Plaza_Central" })
            ApplyMaterialByName(environment.transform, name, path);

        Transform oldRescue = environment.transform.Find(RescueName);
        if (oldRescue != null) UnityEngine.Object.DestroyImmediate(oldRescue.gameObject);
        Transform rescue = NewGroup(RescueName, environment.transform);
        Transform rockFerns = NewGroup("01_HELECHOS_ALREDEDOR_ROCA", rescue);
        Transform perimeterFerns = NewGroup("02_HELECHOS_PERIMETRO", rescue);
        Transform backgroundFerns = NewGroup("03_FONDO_VEGETAL", rescue);

        GameObject fernPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FernPath);
        if (fernPrefab == null) throw new InvalidOperationException("No se pudo importar el helecho realista: " + FernPath);

        Vector3 focus = rock.transform.position;
        Vector3[] nearOffsets =
        {
            new Vector3(-3.7f,0,-1.2f), new Vector3(3.8f,0,-1.0f),
            new Vector3(-4.2f,0,1.0f), new Vector3(4.4f,0,1.2f),
            new Vector3(-3.1f,0,2.7f), new Vector3(3.3f,0,2.9f),
            new Vector3(-5.0f,0,3.8f), new Vector3(5.1f,0,4.0f)
        };
        for (int i = 0; i < nearOffsets.Length; i++)
            PlaceFern(fernPrefab, fern, rockFerns, focus + nearOffsets[i], i, .75f, 1.15f);

        for (int i = 0; i < 18; i++)
        {
            float angle = i * Mathf.PI * 2f / 18f;
            float radiusX = 25.5f + (i % 3) * .8f;
            float radiusZ = 20.5f + (i % 2) * 1.1f;
            Vector3 world = environment.transform.position + new Vector3(
                Mathf.Sin(angle) * radiusX, 0f, Mathf.Cos(angle) * radiusZ);
            PlaceFern(fernPrefab, fern, perimeterFerns, world, 30 + i, .9f, 1.45f);
        }

        for (int i = 0; i < 8; i++)
        {
            float x = -20f + i * 5.7f;
            Vector3 world = environment.transform.position + new Vector3(x, 0f, 21.5f + (i % 2) * 1.4f);
            PlaceFern(fernPrefab, fern, backgroundFerns, world, 70 + i, 1.05f, 1.55f);
        }

        DisableObviousCartoonFlowers(environment.transform);
        SetExpectedInactive(environment.transform, "05_BANCAS_Y_MOBILIARIO");
        GameObject oldGarden = Find(scene, "NP_ENV_NIVEL2_JARDIN_REALISTA");
        if (oldGarden != null) oldGarden.SetActive(false);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(.42f, .50f, .43f, 1f);
        RenderSettings.fogStartDistance = 30f;
        RenderSettings.fogEndDistance = 58f;

        AssertUnchanged(spider, spiderParent, spiderPosition, spiderRotation, spiderScale, "araña");
        AssertUnchanged(rock, rockParent, rockPosition, rockRotation, rockScale, "roca");
        ValidateLogic(scene, spider, rock);

        EditorUtility.SetDirty(environment);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("No se pudo guardar Nivel2.unity.");
        AssetDatabase.SaveAssets();
        Debug.Log("[Nivel2VisualRescue2026] Aplicado: materiales realistas, 34 helechos, borde vegetal y niebla suave. Lógica crítica intacta.");
    }

    public static void Audit()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var report = new StringBuilder();
        report.AppendLine("LEVEL2_AUDIT_2026");
        foreach (string name in CriticalObjects)
        {
            GameObject go = Find(scene, name);
            report.AppendLine("OBJECT|" + name + "|exists=" + (go != null) +
                "|activeSelf=" + (go != null && go.activeSelf) +
                "|activeHierarchy=" + (go != null && go.activeInHierarchy) +
                "|position=" + (go != null ? go.transform.position.ToString("F4") : "MISSING"));
        }

        GameObject root = Find(scene, EnvironmentName);
        if (root != null)
        {
            report.AppendLine("ACTIVE_ROOT_CHILDREN|" + string.Join(",",
                root.transform.Cast<Transform>().Select(t => t.name + "=" + t.gameObject.activeSelf)));
        }

        GameObject spider = Find(scene, "NP_WolfSpider_Nivel2_Static");
        GameObject rock = Find(scene, "Roca_Realista");
        ValidateLogic(scene, spider, rock);

        int missing = 0;
        foreach (GameObject rootObject in scene.GetRootGameObjects())
            foreach (Transform transform in rootObject.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
        report.AppendLine("MISSING_SCRIPTS|" + missing);
        report.AppendLine("BUILD_SCENES|" + string.Join(",", EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path)));

        Directory.CreateDirectory("RevisionEvidence");
        File.WriteAllText("RevisionEvidence/level2-visual-rescue-audit.txt", report.ToString());
        Debug.Log(report.ToString());
        if (missing != 0) throw new InvalidOperationException("Nivel2 contiene " + missing + " Missing Scripts.");
    }

    private static void ValidateLogic(Scene scene, GameObject spider, GameObject rock)
    {
        if (spider == null || rock == null || !spider.activeInHierarchy || !rock.activeInHierarchy)
            throw new InvalidOperationException("Roca o araña principal no están visibles/activas.");

        NeuroPhobiaLevel2SafeDistance safe = UnityEngine.Object.FindObjectsByType<NeuroPhobiaLevel2SafeDistance>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        NeuroPhobiaLevel2StableGaze gaze = UnityEngine.Object.FindObjectsByType<NeuroPhobiaLevel2StableGaze>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        NeuroPhobiaControlModeSelector selector = UnityEngine.Object.FindObjectsByType<NeuroPhobiaControlModeSelector>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (safe == null || safe.minimumDistance != 8f || safe.spiderTarget != spider.transform)
            throw new InvalidOperationException("La distancia segura de Nivel2 dejó de ser 8 m o perdió su target.");
        if (gaze == null || gaze.requiredSeconds != 30f || gaze.spiderRenderer == null)
            throw new InvalidOperationException("El temporizador/mirada estable de 30 s perdió configuración.");
        if (selector == null || selector.desktopPlayer == null || selector.xrOrigin == null || selector.desktopCamera == null)
            throw new InvalidOperationException("El selector PC/RV perdió una referencia crítica.");
        if (!EditorBuildSettings.scenes.Any(s => s.enabled && s.path == "Assets/Scenes/Nivel3.unity"))
            throw new InvalidOperationException("Nivel3 no está habilitado para la transición de Nivel2.");
    }

    private static Material ConfigureSurfaceMaterial(string materialPath, string diffusePath, string normalPath,
        string aoPath, Color tint, Vector2 tiling, float smoothness)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null) throw new InvalidOperationException("Falta material exclusivo de Nivel2: " + materialPath);
        Texture2D diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(diffusePath);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
        if (diffuse == null || normal == null || ao == null)
            throw new InvalidOperationException("No se importaron todas las texturas PBR para " + material.name);
        material.SetTexture("_BaseMap", diffuse);
        material.SetTexture("_BumpMap", normal);
        material.SetTexture("_OcclusionMap", ao);
        material.SetTextureScale("_BaseMap", tiling);
        material.SetTextureScale("_BumpMap", tiling);
        material.SetTextureScale("_OcclusionMap", tiling);
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_BumpScale", .65f);
        material.SetFloat("_OcclusionStrength", .8f);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", smoothness);
        material.EnableKeyword("_NORMALMAP");
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material ConfigureFernMaterial()
    {
        string path = MaterialFolder + "/M_N2_Helecho_Realista.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("No se encontró URP/Lit.");
            material = new Material(shader) { name = "M_N2_Helecho_Realista" };
            AssetDatabase.CreateAsset(material, path);
        }
        Texture2D diffuse = BuildFernBaseMap();
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(FernNormal);
        if (diffuse == null || normal == null)
            throw new InvalidOperationException("No se importaron las texturas del helecho realista.");
        material.SetTexture("_BaseMap", diffuse);
        material.SetTexture("_BumpMap", normal);
        material.SetColor("_BaseColor", new Color(.82f, .92f, .78f, 1f));
        material.SetFloat("_BumpScale", .55f);
        material.SetFloat("_Smoothness", .08f);
        material.SetFloat("_AlphaClip", 1f);
        material.SetFloat("_Cutoff", .38f);
        material.SetFloat("_Cull", 0f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_ALPHATEST_ON");
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        material.doubleSidedGI = true;
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D BuildFernBaseMap()
    {
        const string outputFolder = "Assets/NeuroPhobia_Level2_ParkFinal/Generated/Textures";
        const string outputPath = outputFolder + "/T_N2_Helecho_BaseAlpha.png";
        EnsureAssetFolder(outputFolder);
        SetReadable(FernDiffuse, true);
        SetReadable(FernAlpha, true);
        Texture2D color = AssetDatabase.LoadAssetAtPath<Texture2D>(FernDiffuse);
        Texture2D alpha = AssetDatabase.LoadAssetAtPath<Texture2D>(FernAlpha);
        if (color == null || alpha == null || color.width != alpha.width || color.height != alpha.height)
            throw new InvalidOperationException("Diffuse y alpha del helecho no son compatibles.");
        Color32[] colors = color.GetPixels32();
        Color32[] alphas = alpha.GetPixels32();
        for (int i = 0; i < colors.Length; i++) colors[i].a = alphas[i].r;
        Texture2D combined = new Texture2D(color.width, color.height, TextureFormat.RGBA32, true, false);
        combined.SetPixels32(colors);
        combined.Apply(true, false);
        File.WriteAllBytes(outputPath, combined.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(combined);
        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(outputPath) as TextureImporter;
        if (importer != null)
        {
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(outputPath);
    }

    private static void ConfigureNormalMap(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
    }

    private static void SetReadable(string path, bool readable)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.isReadable != readable)
        {
            importer.isReadable = readable;
            importer.SaveAndReimport();
        }
    }

    private static void EnsureAssetFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void PlaceFern(GameObject prefab, Material material, Transform parent, Vector3 worldPosition,
        int seed, float minimumHeight, float maximumHeight)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene) as GameObject;
        if (instance == null) throw new InvalidOperationException("No se pudo instanciar el helecho.");
        instance.name = "Helecho_Realista_" + (seed + 1).ToString("00");
        instance.transform.SetParent(parent, true);
        instance.transform.position = worldPosition;
        instance.transform.rotation = Quaternion.Euler(0f, Mathf.Repeat(seed * 137.508f, 360f), 0f);
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        NormalizeHeight(instance, Mathf.Lerp(minimumHeight, maximumHeight, Hash01(seed + 19)));
        SnapToGround(instance, parent.root.position.y);
        foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        GameObjectUtility.SetStaticEditorFlags(instance,
            StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
    }

    private static void NormalizeHeight(GameObject instance, float targetHeight)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        if (bounds.size.y > .001f) instance.transform.localScale *= targetHeight / bounds.size.y;
    }

    private static void SnapToGround(GameObject instance, float floorY)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        instance.transform.position += Vector3.up * (floorY - bounds.min.y);
    }

    private static void ApplyMaterialByName(Transform root, string name, Material material)
    {
        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            if (transform.name == name)
                foreach (Renderer renderer in transform.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterial = material;
    }

    private static void DisableObviousCartoonFlowers(Transform environment)
    {
        Transform group = environment.Find("03_ARBUSTOS_FLORES");
        if (group == null) return;
        foreach (Transform child in group.Cast<Transform>())
        {
            string lower = child.name.ToLowerInvariant();
            if (lower.StartsWith("flor_") || lower.StartsWith("flower_") || lower.Contains("mega_flor"))
                child.gameObject.SetActive(false);
        }
    }

    private static void SetExpectedInactive(Transform root, string childName)
    {
        Transform child = root.Find(childName);
        if (child != null) child.gameObject.SetActive(false);
    }

    private static void AssertUnchanged(GameObject go, Transform parent, Vector3 position, Quaternion rotation,
        Vector3 scale, string label)
    {
        if (go.transform.parent != parent || go.transform.position != position ||
            go.transform.rotation != rotation || go.transform.localScale != scale || !go.activeSelf)
            throw new InvalidOperationException("El rescate alteró transform/estado de " + label + ".");
    }

    private static Transform NewGroup(string name, Transform parent)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static GameObject Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform result = FindRecursive(root.transform, name);
            if (result != null) return result.gameObject;
        }
        return null;
    }

    private static Transform FindRecursive(Transform current, string name)
    {
        if (string.Equals(current.name, name, StringComparison.OrdinalIgnoreCase)) return current;
        foreach (Transform child in current)
        {
            Transform result = FindRecursive(child, name);
            if (result != null) return result;
        }
        return null;
    }

    private static float Hash01(int value)
    {
        float hash = Mathf.Sin(value * 12.9898f + 78.233f) * 43758.5453f;
        return hash - Mathf.Floor(hash);
    }
}
#endif
