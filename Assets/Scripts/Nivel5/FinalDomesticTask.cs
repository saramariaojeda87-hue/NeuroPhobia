using UnityEngine;
public sealed class FinalDomesticTask : MonoBehaviour
{
    public string taskId;
    public Transform movablePart;
    public Light lamp;
    public float windowSeconds = 5f;
    public bool Completed { get; private set; }
    public bool Activated { get; private set; }
    private Quaternion initialRotation;
    private float gaze;
    public float GazeSeconds => gaze;
    private void Awake() { if(movablePart) initialRotation = movablePart.localRotation; }
    public void Interact(TaskManager manager)
    {
        if (!enabled || Completed || manager == null || GameStateManager.CurrentState == GameState.SESSION_END || taskId == "TASK_WINDOW") return;
        Activated = !Activated;
        if(lamp) lamp.enabled = Activated;
        if(movablePart) movablePart.localRotation = initialRotation * Quaternion.Euler(0, Activated ? -85 : 0, 0);
        Completed = true;
        manager.CompleteTask(taskId);
    }
    public void Observe(bool looking, float delta, TaskManager manager)
    {
        if(!enabled || manager == null || GameStateManager.CurrentState == GameState.SESSION_END || taskId != "TASK_WINDOW" || Completed) return;
        gaze = looking ? Mathf.Min(windowSeconds, gaze + Mathf.Max(0, delta)) : 0;
        if(gaze >= windowSeconds) { Completed = true; manager.CompleteTask(taskId); }
    }
}

