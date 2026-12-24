using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Inspect3DController : MonoBehaviour
{
    [SerializeField] private Transform spawnPivot;
    [SerializeField] private Camera inspectCamera;
    [SerializeField] private RawImage previewRawImage;
    [SerializeField] private TextMeshProUGUI clueText;
    [SerializeField] private LayerMask hotspotLayer;
    [SerializeField] private float rotateSpeed = 200f;
    [SerializeField] private float minFov = 25f, maxFov = 60f;

    private GameObject _currentModel;
    private Quaternion _initialRot;

    public void ShowModel(GameObject prefab)
    {
        ClearModel();
        if (prefab == null) return;

        _currentModel = Instantiate(prefab, spawnPivot.position, Quaternion.identity, spawnPivot);
        _initialRot = _currentModel.transform.rotation;
        inspectCamera.fieldOfView = 45f;
        if (clueText != null) clueText.text = "";
    }

    public void ResetRotation()
    {
        if (_currentModel != null) _currentModel.transform.rotation = _initialRot;
        inspectCamera.fieldOfView = 45f;
    }

    public void ClearModel()
    {
        if (_currentModel != null) Destroy(_currentModel);
    }

    private void Update()
    {
        if (_currentModel == null) return;

        // Kéo chuột trái để xoay vật phẩm (dùng unscaledDeltaTime vì Time.timeScale = 0)
        if (Input.GetMouseButton(0))
        {
            float mx = Input.GetAxis("Mouse X") * rotateSpeed * Time.unscaledDeltaTime;
            float my = Input.GetAxis("Mouse Y") * rotateSpeed * Time.unscaledDeltaTime;
            _currentModel.transform.Rotate(Vector3.up, -mx, Space.World);
            _currentModel.transform.Rotate(inspectCamera.transform.right, my, Space.World);
        }

        // Lăn chuột để zoom
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            inspectCamera.fieldOfView = Mathf.Clamp(inspectCamera.fieldOfView - scroll * 20f, minFov, maxFov);
        }

        // Click vào điểm tương tác ẩn trên vật phẩm 3D thông qua RawImage
        if (previewRawImage != null && inspectCamera != null)
        {
            Canvas rootCanvas = previewRawImage.canvas;
            Camera uiCamera = (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? rootCanvas.worldCamera
                : null;

            if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(previewRawImage.rectTransform, Input.mousePosition, uiCamera))
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(previewRawImage.rectTransform, Input.mousePosition, uiCamera, out Vector2 localPt);
                Rect r = previewRawImage.rectTransform.rect;
                Vector2 uv = new Vector2((localPt.x - r.x) / r.width, (localPt.y - r.y) / r.height);

                Ray ray = inspectCamera.ViewportPointToRay(uv);
                if (Physics.Raycast(ray, out RaycastHit hit, 10f, hotspotLayer))
                {
                    var hotspot = hit.collider.GetComponent<InspectHotspot>();
                    if (hotspot != null && clueText != null)
                    {
                        clueText.text = hotspot.clueMessage;
                    }
                }
            }
        }
    }
}