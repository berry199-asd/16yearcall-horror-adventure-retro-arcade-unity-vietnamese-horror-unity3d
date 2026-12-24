using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class SecurityDoorOpener : MonoBehaviour
{
    [SerializeField] private DoorInteraction door;
    [SerializeField] private bool closeWhenGuardLeaves = true;
    [SerializeField] private float closeDelay = 0.5f;

    private int guardsInZone = 0;
    private Coroutine closeRoutine;

    private void Awake()
    {
        if (door == null)
            door = GetComponentInParent<DoorInteraction>();
    }

    private void OnTriggerEnter(Collider other)
    {
        SecurityGuardAI guard = other.GetComponentInParent<SecurityGuardAI>();
        if (guard == null || door == null) return;

        guardsInZone++;

        if (closeRoutine != null)
        {
            StopCoroutine(closeRoutine);
            closeRoutine = null;
        }

        if (!door.isOpen)
        {
            door.Open();
            // Tùy chọn: gọi guard.PauseForDoor(0.4f) nếu muốn bảo vệ đứng chờ cửa mở hé rồi mới bước qua
        }
    }

    private void OnTriggerExit(Collider other)
    {
        SecurityGuardAI guard = other.GetComponentInParent<SecurityGuardAI>();
        if (guard == null || door == null) return;

        guardsInZone = Mathf.Max(0, guardsInZone - 1);

        if (closeWhenGuardLeaves && guardsInZone == 0)
        {
            closeRoutine = StartCoroutine(CloseAfterDelay());
        }
    }

    private IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSeconds(closeDelay);
        if (guardsInZone == 0 && door.isOpen)
        {
            door.Close();
        }
        closeRoutine = null;
    }
}