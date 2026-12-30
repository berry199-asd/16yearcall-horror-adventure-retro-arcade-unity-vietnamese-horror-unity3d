using UnityEngine;
using UnityEngine.Audio;

public class PowerBreakerInteract : MonoBehaviour
{
    [Header("Trạng thái")]
    public bool isPowerOn = true;
    public bool oneTimeOnly = true;

    [Header("Tự quét toàn bộ đèn & camera trong màn")]
    public bool autoFindInScene = true;
    public Light[] lightsToTurnOff;
    public SecurityCamera[] camerasToTurnOff;

    [Header("Đèn KHÔNG được tắt (kéo đèn pin, đèn dầu vào đây)")]
    public Light[] excludedLights;

    [Header("Âm thanh gạt cầu dao (tùy chọn)")]
    public AudioSource audioSource;
    public AudioMixerGroup sfxMixerGroup;
    public AudioClip switchClip;

    [Header("Phát tiếng động cho bảo vệ nghe (tùy chọn)")]
    public bool emitNoiseOnSwitch = true;
    public float noiseRadius = 18f;
    [Header("Chọn cái cần tắt/bật")]
    public bool controlLights = true;
    public bool controlCameras = true;

    [Header("Hiệu ứng gạt cần CB vật lý")]
    public Transform[] levers;       // Kéo Cylinder.002 (hoặc cả 4 cần) vào đây
    public float flipAngle = 55f;    // Góc gạt xuống (nếu bị gạt ngược lên thì đổi thành -55)
    public float flipSpeed = 12f;    // Tốc độ gạt

    private Transform[] leverPivots;
    private Quaternion[] onRots;
    private Quaternion[] offRots;

    private void Start()
    {
        SetupLeverPivots();
    }

    private void SetupLeverPivots()
    {
        if (levers == null || levers.Length == 0) return;

        leverPivots = new Transform[levers.Length];
        onRots = new Quaternion[levers.Length];
        offRots = new Quaternion[levers.Length];

        for (int i = 0; i < levers.Length; i++)
        {
            Transform lv = levers[i];
            if (lv == null) continue;

            // Tự tìm điểm giữa của cần gạt để đặt khớp xoay đúng chỗ
            Renderer rend = lv.GetComponent<Renderer>();
            Vector3 pivotPos = rend != null ? rend.bounds.center : lv.position;

            // Trục ngang của tủ (luôn nằm ngang, không phụ thuộc góc xoay tủ)
            Vector3 hingeAxis = Vector3.right;
            if (lv.parent != null)
                hingeAxis = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            if (hingeAxis.sqrMagnitude < 0.01f) hingeAxis = Vector3.right;

            GameObject pivotObj = new GameObject($"{lv.name}_Pivot");
            pivotObj.transform.SetParent(lv.parent, true);
            pivotObj.transform.position = pivotPos;
            pivotObj.transform.rotation = Quaternion.identity;

            lv.SetParent(pivotObj.transform, true);

            leverPivots[i] = pivotObj.transform;
            onRots[i] = pivotObj.transform.rotation;
            offRots[i] = Quaternion.AngleAxis(flipAngle, hingeAxis) * onRots[i];
        }
    }

    private void Update()
    {
        if (leverPivots == null) return;

        for (int i = 0; i < leverPivots.Length; i++)
        {
            if (leverPivots[i] == null) continue;
            Quaternion target = isPowerOn ? onRots[i] : offRots[i];
            leverPivots[i].rotation = Quaternion.Slerp(leverPivots[i].rotation, target, Time.deltaTime * flipSpeed);
        }
    }

    public string GetPromptText()
    {
        if (oneTimeOnly && !isPowerOn) return "Cầu dao đã ngắt";
        return isPowerOn ? "Tắt cầu dao điện" : "Bật cầu dao điện";
    }
    
    public void Interact()
    {
        if (oneTimeOnly && !isPowerOn) return;

        isPowerOn = !isPowerOn;

        // 1. Tắt/bật toàn bộ đèn phòng
        Light[] targetLights = autoFindInScene
            ? FindObjectsByType<Light>()
            : lightsToTurnOff;
        if (controlLights && targetLights != null)
        {
            foreach (Light l in targetLights)
            {
                if (l == null || l.type == LightType.Directional) continue;
                if (IsExcluded(l)) continue;
                l.enabled = isPowerOn;
            }
        }

        // 2. Tắt/bật toàn bộ Camera an ninh
        SecurityCamera[] targetCams = autoFindInScene
            ? FindObjectsByType<SecurityCamera>()
            : camerasToTurnOff;
        if (controlCameras && targetCams != null)
        {
            foreach (SecurityCamera cam in targetCams)
            {
                if (cam != null) cam.SetPower(isPowerOn);
            }
        }
        Debug.Log($"[CẦU DAO] Đã bấm! Đèn tắt: {targetLights.Length}, Camera tắt: {targetCams.Length}");

        // 3. Phát tiếng gạt cầu dao (nếu có gắn file)
        if (switchClip != null)
        {
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            if (sfxMixerGroup != null) audioSource.outputAudioMixerGroup = sfxMixerGroup;
            audioSource.spatialBlend = 1f;
            audioSource.PlayOneShot(switchClip);
        }

        // 4. Báo tiếng động cho bảo vệ
        if (emitNoiseOnSwitch)
        {
            NoiseSystem.EmitNoise(transform.position, noiseRadius, 1f);
        }
    }

    private bool IsExcluded(Light l)
    {
        if (excludedLights == null) return false;
        foreach (Light ex in excludedLights)
        {
            if (ex == l) return true;
        }
        return false;
    }
}