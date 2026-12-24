using UnityEngine;

public class SaveBlockZone : MonoBehaviour
{
    public static int ActiveZoneCount { get; private set; }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) ActiveZoneCount++;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) ActiveZoneCount = Mathf.Max(0, ActiveZoneCount - 1);
    }

    private void OnDestroy()
    {
        ActiveZoneCount = 0;
    }
}