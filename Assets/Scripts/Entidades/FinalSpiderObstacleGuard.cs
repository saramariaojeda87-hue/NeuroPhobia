using UnityEngine;
/// <summary>Bloquea el paso de una araña por arquitectura sin generar arrays cada frame.</summary>
[DefaultExecutionOrder(10000)]
public sealed class FinalSpiderObstacleGuard : MonoBehaviour
{
    public float radius = .12f;
    public float probeHeight = .2f;
    private Vector3 previous;
    private readonly RaycastHit[] hits = new RaycastHit[24];
    private void OnEnable() { previous = transform.position; }
    private void LateUpdate()
    {
        Vector3 delta = transform.position - previous;
        float distance = delta.magnitude;
        if(distance > .00001f)
        {
            int count = Physics.SphereCastNonAlloc(previous + Vector3.up * probeHeight, radius, delta / distance, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = count == hits.Length;
            for(int i=0; i<count; i++)
                if(!hits[i].transform.IsChildOf(transform) && hits[i].normal.y < .6f) blocked = true;
            if(blocked) transform.position = previous;
        }
        previous = transform.position;
    }
}

