using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Read-only inventory. Never saves scenes or changes import settings.
public static class PerformanceCodeAudit
{
    static readonly List<string> lines = new List<string>();
    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;
    public static void Run()
    {
        lines.Clear();
        lines.Add("PERFORMANCE INVENTORY - " + DateTime.UtcNow.ToString("o"));
        var materials = new HashSet<Material>();
        var textures = new HashSet<Texture>();
        int missingTotal = 0;
        for (int level = 1; level <= 5; level++)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Nivel" + level + ".unity");
            var roots = scene.GetRootGameObjects();
            var transforms = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            int missing = transforms.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            missingTotal += missing;
            var lights = roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)).ToArray();
            var active = lights.Where(l => l.isActiveAndEnabled).ToArray();
            lines.Add($"SCENE Nivel{level}: missing={missing}; lights total={lights.Length}, active={active.Length}, realtime active={active.Count(l=>l.lightmapBakeType==LightmapBakeType.Realtime)}, mixed active={active.Count(l=>l.lightmapBakeType==LightmapBakeType.Mixed)}, shadows active={active.Count(l=>l.shadows!=LightShadows.None)}");
            foreach (var l in lights)
                lines.Add($"LIGHT active={l.isActiveAndEnabled} {PathOf(l.transform)} type={l.type} bake={l.lightmapBakeType} shadows={l.shadows} intensity={l.intensity} range={l.range} mask={l.cullingMask} pos={l.transform.position}");
            foreach (var group in active.GroupBy(l => new { l.type, l.lightmapBakeType, l.shadows, l.intensity, l.range, l.color, l.cullingMask, pos=l.transform.position, rot=l.transform.rotation }).Where(g=>g.Count()>1))
                lines.Add("DUPLICATE LIGHT CANDIDATES " + string.Join(" | ",group.Select(l=>PathOf(l.transform))));
            foreach (var l in active.Where(l=>l.intensity<=0 || l.cullingMask==0)) lines.Add("ZERO CONTRIBUTION LIGHT " + PathOf(l.transform));
            var colliders = roots.SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).Where(c=>c.enabled && c.gameObject.activeInHierarchy).ToArray();
            lines.Add($"COLLIDERS active={colliders.Length} mesh={colliders.OfType<MeshCollider>().Count()}");
            foreach (var c in colliders.OfType<MeshCollider>()) lines.Add($"MESH COLLIDER {PathOf(c.transform)} convex={c.convex} vertices={(c.sharedMesh ? c.sharedMesh.vertexCount : 0)} bounds={c.bounds.size}");
            var meshUses = new List<Mesh>();
            foreach (var r in roots.SelectMany(root=>root.GetComponentsInChildren<Renderer>(true)).Where(r=>r.enabled && r.gameObject.activeInHierarchy))
            {
                foreach(var m in r.sharedMaterials) if(m) materials.Add(m);
                Mesh mesh = (r as SkinnedMeshRenderer)?.sharedMesh;
                if (!mesh) mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh) meshUses.Add(mesh);
            }
            foreach (var g in meshUses.GroupBy(m=>m).OrderByDescending(g=>(long)g.Key.vertexCount*g.Count()).Take(12))
                lines.Add($"MESH {AssetDatabase.GetAssetPath(g.Key)}::{g.Key.name} vertices={g.Key.vertexCount} instances={g.Count()}");
            foreach (var t in transforms)
            {
                var controllers = t.GetComponents<MonoBehaviour>().Where(c=>c && (c.GetType().Name.Contains("Spider") || c is AranaController)).ToArray();
                if (controllers.Length==0) continue;
                var animators=t.GetComponentsInChildren<Animator>(true);
                lines.Add($"SPIDER {PathOf(t)} active={t.gameObject.activeInHierarchy} controllers=" + string.Join(",",controllers.Select(c=>c.GetType().Name+":"+c.enabled)) + $" animators={animators.Length} enabledActive={animators.Count(a=>a.isActiveAndEnabled)}");
            }
            lines.Add("ACTIVE RUNTIME " + string.Join(",",roots.SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Where(c=>c && c.isActiveAndEnabled && c.GetType().Assembly.GetName().Name=="Assembly-CSharp").Select(c=>c.GetType().FullName).Distinct()));
        }
        foreach(var m in materials)
            foreach(string property in m.GetTexturePropertyNames()) { var t=m.GetTexture(property); if(t) textures.Add(t); }
        lines.Add($"ACTIVE MATERIALS unique={materials.Count}; textures unique={textures.Count}");
        foreach(var t in textures.OrderByDescending(t=>(long)t.width*t.height))
        {
            var path=AssetDatabase.GetAssetPath(t);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null) continue;
            var android=importer.GetPlatformTextureSettings("Android");
            lines.Add($"TEXTURE {path} imported={t.width}x{t.height} max={importer.maxTextureSize} readable={importer.isReadable} mipmaps={importer.mipmapEnabled} compression={importer.textureCompression} AndroidOverride={android.overridden} AndroidMax={android.maxTextureSize} AndroidFormat={android.format}");
        }
        // Full serialized property equality ignoring only the asset display name.
        foreach(var g in materials.GroupBy(m=>System.Text.RegularExpressions.Regex.Replace(EditorJsonUtility.ToJson(m), "\"m_Name\":\"[^\"]*\"", "\"m_Name\":\"\"" )).Where(g=>g.Count()>1))
            lines.Add("IDENTICAL MATERIAL CANDIDATES " + string.Join(" | ",g.Select(m=>AssetDatabase.GetAssetPath(m))));
        lines.Add("MISSING SCRIPTS TOTAL="+missingTotal);
        int textureAssets = 0, largeLimits = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[]{"Assets"}))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            textureAssets++;
            var android = importer.GetPlatformTextureSettings("Android");
            int limit = android.overridden ? android.maxTextureSize : importer.maxTextureSize;
            if (limit > 2048 || importer.isReadable || importer.textureCompression == TextureImporterCompression.Uncompressed)
            {
                if (limit > 2048) largeLimits++;
                lines.Add($"TEXTURE IMPORT REVIEW {path} effectiveAndroidMax={limit} readable={importer.isReadable} compression={importer.textureCompression} type={importer.textureType}");
            }
        }
        lines.Add($"GLOBAL TEXTURE IMPORTERS={textureAssets}; limits above 2048={largeLimits}; limits are not source dimensions.");
        Directory.CreateDirectory("RevisionEvidence");
        File.WriteAllLines("RevisionEvidence/performance-scene-inventory.txt",lines);
        if(missingTotal!=0) throw new Exception("Missing scripts="+missingTotal);
        Debug.Log("PERFORMANCE_INVENTORY_PASS missing="+missingTotal);
    }
}
