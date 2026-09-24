using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(11000)]
public sealed class FinalDomesticSession : MonoBehaviour
{
    public TaskManager tasks;
    public FinalDomesticTask[] targets;
    public TMP_Text status;
    private NeuroPhobiaControlModeSelector selector;
    private SpawnManager spawn;
    private bool heldBefore;
    private bool finished;
    private Collider lastHit;
    private FinalDomesticTask lastTarget;
    private int hudMask = -1, hudTenths = -1;
    private bool hudFinished, hudSaved;
    private float hudDuration = -1;
    private readonly StringBuilder hud = new StringBuilder(320);
    private void Start()
    {
        selector = FindFirstObjectByType<NeuroPhobiaControlModeSelector>();
        spawn = GetComponent<SpawnManager>();
        RenderHud();
    }
    private void Update()
    {
        if (GameStateManager.CurrentState == GameState.SESSION_END)
        {
            StopGameplay();
            RenderHud();
            return;
        }
        if (finished) return;
        if (!selector || !selector.ActiveGameplayCamera || Time.timeScale == 0)
        {
            foreach (var item in targets) if (item) item.Observe(false, 0, tasks);
            RenderHud();
            return;
        }
        var report = SessionManager.Instance ? SessionManager.Instance.GetReport() : null;
        if (report != null && spawn) report.activeSpiderCount = spawn.ActiveSpiderCount;
        var camera = selector.ActiveGameplayCamera;
        bool held = FinalReviewInput.Held(selector.CurrentMode == NeuroPhobiaControlModeSelector.ControlMode.VirtualReality);
        FinalDomesticTask target = null;
        if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 3f))
        {
            if (lastHit != hit.collider)
            {
                lastHit = hit.collider;
                lastTarget = hit.collider.GetComponentInParent<FinalDomesticTask>();
            }
            target = lastTarget;
        }
        if (held && !heldBefore && target) target.Interact(tasks);
        heldBefore = held;
        foreach (var item in targets) if (item) item.Observe(item == target, Time.deltaTime, tasks);
        if (GameStateManager.CurrentState == GameState.SESSION_END) StopGameplay();
        RenderHud();
    }
    private void StopGameplay()
    {
        if (finished) return;
        finished = true;
        foreach (var item in targets) if (item) item.enabled = false;
        if (tasks) { tasks.enabled = false; if (tasks.metricsCollector) tasks.metricsCollector.enabled = false; }
        if (spawn) foreach (var spider in spawn.spiders)
        {
            if (!spider) continue;
            foreach (var roam in spider.GetComponentsInChildren<Level5SpiderRoam>(true)) roam.enabled = false;
            foreach (var animator in spider.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
        }
        foreach (var controller in FindObjectsByType<NeuroPhobiaDesktopController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (controller.gameObject.scene == gameObject.scene) controller.enabled = false;
        if (selector && selector.xrOrigin)
            foreach (var component in selector.xrOrigin.GetComponentsInChildren<MonoBehaviour>(true))
                for (var type = component ? component.GetType() : null; type != null; type = type.BaseType)
                    if (type.Name == "LocomotionProvider") { component.enabled = false; break; }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    private void RenderHud()
    {
        if (!status) return;
        int mask = 0, tenths = 0;
        for (int i = 0; i < targets.Length; i++)
        {
            var item = targets[i];
            if (!item) continue;
            if (item.Completed) mask |= 1 << i;
            if (item.taskId == "TASK_WINDOW") tenths = Mathf.RoundToInt(item.GazeSeconds * 10);
        }
        var session = SessionManager.Instance;
        var report = session ? session.GetReport() : null;
        bool saved = session && session.LastSaveSucceeded;
        float duration = report != null ? Mathf.Round(report.totalDuration) : -1;
        if (mask == hudMask && tenths == hudTenths && finished == hudFinished && saved == hudSaved && duration == hudDuration) return;
        hudMask = mask; hudTenths = tenths; hudFinished = finished; hudSaved = saved; hudDuration = duration;
        hud.Clear();
        hud.Append("NIVEL 5 · ACTIVIDADES COTIDIANAS\n");
        foreach (var item in targets)
        {
            if (!item) continue;
            string label = item.taskId == "TASK_LAMP" ? "Lámpara" : item.taskId == "TASK_DOOR" ? "Puerta" : item.taskId == "TASK_FRIDGE" ? "Nevera" : "Ventana";
            hud.Append(item.Completed ? "[X] " : "[ ] ").Append(label).Append('\n');
        }
        if (finished)
        {
            hud.Append("\nSESIÓN COMPLETADA · 4 / 4\nDuración: ").Append(report != null ? report.totalDuration.ToString("F0") : "—").Append(" s\n")
                .Append(saved ? "Reporte JSON guardado." : "No se pudo guardar el reporte local.").Append("\nFinaliza con Volver al menú.");
        }
        else
        {
            foreach (var item in targets) if (item && item.taskId == "TASK_WINDOW")
                hud.Append("Ventana: ").Append(item.GazeSeconds.ToString("F1", CultureInfo.InvariantCulture)).Append(" / 5 s\n");
            hud.Append("Mira el objeto y pulsa clic o gatillo.");
        }
        status.SetText(hud);
    }
}
