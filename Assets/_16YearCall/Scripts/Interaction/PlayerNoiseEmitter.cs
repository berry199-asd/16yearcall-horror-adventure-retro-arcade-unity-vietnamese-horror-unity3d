using UnityEngine;

public class PlayerNoiseEmitter : MonoBehaviour
{
    [Header("Phím điều khiển (Legacy Input Manager)")]
    [SerializeField] private KeyCode runKey = KeyCode.LeftShift;
    [SerializeField] private KeyCode testLoudNoiseKey = KeyCode.V; // Phím test tiếng ồn liên tục

    [Header("Thông số tiếng ồn")]
    [SerializeField] private float minMoveSpeed = 0.2f;
    [SerializeField] private float walkNoiseRadius = 4f;
    [SerializeField] private float walkLoudness = 0.3f;
    [SerializeField] private float runNoiseRadius = 10f;
    [SerializeField] private float runLoudness = 1.0f;
    [SerializeField] private float emitInterval = 0.15f;

    private Vector3 lastPosition;
    private float emitTimer;

    private void Start()
    {
        lastPosition = transform.position;
    }

    private void Update()
    {
        if (Time.deltaTime <= 0.0001f) return;

        Vector3 delta = transform.position - lastPosition;
        delta.y = 0f;
        float speed = delta.magnitude / Time.deltaTime;
        lastPosition = transform.position;

        emitTimer -= Time.deltaTime;
        if (emitTimer > 0f) return;

        KeyCode activeRunKey = SettingsManager.Instance != null
            ? SettingsManager.Instance.GetKey("Run", runKey)
            : runKey;

        bool isMoving = speed > minMoveSpeed;
        bool isRunning = isMoving && Input.GetKey(activeRunKey);
        bool isTestingNoise = Input.GetKey(testLoudNoiseKey);

        if (isTestingNoise || isRunning)
        {
            NoiseSystem.EmitNoise(transform.position, runNoiseRadius, runLoudness);
            emitTimer = emitInterval;
        }
        else if (isMoving)
        {
            NoiseSystem.EmitNoise(transform.position, walkNoiseRadius, walkLoudness);
            emitTimer = emitInterval;
        }
    }
}