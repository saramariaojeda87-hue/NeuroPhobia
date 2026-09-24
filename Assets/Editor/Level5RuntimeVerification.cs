using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class Level5RuntimeVerification
{
    const string Key = "Level5RuntimeVerification.Running";
    static int stage, grade = 1, frames, checks;
    static double started;
    static Vector3[] endPositions;
    static FinalDomesticSession flow;
    static SpawnManager spawn;
    static string results = "Nivel5 runtime verification\n";
    static Level5RuntimeVerification() { EditorApplication.update += Tick; }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Nivel5.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.isPlaying = true;
    }
    static void Check(bool value, string description)
    {
        if (!value) throw new Exception(description);
        checks++; results += "PASS " + description + "\n";
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (started == 0) started = EditorApplication.timeSinceStartup;
        try
        {
            if (EditorApplication.timeSinceStartup - started > 180) throw new Exception("Runtime timeout");
            if (++frames < 30) return;
            if (stage == 0)
            {
                flow = UnityEngine.Object.FindFirstObjectByType<FinalDomesticSession>();
                if (!flow) return;
                var selector = UnityEngine.Object.FindFirstObjectByType<NeuroPhobiaControlModeSelector>();
                selector.SelectComputer();
                var session = SessionManager.Instance;
                session.StartSession(grade); session.CurrentLevel = 5;
                var api = session.GetComponent<FastAPIClient>();
                typeof(FastAPIClient).GetField("integrationEnabled", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(api, true);
                typeof(FastAPIClient).GetField("baseUrl", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(api, "http://127.0.0.1:1");
                spawn = flow.GetComponent<SpawnManager>();
                typeof(SpawnManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(spawn, null);
                typeof(SpawnManager).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(spawn, null);
                Check(spawn.ActiveSpiderCount == grade, "Grade " + grade + " actual spiders");
                Check(SpawnManager.CountForGrade(-1) == 1 && SpawnManager.CountForGrade(99) == 5, "Grade bounds");
                Check(JsonUtility.FromJson<SessionReport>("{\"sessionId\":\"old\",\"phobiaGrade\":2}").activeSpiderCount == 0, "Old JSON compatible");
                foreach (var item in flow.targets.Where(t => t.taskId != "TASK_WINDOW"))
                {
                    var col = item.GetComponentInChildren<Collider>();
                    // Approach the wall switch diagonally, clear of the floor lamp.
                    var origin = col.bounds.center + (item.taskId == "TASK_LAMP" ? new Vector3(1.2f, 0, -1.2f) : Vector3.back * 1.5f);
                    origin.y = 1.6f;
                    Vector3 direction = (col.bounds.center - origin).normalized;
                    Physics.SyncTransforms();
                    Check(Physics.Raycast(origin, direction, out var hit, 3f) && hit.collider.GetComponentInParent<FinalDomesticTask>() == item, item.taskId + " ray reachable; hit=" + (hit.collider ? hit.collider.name : "none"));
                    var before = item.movablePart ? item.movablePart.localRotation : Quaternion.identity;
                    item.Interact(flow.tasks);
                    Check(item.Completed, item.taskId + " completed");
                    Check(item.lamp ? item.lamp.enabled : Quaternion.Angle(before, item.movablePart.localRotation) > 80, item.taskId + " visual response");
                    var after = item.movablePart ? item.movablePart.localRotation : Quaternion.identity;
                    item.Interact(flow.tasks);
                    Check(item.Activated && (!item.movablePart || Quaternion.Angle(after, item.movablePart.localRotation) < .01f), item.taskId + " once only");
                }
                var window = flow.targets.Single(t => t.taskId == "TASK_WINDOW");
                window.Observe(true, 2.5f, flow.tasks);
                Check(!window.Completed && Mathf.Approximately(window.GazeSeconds, 2.5f), "Window partial progress");
                typeof(FinalDomesticSession).GetMethod("RenderHud", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(flow, null);
                Check(flow.status.text.Contains("Ventana: 2.5 / 5 s"), "Visible window progress");
                window.Observe(false, .1f, flow.tasks);
                Check(window.GazeSeconds == 0, "Window continuous reset");
                window.Observe(true, 4.9f, flow.tasks);
                Check(!window.Completed, "Window not completed early");
                window.Observe(true, .1f, flow.tasks);
                Check(window.Completed && GameStateManager.CurrentState == GameState.SESSION_END, "Four tasks end session");
                stage = 1; frames = 0;
            }
            else if (stage == 1)
            {
                Check(flow.targets.All(t => !t.enabled), "Final tasks disabled");
                Check(spawn.spiders.All(s => !s.GetComponent<Level5SpiderRoam>().enabled), "Spider movement disabled");
                Check(Time.timeScale > 0, "UI time remains running");
                Check(!UnityEngine.Object.FindFirstObjectByType<NeuroPhobiaDesktopController>(FindObjectsInactive.Include).enabled, "Desktop stopped");
                Check(flow.status.text.Contains("NIVEL 5 · ACTIVIDADES COTIDIANAS") && flow.status.text.Contains("SESIÓN COMPLETADA"), "Final HUD title");
                flow.status.ForceMeshUpdate();
                Check(!flow.status.isTextOverflowing, "Final HUD fits");
                var session = SessionManager.Instance;
                Check(session.LastSaveSucceeded && File.Exists(session.LastReportPath), "Local JSON with unavailable backend");
                var json = File.ReadAllText(session.LastReportPath);
                var report = JsonUtility.FromJson<SessionReport>(json);
                Check(report.sessionId == session.SessionId && report.phobiaGrade == grade && report.activeSpiderCount == grade && report.totalDuration >= 0, "JSON session grade count duration");
                Check(report.levelMetrics.Count == 1 && report.levelMetrics[0].level == 5 && report.levelMetrics[0].levelPassed && report.levelMetrics[0].taskCompletions.Count == 4, "JSON level tasks result");
                File.WriteAllText("RevisionEvidence/level5-runtime-grade" + grade + ".json", json);
                endPositions = spawn.spiders.Select(s => s.transform.position).ToArray();
                stage = 2; frames = 0;
            }
            else if (stage == 2)
            {
                Check(spawn.spiders.Select((s, i) => Vector3.Distance(s.transform.position, endPositions[i]) < .00001f).All(v => v), "Spiders remain stopped");
                if (++grade <= 5) { SceneManager.LoadScene("Nivel5"); stage = 0; frames = 0; }
                else
                {
                    var button = flow.status.GetComponentInParent<Canvas>().GetComponentInChildren<Button>();
                    Check(button && button.IsInteractable(), "Final menu button interactable");
                    button.onClick.Invoke(); stage = 3; frames = 0;
                }
            }
            else
            {
                Check(SceneManager.GetActiveScene().name == "MainMenu", "Final button returns to menu");
                results += "TOTAL PASS: " + checks + "\n";
                File.WriteAllText("RevisionEvidence/level5-runtime-tests.txt", results);
                SessionState.SetBool(Key, false);
                Debug.Log("LEVEL5_RUNTIME_PASS " + checks);
                EditorApplication.Exit(0);
            }
        }
        catch (Exception ex)
        {
            SessionState.SetBool(Key, false);
            File.WriteAllText("RevisionEvidence/level5-runtime-tests.txt", results + "FAIL " + ex);
            Debug.LogException(ex); EditorApplication.Exit(1);
        }
    }
}
