using UnityEngine;

public class MenuCameraSway : MonoBehaviour
{
    [Header("Chuyển động thở nhẹ của Camera")]
    [SerializeField] private float positionAmplitude = 0.02f;
    [SerializeField] private float rotationAmplitude = 0.35f;
    [SerializeField] private float speed = 0.4f;

    private Vector3 startLocalPos;
    private Quaternion startLocalRot;

    private void Start()
    {
        startLocalPos = transform.localPosition;
        startLocalRot = transform.localRotation;
    }

    private void Update()
    {
        float t = Time.unscaledTime * speed;

        Vector3 posOffset = new Vector3(
            Mathf.Sin(t * 0.7f) * positionAmplitude,
            Mathf.Sin(t) * positionAmplitude,
            0f
        );
        transform.localPosition = startLocalPos + posOffset;

        Vector3 rotOffset = new Vector3(
            Mathf.Cos(t * 0.8f) * rotationAmplitude,
            Mathf.Sin(t * 0.5f) * rotationAmplitude,
            0f
        );
        transform.localRotation = startLocalRot * Quaternion.Euler(rotOffset);
    }
}