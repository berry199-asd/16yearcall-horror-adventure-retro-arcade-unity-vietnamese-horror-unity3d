using UnityEngine;
using UnityEngine.SceneManagement;

public class SecurityCamera : MonoBehaviour
{
    [Header("Xoay trái - phải")]
    [SerializeField] private Transform cameraHead;     // Phần đầu camera cần xoay
    [SerializeField] private float sweepAngle = 30f;   // Góc quét sang mỗi bên (độ)
    [SerializeField] private float sweepSpeed = 0.1f;  // Tốc độ quay
    [SerializeField] private float startPhase = 0f;    // Lệch pha để các camera không quay cùng lúc

    [Header("Phát hiện người chơi")]
    [SerializeField] private Transform sensorOrigin;   // Chính là đối tượng RedLight
    [SerializeField] private float detectRange = 9f;   // Nên nhỏ hơn hoặc bằng Range của Spot Light
    [SerializeField] private float detectAngle = 25f;  // Nửa góc của Spot Angle (ví dụ Spot Angle = 50 -> nhập 25)
    [SerializeField] private LayerMask obstacleMask;   // Chọn Default / tường để camera không nhìn xuyên tường
    [SerializeField] private string playerTag = "Player";

    [Header("Xử lý thua game")]
    [SerializeField] private GameObject gameOverUI;    // Kéo Panel Game Over vào (nếu có)
    [SerializeField] private bool reloadSceneIfNoUI = true;

    private float initialY;
    private float initialX;
    private float initialZ;
    private Transform player;
    private bool isCaught = false;
    [SerializeField] private bool isPowered = true;

    private void Start()
    {
        if (cameraHead == null) cameraHead = transform;
        if (sensorOrigin == null) sensorOrigin = cameraHead;

        Vector3 euler = cameraHead.localEulerAngles;
        initialX = euler.x;
        initialY = euler.y;
        initialZ = euler.z;

        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
            player = playerObj.transform;
    }

    private void Update()
    {
        if (isCaught || !isPowered) return;

        // 1. Xoay trái - phải mượt theo hàm Sin
        float offsetAngle = Mathf.Sin(Time.time * sweepSpeed + startPhase) * sweepAngle;
        cameraHead.localEulerAngles = new Vector3(initialX, initialY + offsetAngle, initialZ);

        // 2. Kiểm tra người chơi có lọt vào tia đỏ không
        CheckPlayerDetection();
    }

    private void CheckPlayerDetection()
    {
        if (player == null) return;

        // Lấy vị trí ngang ngực người chơi (tránh tia bắn vào chân)
        Vector3 targetPos = player.position + Vector3.up * 1.0f;
        Vector3 dirToPlayer = targetPos - sensorOrigin.position;
        float distance = dirToPlayer.magnitude;

        // Ngoài tầm chiếu
        if (distance > detectRange) return;

        // Ngoài góc hình nón của đèn đỏ
        float angleToPlayer = Vector3.Angle(sensorOrigin.forward, dirToPlayer.normalized);
        if (angleToPlayer > detectAngle) return;

        // Bắn Raycast kiểm tra xem có bị tường/vật cản che khuất không
        if (Physics.Raycast(sensorOrigin.position, dirToPlayer.normalized, out RaycastHit hit, detectRange, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.CompareTag(playerTag) || hit.transform.root.CompareTag(playerTag))
            {
                TriggerGameOver();
            }
        }
    }

    private void TriggerGameOver()
    {
        isCaught = true;
        Debug.Log("Bị camera phát hiện - THUA GAME!");

        if (gameOverUI != null)
        {
            gameOverUI.SetActive(true);
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (reloadSceneIfNoUI)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    // Vẽ vùng phát hiện trong Scene View để dễ căn chỉnh
    private void OnDrawGizmosSelected()
    {
        Transform origin = sensorOrigin != null ? sensorOrigin : transform;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(origin.position, detectRange);

        Vector3 leftDir = Quaternion.Euler(0, -detectAngle, 0) * origin.forward;
        Vector3 rightDir = Quaternion.Euler(0, detectAngle, 0) * origin.forward;
        Gizmos.DrawRay(origin.position, leftDir * detectRange);
        Gizmos.DrawRay(origin.position, rightDir * detectRange);

    }
    public void SetPower(bool on)
    {
        isPowered = on;
        if (sensorOrigin != null)
        {
            Light redLight = sensorOrigin.GetComponent<Light>();
            if (redLight != null) redLight.enabled = on;
        }
    }
}