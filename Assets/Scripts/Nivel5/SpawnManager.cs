using UnityEngine;
public sealed class SpawnManager : MonoBehaviour
{
    public GameObject[] spiders;
    public static int CountForGrade(int grade) => Mathf.Clamp(grade, 1, 5);
    public int ActiveSpiderCount
    {
        get { int count = 0; foreach (var spider in spiders) if (spider && spider.activeInHierarchy) count++; return count; }
    }
    private void Awake()
    {
        int count = CountForGrade(SessionManager.Instance != null ? SessionManager.Instance.PhobiaGrade : 1);
        for(int i=0; i<spiders.Length; i++) if(spiders[i]) spiders[i].SetActive(i < count);
    }
    private void Start()
    {
        var report = SessionManager.Instance != null ? SessionManager.Instance.GetReport() : null;
        if (report != null) report.activeSpiderCount = ActiveSpiderCount;
    }
}

