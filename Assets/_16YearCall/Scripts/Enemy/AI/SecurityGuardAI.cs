using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Audio;

[RequireComponent(typeof(NavMeshAgent))]
public class SecurityGuardAI : MonoBehaviour
{
    public enum PatrolMode { Loop, PingPong }
    private enum GuardState { Patrolling, Waiting, Caught }

    [Header("1. Đường đi tuần tra (riêng cho từng bảo vệ)")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private PatrolMode patrolMode = PatrolMode.Loop;
    [Tooltip("Index của WP bắt đầu lặp lại từ lượt 2 (0 = lặp từ đầu)")]
    [SerializeField] private int loopStartIndex = 0;
    [SerializeField] private float walkSpeed = 1.8f;
    [SerializeField] private float waitTimeAtWaypoint = 2.0f;
    [SerializeField] private float reachThreshold = 0.4f;

    [Header("2. Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string speedParam = "Speed";
    [SerializeField] private bool useAlertTrigger = false;
    [SerializeField] private string alertTriggerParam = "Alert";
    [SerializeField] private string lookAroundParam = "IsLookingAround";
    [SerializeField] private float lookAroundOnNoiseDuration = 2.5f;
    private float noiseLookTimer = 0f;

    [Header("3. Phát hiện bằng đèn pin (thị giác)")]
    [SerializeField] private Transform flashlightOrigin;     // Gốc tia sáng (mũi tên Z chiếu ra trước)
    [SerializeField] private Light flashlight;               // Spot Light của đèn pin
    [SerializeField] private Transform flashlightPivot;      // Tùy chọn: phần đèn/tay xoay khóa vào người chơi khi bị bắt
    [SerializeField] private float visionRange = 8.5f;       // Nên khớp với Range của Spot Light
    [SerializeField] private float visionAngle = 25f;        // Nửa góc Spot Angle
    [SerializeField] private float sightDetectDuration = 1.5f; // Thời gian rọi trúng liên tục để đầy 100%
    [SerializeField] private LayerMask detectionMask = ~0;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float playerTargetHeight = 0.8f;

    [Header("4. Phát hiện bằng tiếng động (thính giác)")]
    [SerializeField] private float hearingRange = 10f;         // Khoảng cách nghe tối đa
    [SerializeField] private float noiseThreshold = 0.6f;      // Mức ồn tối thiểu bị tính là "quá lớn"
    [SerializeField] private float noiseDetectDuration = 2.5f; // Thời gian gây ồn liên tục để đầy 100%
    [SerializeField] private float noiseMemoryDuration = 0.35f;// Độ trễ giữ trạng thái "liên tục" giữa 2 nhịp tiếng động
    [SerializeField] private bool pauseWhenHearingNoise = true;

    [Header("5. Vòng tròn độ phát hiện (UI)")]
    [SerializeField] private GameObject detectionMeterRoot;  // DetectionCanvas
    [SerializeField] private Image detectionFillImage;         // Fill_Ring (Filled - Radial 360)
    [SerializeField] private Color lowAlertColor = Color.yellow;
    [SerializeField] private Color highAlertColor = Color.red;
    [SerializeField] private float decayDelay = 0.8f;
    [SerializeField] private float decaySpeed = 0.35f;

    [Header("6. Bị bắt & Game Over")]
    [SerializeField] private float turnToPlayerSpeed = 8f;
    [SerializeField] private float gameOverDelay = 1.2f;       // Chờ bảo vệ quay lại chiếu đèn rồi mới Game Over
    [SerializeField] private GameObject gameOverUI;
    [SerializeField] private bool reloadSceneIfNoUI = true;

    [Header("7. Bắt ngay lập tức")]
    [SerializeField] private float contactCatchRadius = 0.65f; // Khoảng cách chạm người là thua
    [SerializeField] private float maxCatchHeightDiff = 1.8f;  // Tránh bắt nhầm nếu khác tầng
    [Header("8. Âm thanh phát hiện")]
    [SerializeField] private AudioMixerGroup alertMixerGroup;
    [SerializeField] private AudioClip detectedSound;
    [Range(0f, 1f)]
    [SerializeField] private float alertVolume = 1f;
    [SerializeField] private float delayBeforeReload = 1.2f;
    private AudioSource alertAudioSource;

    private NavMeshAgent agent;
    private Transform player;
    private GuardState state = GuardState.Patrolling;
    private int currentWaypointIndex = 0;
    private int patrolDirection = 1;
    private float waitTimer = 0f;

    private float detection = 0f;
    private float lastDetectTime = -10f;
    private float lastLoudNoiseTime = -10f;
    private bool gameOverTriggered = false;

    public bool IsAlerted => state == GuardState.Caught || detection > 0.05f || noiseLookTimer > 0f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (flashlightOrigin == null && flashlight != null) flashlightOrigin = flashlight.transform;
        alertAudioSource = gameObject.AddComponent<AudioSource>();
        alertAudioSource.playOnAwake = false;
        alertAudioSource.spatialBlend = 0f;
        if (alertMixerGroup != null)
            alertAudioSource.outputAudioMixerGroup = alertMixerGroup;
    }

    private void OnEnable()
    {
        NoiseSystem.OnNoiseEmitted += OnNoiseHeard;
    }

    private void OnDisable()
    {
        NoiseSystem.OnNoiseEmitted -= OnNoiseHeard;
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null) player = playerObj.transform;

        agent.speed = walkSpeed;
        UpdateDetectionUI();

        if (waypoints != null && waypoints.Length > 0 && agent.isOnNavMesh)
        {
            agent.SetDestination(waypoints[0].position);
        }
    }

    private void Update()
    {
        // 1. Va chạm trực tiếp vào người Security -> thua luôn
        if (player != null)
        {
            Vector3 delta = player.position - transform.position;
            float heightDiff = Mathf.Abs(delta.y);
            delta.y = 0f;

            if (heightDiff <= maxCatchHeightDiff && delta.sqrMagnitude <= contactCatchRadius * contactCatchRadius)
            {
                TriggerInstantGameOver();
                return;
            }
        }

        // 2. Bị đèn pin chiếu trúng -> thua luôn (bỏ thanh chờ)
        if (CanSeePlayer())
        {
            TriggerInstantGameOver();
            return;
        }

        bool isLookingAround = false;

        if (noiseLookTimer > 0f)
        {
            noiseLookTimer -= Time.deltaTime;
            if (pauseWhenHearingNoise && agent.isOnNavMesh)
                agent.isStopped = true;
            isLookingAround = true;
        }
        else
        {
            if (agent.isOnNavMesh)
                agent.isStopped = (state == GuardState.Waiting); // Dừng lại khi chờ WP
            UpdatePatrol();
            if (state == GuardState.Waiting)
                isLookingAround = true;
        }

        if (animator != null && !string.IsNullOrEmpty(lookAroundParam))
            animator.SetBool(lookAroundParam, isLookingAround);

        // 3. Cập nhật Animation theo tốc độ thực tế
        UpdateAnimation();
    }

    private void LateUpdate()
    {
        // Khóa chùm đèn pin thẳng vào người chơi ở LateUpdate để Animator không ghi đè
        if (state == GuardState.Caught && player != null)
        {
            Transform aimTarget = flashlightPivot != null ? flashlightPivot : flashlightOrigin;
            if (aimTarget != null)
            {
                Vector3 targetPos = player.position + Vector3.up * playerTargetHeight;
                Vector3 dir = targetPos - aimTarget.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(dir.normalized);
                    aimTarget.rotation = Quaternion.Slerp(aimTarget.rotation, lookRot, turnToPlayerSpeed * Time.deltaTime);
                }
            }
        }
    }

