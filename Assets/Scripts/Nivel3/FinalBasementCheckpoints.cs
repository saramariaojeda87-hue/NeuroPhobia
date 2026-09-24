using TMPro;
using UnityEngine;
public sealed class FinalBasementCheckpoints : MonoBehaviour
{
    public Transform spider;
    public TMP_Text status;
    public MetricsCollector metrics;
    public int Checkpoint { get; private set; }
    private NeuroPhobiaControlModeSelector selector;
    private float hold, nextHud;
    private bool done;
    private int shownDistance = -1, shownCheckpoint = -1;
    private void Start() { selector = FindFirstObjectByType<NeuroPhobiaControlModeSelector>(); }
    private void Update()
    {
        if(done || !selector || !selector.ActiveGameplayCamera || Time.timeScale == 0) return;
        var camera = selector.ActiveGameplayCamera;
        Vector3 flat = camera.transform.position - spider.position; flat.y=0;
        float limit = Checkpoint == 0 ? 3f : 1f;
        bool looking = Vector3.Angle(camera.transform.forward, spider.position-camera.transform.position) < 25;
        bool calm = GameStateManager.CurrentState == GameState.BREATHING;
        hold = flat.magnitude <= limit + .15f && looking && !calm ? hold + Time.deltaTime : 0;
        if(hold >= 3f) { Checkpoint++; hold=0; if(metrics) metrics.RegisterTaskCompletion(Checkpoint == 1 ? "CP1_3M" : "CP2_1M"); }
        if(Time.unscaledTime >= nextHud)
        {
            nextHud = Time.unscaledTime + .15f;
            int tenths = Mathf.RoundToInt(flat.magnitude * 10);
            if (tenths != shownDistance || Checkpoint != shownCheckpoint) status.text = "SÓTANO · APROXIMACIÓN\nLa araña patrulla lentamente y no te persigue.\n" +
                (Checkpoint == 0 ? "CP1: observa durante 3 s desde unos 3 m." : "CP2: observa durante 3 s desde aproximadamente 1 m.") +
                "\nDistancia: " + flat.magnitude.ToString("F1") + " m";
            shownDistance = tenths; shownCheckpoint = Checkpoint;
        }
        if(Checkpoint >= 2)
        {
            done=true; status.text="Aproximación completada.";
            var result = metrics ? metrics.BuildMetrics(true) : new LevelMetrics();
            result.level=3; result.levelPassed=true;
            SessionManager.Instance.AddLevelMetrics(result);
            Invoke(nameof(Next),3f);
        }
    }
    private void Next() => LevelManager.Instance.LoadLevel(4);
}

