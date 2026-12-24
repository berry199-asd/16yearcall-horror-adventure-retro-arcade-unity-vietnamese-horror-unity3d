using UnityEngine;

public class FlashlightToggle : MonoBehaviour
{
    [Header("Tham chiếu đèn pin")]
    [SerializeField] private Light flashlight;

    [Header("Cài đặt")]
    [SerializeField] private KeyCode toggleKey = KeyCode.F;
    [SerializeField] private bool startOn = true;

    private void Start()
    {
        if (flashlight == null)
        {
            flashlight = GetComponent<Light>();
        }

        if (flashlight != null)
        {
            flashlight.enabled = startOn;
        }
    }

    private void Update()
    {
        KeyCode activeKey = SettingsManager.Instance != null
            ? SettingsManager.Instance.GetKey("Flashlight", toggleKey)
            : toggleKey;

        if (Input.GetKeyDown(activeKey) && flashlight != null)
        {
            flashlight.enabled = !flashlight.enabled;
        }
    }
}