    private void UpdatePatrol()
    {
        if (waypoints == null || waypoints.Length == 0 || !agent.isOnNavMesh) return;

        if (state == GuardState.Patrolling)
        {
            Transform target = waypoints[currentWaypointIndex];
            if (target == null) return;

            float distToWP = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(target.position.x, 0f, target.position.z)
            );

            if (!agent.pathPending && agent.hasPath && agent.remainingDistance <= reachThreshold && distToWP <= reachThreshold + 0.5f)
            {
                state = GuardState.Waiting;
                waitTimer = waitTimeAtWaypoint;
            }
        }
        else if (state == GuardState.Waiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                AdvanceToNextWaypoint();
                state = GuardState.Patrolling;
            }
        }
    }
    private void AdvanceToNextWaypoint()
    {
        if (waypoints.Length <= 1) return;

        int safeLoopStart = Mathf.Clamp(loopStartIndex, 0, waypoints.Length - 1);

        if (patrolMode == PatrolMode.Loop)
        {
            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Length)
            {
                currentWaypointIndex = safeLoopStart; // Quay về đầu lượt 2 thay vì 0
            }
        }
        else // PingPong
        {
            int next = currentWaypointIndex + patrolDirection;
            if (next >= waypoints.Length)
            {
                patrolDirection = -1;
                next = Mathf.Max(safeLoopStart, waypoints.Length - 2);
            }
            else if (next < safeLoopStart)
            {
                patrolDirection = 1;
                next = Mathf.Min(safeLoopStart + 1, waypoints.Length - 1);
            }
            currentWaypointIndex = Mathf.Clamp(next, safeLoopStart, waypoints.Length - 1);
        }

        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(waypoints[currentWaypointIndex].position);
            Debug.Log($"[Guard] Đi tới WP[{currentWaypointIndex}]: {waypoints[currentWaypointIndex].name}");
        }
    }

    private bool CanSeePlayer()
    {
        if (player == null || flashlightOrigin == null) return false;

        Vector3 targetPos = player.position + Vector3.up * playerTargetHeight;
        Vector3 dirToPlayer = targetPos - flashlightOrigin.position;
        float distance = dirToPlayer.magnitude;

        if (distance > visionRange) return false;

        Vector3 dirNorm = dirToPlayer / Mathf.Max(distance, 0.0001f);
        float angle = Vector3.Angle(flashlightOrigin.forward, dirNorm);
        if (angle > visionAngle) return false;

        RaycastHit[] hits = Physics.RaycastAll(
            flashlightOrigin.position, dirNorm, distance + 0.1f, detectionMask, QueryTriggerInteraction.Ignore);

        if (hits.Length == 0) return false;

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            // Bỏ qua collider của chính bảo vệ
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            return hit.transform.CompareTag(playerTag) || hit.transform.root.CompareTag(playerTag);
        }

        return false;
    }

    private void OnNoiseHeard(Vector3 noisePos, float noiseRadius, float loudness)
    {
        if (state == GuardState.Caught) return;
        if (loudness < noiseThreshold) return;

        float dist = Vector3.Distance(transform.position, noisePos);
        if (dist <= hearingRange && dist <= noiseRadius)
        {
            noiseLookTimer = lookAroundOnNoiseDuration;
            lastLoudNoiseTime = Time.time;
        }
    }

    private void EnterCaughtState()
    {
        state = GuardState.Caught;
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (flashlight != null) flashlight.color = Color.red;

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(speedParam)) animator.SetFloat(speedParam, 0f);
            if (useAlertTrigger && !string.IsNullOrEmpty(alertTriggerParam)) animator.SetTrigger(alertTriggerParam);
        }

        UpdateDetectionUI();
        StartCoroutine(CaughtRoutine());
    }

    private void RotateBodyTowardPlayer()
    {
        if (player == null) return;

        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnToPlayerSpeed * Time.deltaTime);
        }
    }

    private IEnumerator CaughtRoutine()
    {
        yield return new WaitForSeconds(gameOverDelay);
        TriggerGameOver();
    }

    private void TriggerGameOver()
    {
        if (gameOverTriggered) return;
        gameOverTriggered = true;

        if (SaveSystem.Instance != null) SaveSystem.Instance.RegisterDeath();
        if (UIStackManager.Instance != null) UIStackManager.Instance.IsGameplayBlocked = true;

        Debug.Log($"Bị {gameObject.name} phát hiện - THUA GAME!");

        if (gameOverUI != null)
        {
            gameOverUI.SetActive(true);
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (reloadSceneIfNoUI)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void UpdateDetectionUI()
    {
        if (detectionMeterRoot != null)
        {
            detectionMeterRoot.SetActive(detection > 0.005f || state == GuardState.Caught);
        }

        if (detectionFillImage != null)
        {
            detectionFillImage.fillAmount = detection;
            detectionFillImage.color = Color.Lerp(lowAlertColor, highAlertColor, detection);
        }
    }

    private void UpdateAnimation()
    {
        if (animator == null || string.IsNullOrEmpty(speedParam)) return;
        float currentSpeed = agent.isOnNavMesh && !agent.isStopped ? agent.velocity.magnitude : 0f;
        animator.SetFloat(speedParam, currentSpeed);
    }

    // Vẽ đường đi tuần và vùng phát hiện trong Scene View
    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawSphere(waypoints[i].position, 0.25f);

            int nextIndex = i + 1;
            if (nextIndex < waypoints.Length && waypoints[nextIndex] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[nextIndex].position);
            }
            else if (patrolMode == PatrolMode.Loop && waypoints.Length > 1 && waypoints[Mathf.Clamp(loopStartIndex, 0, waypoints.Length - 1)] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[Mathf.Clamp(loopStartIndex, 0, waypoints.Length - 1)].position);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Phạm vi nghe tiếng động
        Gizmos.color = new Color(1f, 0.8f, 0f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, hearingRange);

        // Hình nón tầm nhìn đèn pin
        Transform origin = flashlightOrigin != null ? flashlightOrigin : transform;
        Gizmos.color = Color.red;
        Vector3 leftDir = Quaternion.Euler(0f, -visionAngle, 0f) * origin.forward;
        Vector3 rightDir = Quaternion.Euler(0f, visionAngle, 0f) * origin.forward;
        Gizmos.DrawRay(origin.position, leftDir * visionRange);
        Gizmos.DrawRay(origin.position, rightDir * visionRange);
    }

    private void TriggerInstantGameOver()
    {
        if (state == GuardState.Caught || gameOverTriggered) return;

        state = GuardState.Caught;
        detection = 1f;
        UpdateDetectionUI();

        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (flashlight != null) flashlight.color = Color.red;
        if (animator != null && !string.IsNullOrEmpty(speedParam))
            animator.SetFloat(speedParam, 0f);

        StartCoroutine(PlaySoundThenGameOver());
    }

    private IEnumerator PlaySoundThenGameOver()
    {
        if (detectedSound != null && alertAudioSource != null)
        {
            alertAudioSource.PlayOneShot(detectedSound, alertVolume);
            yield return new WaitForSecondsRealtime(delayBeforeReload);
        }
        TriggerGameOver();
    }
}
    