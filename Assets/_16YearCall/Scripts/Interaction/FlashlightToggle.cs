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
        if (Input.GetKeyDown(toggleKey) && flashlight != null)
        {
            flashlight.enabled = !flashlight.enabled;
        }
    }
}