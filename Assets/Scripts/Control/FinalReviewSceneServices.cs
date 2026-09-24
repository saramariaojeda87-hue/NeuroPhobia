using UnityEngine;
[DefaultExecutionOrder(-21000)]
public sealed class FinalReviewSceneServices : MonoBehaviour
{
    public int level;
    private void Awake()
    {
        if (SessionManager.Instance == null)
        {
            var services = new GameObject("NeuroPhobiaManagers");
            services.AddComponent<FastAPIClient>();
            services.AddComponent<SessionManager>();
        }
        if (LevelManager.Instance == null) new GameObject("LevelManager").AddComponent<LevelManager>();
        if (level > 0)
        {
            if (string.IsNullOrEmpty(SessionManager.Instance.SessionId)) SessionManager.Instance.StartSession(1);
            SessionManager.Instance.CurrentLevel = level;
            GameStateManager.SetState(GameState.PLAYING);
        }
    }
}

