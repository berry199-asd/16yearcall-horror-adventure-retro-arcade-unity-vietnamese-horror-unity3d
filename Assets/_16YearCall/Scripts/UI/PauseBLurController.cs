using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class PauseBlurController : MonoBehaviour
{
    [SerializeField] private Volume pauseBlurVolume; // URP Volume có Depth Of Field (Gaussian)
    [SerializeField] private Image dimOverlay;       // Image #080809, target alpha 0.6f
    [SerializeField] private float targetDimAlpha = 0.6f;
    [SerializeField] private float transitionDuration = 0.25f;

    private Coroutine routine;

    private void Awake()
    {
        ApplyWeight(0f);
    }

    public void SetBlurActive(bool active)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(AnimateBlur(active ? 1f : 0f));
    }

    private IEnumerator AnimateBlur(float targetWeight)
    {
        float startWeight = pauseBlurVolume != null ? pauseBlurVolume.weight : 0f;
        float elapsed = 0f;

        if (dimOverlay != null && targetWeight > 0f)
            dimOverlay.gameObject.SetActive(true);

        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float w = Mathf.Lerp(startWeight, targetWeight, Mathf.Clamp01(elapsed / transitionDuration));
            ApplyWeight(w);
            yield return null;
        }

        ApplyWeight(targetWeight);
        if (dimOverlay != null && targetWeight <= 0.001f)
            dimOverlay.gameObject.SetActive(false);

        routine = null;
    }

    private void ApplyWeight(float w)
    {
        if (pauseBlurVolume != null) pauseBlurVolume.weight = w;
        if (dimOverlay != null)
        {
            Color c = dimOverlay.color;
            c.a = targetDimAlpha * w;
            dimOverlay.color = c;
        }
    }
}