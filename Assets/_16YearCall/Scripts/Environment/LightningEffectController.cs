using System.Collections;
using UnityEngine;

public class LightningEffectController : MonoBehaviour
{
    [Header("1. Đèn & Phông nền (Backdrop để trống nếu chưa dùng)")]
    [SerializeField] private Light[] lightningLights;
    [SerializeField] private Renderer[] backdropRenderers;
    [SerializeField] private Color normalBackdropColor = new Color(0.22f, 0.27f, 0.33f, 1f);
    [SerializeField] private Color flashBackdropColor = new Color(0.85f, 0.93f, 1f, 1f);
    [SerializeField] private string colorProperty = "_BaseColor";

    [Header("2. Hình tia sét (Để trống nếu chưa dùng)")]
    [SerializeField] private GameObject[] lightningBoltVisuals;

    [Header("3. Âm thanh sấm")]
    [SerializeField] private AudioSource thunderSource;
    [SerializeField] private AudioClip[] closeThunderClips;   // Kéo Thunder_Strike_01, Thunder_Heavy_01
    [SerializeField] private AudioClip[] distantThunderClips; // Kéo Thunder_Distant_01, Thunder_Rumble_01

    [Header("4. Thông số sét")]
    [SerializeField] private float closePeakIntensity = 5f;
    [SerializeField] private float distantPeakIntensity = 2.2f;
    [SerializeField] private Vector2 waitBetweenStorms = new Vector2(8f, 22f);

    private MaterialPropertyBlock _propBlock;

    private void Awake()
    {
        _propBlock = new MaterialPropertyBlock();
        ApplyVisual(0f, normalBackdropColor, false);
    }

    private void Start()
    {
        StartCoroutine(StormRoutine());
    }

    private IEnumerator StormRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(waitBetweenStorms.x, waitBetweenStorms.y));

            bool isCloseStrike = Random.value > 0.55f; // 45% sét gần, 55% sét xa
            float peak = isCloseStrike ? closePeakIntensity : distantPeakIntensity;
            int flashCount = isCloseStrike ? Random.Range(2, 4) : Random.Range(1, 3);

            // Chớp sáng nhiều nhịp
            for (int i = 0; i < flashCount; i++)
            {
                float currentPeak = peak * Random.Range(0.8f, 1.15f);
                ApplyVisual(currentPeak, flashBackdropColor, isCloseStrike);

                yield return new WaitForSeconds(Random.Range(0.04f, 0.09f));

                // Tắt mờ dần nhanh (fade out) cho tự nhiên
                float fadeTime = 0.12f;
                float elapsed = 0f;
                while (elapsed < fadeTime)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / fadeTime;
                    float intensity = Mathf.Lerp(currentPeak, 0f, t);
                    Color col = Color.Lerp(flashBackdropColor, normalBackdropColor, t);
                    ApplyVisual(intensity, col, false);
                    yield return null;
                }

                ApplyVisual(0f, normalBackdropColor, false);

                if (i < flashCount - 1)
                    yield return new WaitForSeconds(Random.Range(0.05f, 0.12f));
            }

            // Độ trễ âm thanh tùy theo sét gần hay xa
            float delay = isCloseStrike ? Random.Range(0.1f, 0.5f) : Random.Range(1.2f, 2.5f);
            yield return new WaitForSeconds(delay);

            PlayThunder(isCloseStrike);
        }
    }

    private void PlayThunder(bool isClose)
    {
        if (thunderSource == null) return;

        AudioClip[] pool = isClose ? closeThunderClips : distantThunderClips;
        if (pool == null || pool.Length == 0) return;

        AudioClip clip = pool[Random.Range(0, pool.Length)];
        if (clip == null) return;

        thunderSource.pitch = Random.Range(0.94f, 1.06f);
        thunderSource.PlayOneShot(clip, isClose ? 1f : 0.7f);
    }

    private void ApplyVisual(float intensity, Color backdropColor, bool showBolt)
    {
        if (lightningLights != null)
        {
            foreach (var l in lightningLights)
                if (l != null) l.intensity = intensity;
        }

        if (backdropRenderers != null)
        {
            foreach (var r in backdropRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(colorProperty, backdropColor);
                r.SetPropertyBlock(_propBlock);
            }
        }

        if (lightningBoltVisuals != null)
        {
            foreach (var bolt in lightningBoltVisuals)
                if (bolt != null) bolt.SetActive(showBolt);
        }
    }
}