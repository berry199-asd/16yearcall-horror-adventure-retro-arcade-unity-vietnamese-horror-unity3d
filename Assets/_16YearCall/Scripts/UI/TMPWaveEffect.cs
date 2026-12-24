using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class TMPWaveEffect : MonoBehaviour
{
    [Header("Sóng nhẹ (theo thời gian thực)")]
    [SerializeField] private float waveAmplitude = 1.6f;
    [SerializeField] private float waveFrequency = 1.8f;
    [SerializeField] private float characterOffset = 0.35f;

    [Header("Rung nhẹ thoáng qua (tùy chọn cho tên game)")]
    [SerializeField] private bool enableMicroJitter = false;
    [SerializeField] private float jitterInterval = 4.5f;
    [SerializeField] private float jitterDuration = 0.14f;
    [SerializeField] private float jitterStrength = 1.5f;

    private TMP_Text tmpText;
    private float nextJitterTime;

    private void Awake()
    {
        tmpText = GetComponent<TMP_Text>();
        nextJitterTime = Time.unscaledTime + jitterInterval;
    }

    private void Update()
    {
        tmpText.ForceMeshUpdate();
        TMP_TextInfo textInfo = tmpText.textInfo;

        bool jitterNow = false;
        if (enableMicroJitter)
        {
            float now = Time.unscaledTime;
            if (now >= nextJitterTime && now <= nextJitterTime + jitterDuration)
                jitterNow = true;
            else if (now > nextJitterTime + jitterDuration)
                nextJitterTime = now + Random.Range(jitterInterval * 0.7f, jitterInterval * 1.4f);
        }

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            int matIndex = charInfo.materialReferenceIndex;
            int vertIndex = charInfo.vertexIndex;
            Vector3[] verts = textInfo.meshInfo[matIndex].vertices;

            float waveY = Mathf.Sin(Time.unscaledTime * waveFrequency + i * characterOffset) * waveAmplitude;
            Vector3 offset = new Vector3(0f, waveY, 0f);

            if (jitterNow)
            {
                offset.x += Random.Range(-jitterStrength, jitterStrength);
                offset.y += Random.Range(-jitterStrength, jitterStrength);
            }

            verts[vertIndex + 0] += offset;
            verts[vertIndex + 1] += offset;
            verts[vertIndex + 2] += offset;
            verts[vertIndex + 3] += offset;
        }

        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            TMP_MeshInfo meshInfo = textInfo.meshInfo[i];
            meshInfo.mesh.vertices = meshInfo.vertices;
            tmpText.UpdateGeometry(meshInfo.mesh, i);
        }
    }
}