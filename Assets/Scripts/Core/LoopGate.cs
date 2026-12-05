using UnityEngine;

public sealed class LoopGate : MonoBehaviour
{
    [SerializeField] private Transform arrival;
    [SerializeField] private LoopGate arrivalGate;
    [SerializeField] private Transform streetExit;
    public Transform StreetExit => streetExit;
    public LoopGate ArrivalGate => arrivalGate;

    public bool InSharedTurn(Vector3 position)
    {
        Vector3 local = transform.InverseTransformPoint(position);
        return Mathf.Abs(local.x) < 1.50f && Mathf.Abs(local.z) < 3.7f;
    }
    [SerializeField, Min(.1f)] private float width = 1.29f;
    [SerializeField, Min(.1f)] private float height = 3f;

    // The local forward axis points out of the passage. Test the whole movement
    // segment so a slow frame cannot skip the threshold.
    public bool Crossed(Vector3 from, Vector3 to)
    {
        Vector3 a = transform.InverseTransformPoint(from);
        Vector3 b = transform.InverseTransformPoint(to);
        if (a.z > 0f || b.z <= 0f)
            return false;
        Vector3 crossing = Vector3.Lerp(a, b, -a.z / (b.z - a.z));
        return Mathf.Abs(crossing.x) <= width * .5f && crossing.y >= -.4f && crossing.y <= height;
    }

    public void Transfer(PlayerController player)
    {
        player.TranslateForLoop(arrival.position - transform.position);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.up * height * .5f, new Vector3(width, height, .1f));
        Gizmos.DrawLine(Vector3.up, Vector3.up + Vector3.forward);
    }
}
