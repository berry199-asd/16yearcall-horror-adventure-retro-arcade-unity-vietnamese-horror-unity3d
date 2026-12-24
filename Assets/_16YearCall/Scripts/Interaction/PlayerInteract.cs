using UnityEngine;
using UnityEngine.UI;

public class PlayerInteract : MonoBehaviour
{
    [Header("Cài đặt tia nhìn")]
    public float interactRange = 2.5f;
    public KeyCode interactKey = KeyCode.E;

    [Header("Hiệu ứng tâm nhìn (Tùy chọn)")]
    public Image crosshairImage;
    public Color normalColor = Color.white;
    public Color highlightColor = Color.red;

    private Camera _cam;

    void Start()
    {
        _cam = GetComponent<Camera>();
    }

    void Update()
    {
        // Bắn một tia vô hình từ chính giữa màn hình (0.5, 0.5) về phía trước
        Ray ray = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit hit;

        DoorInteraction targetDoor = null;

        if (Physics.Raycast(ray, out hit, interactRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            // Tìm script DoorInteraction trên vật trúng tia hoặc trên đối tượng cha (DoorPivot)
            targetDoor = hit.collider.GetComponentInParent<DoorInteraction>();
        }

        // Đổi màu tâm nhìn khi chỉ đúng vào cánh cửa có thể mở
        if (crosshairImage != null)
        {
            crosshairImage.color = (targetDoor != null) ? highlightColor : normalColor;
        }

        // Chỉ mở cửa khi tâm nhìn đang chỉ vào cửa và nhấn E
        if (targetDoor != null && Input.GetKeyDown(interactKey))
        {
            targetDoor.Interact();
        }
    }
}