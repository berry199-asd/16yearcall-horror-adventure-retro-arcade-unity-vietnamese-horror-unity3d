using UnityEngine;
using UnityEngine.UI;

public class Inspect3DScreen : MonoBehaviour, IUIScreen
{
    [SerializeField] private GameObject rootObject;
    [SerializeField] private GameObject firstSelected;
    [SerializeField] private Inspect3DController controller;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button closeButton;

    public GameObject RootObject => rootObject != null ? rootObject : gameObject;
    public GameObject FirstSelected => firstSelected != null ? firstSelected : (closeButton != null ? closeButton.gameObject : null);

    private GameObject _pendingPrefab;

    private void Awake()
    {
        if (resetButton != null && controller != null) resetButton.onClick.AddListener(controller.ResetRotation);
        if (closeButton != null) closeButton.onClick.AddListener(RequestClose);
    }

    public void OpenInspect(GameObject prefab)
    {
        _pendingPrefab = prefab;
        if (UIStackManager.Instance != null)
            UIStackManager.Instance.PushScreen(this);
        else
        {
            RootObject.SetActive(true);
            OnOpen();
        }
    }

    public void OnOpen()
    {
        if (controller != null) controller.ShowModel(_pendingPrefab);
    }

    public void OnClose()
    {
        if (controller != null) controller.ClearModel();
        _pendingPrefab = null;
    }

    public void RequestClose()
    {
        if (UIStackManager.Instance != null)
            UIStackManager.Instance.PopScreen();
        else
        {
            OnClose();
            RootObject.SetActive(false);
        }
    }
}
