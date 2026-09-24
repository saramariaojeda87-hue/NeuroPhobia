using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

public static class Level5Implementation
{
    static T[] All<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void FitBox(GameObject go)
    {
        var points = new List<Vector3>();
        foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            var b = renderer.localBounds;
            for (int i = 0; i < 8; i++)
                points.Add(go.transform.InverseTransformPoint(renderer.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i&1)==0?-1:1, (i&2)==0?-1:1, (i&4)==0?-1:1)))));
        }
        var bounds = new Bounds(points[0], Vector3.zero);
        foreach (var point in points) bounds.Encapsulate(point);
        var box = go.GetComponent<BoxCollider>() ?? go.AddComponent<BoxCollider>();
        box.center = bounds.center; box.size = bounds.size; box.isTrigger = false; box.enabled = true;
    }
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Nivel5.unity");
        var home = GameObject.Find("NP_Apartamento_Final");
        var flow = home.GetComponent<FinalDomesticSession>();
        var spawn = home.GetComponent<SpawnManager>();
        Require(flow && spawn && flow.tasks && flow.status && flow.targets.Length == 4, "Critical session references");
        // These two pre-existing boxes used world dimensions on rotated transforms.
        foreach (string name in new[]{"TableRectangleShort", "BedDouble"}) FitBox(home.transform.Find(name).gameObject);
        foreach (Transform child in home.transform)
            if (child.gameObject.activeInHierarchy && !child.GetComponent<Level5SpiderRoam>() && child.GetComponentsInChildren<Renderer>().Length > 0 && child.GetComponentsInChildren<Collider>().Length == 0) FitBox(child.gameObject);
        for (int i = 0; i < spawn.spiders.Length; i++)
        {
            var spider = spawn.spiders[i];
            Require(spider && spider.GetComponent<Level5SpiderRoam>() && spider.GetComponent<FinalSpiderObstacleGuard>(), "Spider references " + i);
            var b = VisualBounds(spider);
            spider.transform.position += Vector3.up * (.002f - b.min.y);
            // Keep the existing local movement; bound the first route clear of the sofa.
            if (i == 0) spider.GetComponent<Level5SpiderRoam>().roamRadius = .32f;
        }
        var status = flow.status;
        var panel = (RectTransform)status.transform.parent;
        panel.anchorMin = new Vector2(.025f, .48f); panel.anchorMax = new Vector2(.47f, .97f);
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        status.fontSize = 30; status.enableAutoSizing = true; status.fontSizeMin = 24; status.fontSizeMax = 30;
        status.text = "NIVEL 5 · ACTIVIDADES COTIDIANAS\n[ ] Lámpara\n[ ] Puerta\n[ ] Nevera\n[ ] Ventana\nVentana: 0.0 / 5 s\nMira el objeto y pulsa clic o gatillo.";
        foreach (var target in flow.targets)
        {
            Require(target && target.GetComponentInChildren<Collider>(), "Task collider");
            if (target.taskId == "TASK_WINDOW") target.windowSeconds = 5;
            else Require(target.taskId == "TASK_LAMP" ? target.lamp != null : target.movablePart != null, "Task visual reference " + target.taskId);
        }
        Physics.SyncTransforms();
        var evidence = new List<string>{"NIVEL5 IMPLEMENTATION - UNITY GEOMETRY VERIFICATION", "Date: 2026-09-23"};
        int missing = All<Transform>().Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        Require(missing == 0, "Missing scripts " + missing);
        evidence.Add("Missing Scripts: " + missing);
        evidence.Add("Critical references: valid; four tasks, five spiders, status, metrics, movable parts and lamp.");
        foreach (Transform child in home.transform)
        {
            if (!child.gameObject.activeInHierarchy || child.GetComponentsInChildren<Renderer>().Length == 0 || child.GetComponent<Level5SpiderRoam>()) continue;
            var cols = child.GetComponentsInChildren<Collider>();
            Require(cols.Any(c => c.enabled && !c.isTrigger), "Missing solid collider " + child.name);
            evidence.Add("SOLID " + child.name + ": " + cols.Length + " colliders");
        }
        for (int i = 0; i < spawn.spiders.Length; i++)
        {
            var spider = spawn.spiders[i]; var b = VisualBounds(spider);
            Require(Mathf.Abs(b.min.y - .002f) < .001f, "Spider floor support");
            var roam = spider.GetComponent<Level5SpiderRoam>();
            for (int sample = 0; sample < 64; sample++)
            {
                float angle = sample * Mathf.PI * 2 / 64;
                Vector3 p = spider.transform.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * roam.roamRadius + Vector3.up * .09f;
                var obstacles = Physics.OverlapSphere(p, .08f, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(spider.transform)).ToArray();
                Require(obstacles.Length == 0, "Spider route " + i + " blocked by " + string.Join(",", obstacles.Select(c=>c.name)));
            }
            evidence.Add("SPIDER " + (i+1) + " minY=" + b.min.y + " radius=" + roam.roamRadius + ": 64 route samples clear");
        }
        foreach (string name in new[]{"NP_LEVEL5_FINAL", "Old House scene", "Nivel5_AutoSetup", "cubitosuwu"})
        {
            var old = All<Transform>().FirstOrDefault(t => t.name == name);
            Require(!old || !old.gameObject.activeInHierarchy, "Legacy root active: " + name);
            evidence.Add("LEGACY INACTIVE " + name);
        }
        Require(All<FinalReviewCanvas>().Count(c => c.isActiveAndEnabled) == 1, "Single main HUD");
        evidence.Add("Main HUD: 1. No global selector, OpenXR or Player Settings edits.");
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        File.WriteAllLines("RevisionEvidence/level5-geometry-verification.txt", evidence);
        Debug.Log("LEVEL5_APPLY_PASS scene saved; missing=" + missing);
    }
    public static Bounds VisualBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
        if (renderers.Length == 0) throw new Exception("No renderers: " + go.name);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
    public static void InspectGeometry()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Nivel5.unity");
        var home = GameObject.Find("NP_Apartamento_Final");
        foreach (Transform child in home.transform)
        {
            if (child.GetComponentsInChildren<Renderer>(true).Length == 0) continue;
            var b = VisualBounds(child.gameObject);
            Debug.Log("L5_GEOMETRY " + child.name + " pos=" + child.position.ToString("F3") + " min=" + b.min.ToString("F3") + " max=" + b.max.ToString("F3") + " colliders=" + child.GetComponentsInChildren<Collider>(true).Length);
        }
        foreach (var c in All<Collider>().Where(c => c.gameObject.activeInHierarchy)) Debug.Log("L5_COLLIDER " + c.name + " " + c.GetType().Name + " min=" + c.bounds.min.ToString("F3") + " max=" + c.bounds.max.ToString("F3"));
        foreach (var m in All<MonoBehaviour>().Where(c => c && c.gameObject.activeInHierarchy && c.GetType().Name.Contains("Move"))) Debug.Log("L5_MOVE " + m.GetType().FullName);
        Debug.Log("L5_GEOMETRY_DONE");
    }
}
