using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class FinalUnityReview
{
    public static void Audit()
    {
        Directory.CreateDirectory("RevisionEvidence");
        var report = new StringBuilder();
        foreach (var path in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && (p.EndsWith(".unity") || p.EndsWith(".prefab"))))
        {
            report.AppendLine("ASSET " + path);
            GameObject prefab = null;
            try
            {
                GameObject[] roots;
                if (path.EndsWith(".unity")) roots = EditorSceneManager.OpenScene(path, OpenSceneMode.Single).GetRootGameObjects();
                else { prefab = PrefabUtility.LoadPrefabContents(path); roots = new[] { prefab }; }
                foreach (var t in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                {
                    var go = t.gameObject;
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                    if (missing > 0) report.AppendLine("MISSING_SCRIPT " + go.name + " count=" + missing);
                    foreach (var c in go.GetComponents<Component>())
                    {
                        if (c == null) continue;
                        var so = new SerializedObject(c);
                        var p = so.GetIterator();
                        while (p.NextVisible(true))
                            if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && p.objectReferenceInstanceIDValue != 0)
                                report.AppendLine("BROKEN_REF " + go.name + "/" + c.GetType().Name + "/" + p.propertyPath);
                    }
                    if (!path.StartsWith("Assets/Scenes/") || path.Contains("BACKUP")) continue;
                    if (go.GetComponents<MonoBehaviour>().Any(m => m != null && m.GetType().Assembly.GetName().Name == "Assembly-CSharp") || go.GetComponent<Camera>() || go.GetComponent<Light>() || go.GetComponent<Canvas>() || t.parent == null)
                        report.AppendLine("OBJECT " + go.name + " active=" + go.activeInHierarchy + " pos=" + t.position + " scale=" + t.lossyScale + " components=" + string.Join(",", go.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name)));
                }
            }
            catch(Exception ex) { report.AppendLine("AUDIT_ERROR " + ex); }
            finally { if(prefab != null) PrefabUtility.UnloadPrefabContents(prefab); }
        }
        File.WriteAllText("RevisionEvidence/scene-audit.txt", report.ToString());
        Debug.Log("FinalUnityReview: audit complete");
    }
}
