using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Tốc độ di chuyển")]
    public float walkSpeed = 2f;
    public float runSpeed = 4.5f;
    public float crouchSpeed = 1.2f;
    public float gravity = -19.82f;

    [Header("Cúi người (Crouch)")]
    public float crouchHeight = 1.0f;
    public float crouchCameraY = 0.95f;
    public float crouchTransitionSpeed = 10f;

    [Header("Xoay camera (góc nhìn thứ nhất)")]
    public Transform playerCamera;
    public float mouseSensitivity = 2f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    private CharacterController controller;
    private Vector3 velocity;
    private float xRotation = 0f;
    private bool isCrouching = false;
    public bool IsCrouching => isCrouching;
    public bool IsMoving { get; private set; }
    public bool IsRunning { get; private set; }

    private float standingHeight;
    private Vector3 standingCenter;
    private float standingCameraY;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        if (animator == null)
            animator = GetComponent<Animator>();

        if (controller != null)
        {
            standingHeight = controller.height;
            standingCenter = controller.center;
        }

        if (playerCamera != null)
        {
            standingCameraY = playerCamera.localPosition.y;
        }

        // Khóa và ẩn con trỏ chuột khi chơi
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        var settings = SettingsManager.Instance;
        float sensitivity = settings != null ? settings.SavedConfig.mouseSensitivity : mouseSensitivity;
        bool invertY = settings != null && settings.SavedConfig.invertY;
        bool crouchIsToggle = settings == null || settings.SavedConfig.crouchIsToggle;
        KeyCode crouchKey = settings != null ? settings.GetKey("Crouch", KeyCode.C) : KeyCode.C;
        KeyCode runKey = settings != null ? settings.GetKey("Run", KeyCode.LeftShift) : KeyCode.LeftShift;

        // --- 1. Xoay Camera theo chuột ---
        if (playerCamera != null)
        {
            float mouseX = Input.GetAxis("Mouse X") * sensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * sensitivity * (invertY ? -1f : 1f);

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);

            playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }

        // --- 2. Di chuyển & Đi khom ---
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        if (crouchIsToggle)
        {
            if (Input.GetKeyDown(crouchKey))
                isCrouching = !isCrouching;
        }
        else
        {
            isCrouching = Input.GetKey(crouchKey);
        }

        UpdateCrouchDimensions();

        Vector3 move = transform.right * x + transform.forward * z;
        bool isMoving = move.sqrMagnitude > 0.01f;
        bool isRunning = isMoving && !isCrouching && Input.GetKey(runKey);
        IsMoving = isMoving;
        IsRunning = isRunning;

        float currentSpeed = 0f;
        if (isMoving)
        {
            if (isCrouching) currentSpeed = crouchSpeed;
            else if (isRunning) currentSpeed = runSpeed;
            else currentSpeed = walkSpeed;
        }

        controller.Move(move.normalized * currentSpeed * Time.deltaTime);

        // --- 3. Cập nhật Animation ---
        if (animator != null)
        {
            animator.SetFloat("Speed", currentSpeed, 0.1f, Time.deltaTime);
            animator.SetBool("IsCrouching", isCrouching);

            if (isRunning && Input.GetKeyDown(KeyCode.Q))
            {
                animator.SetTrigger("LookBehind");
            }
        }

        // --- 4. Trọng lực ---
        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    private void UpdateCrouchDimensions()
    {
        if (controller != null)
        {
            float targetHeight = isCrouching ? crouchHeight : standingHeight;
            float heightDelta = standingHeight - targetHeight;
            // Giữ đáy CharacterController cố định trên mặt đất khi thay đổi chiều cao
            Vector3 targetCenter = isCrouching
                ? new Vector3(standingCenter.x, standingCenter.y - heightDelta * 0.5f, standingCenter.z)
                : standingCenter;

            controller.height = Mathf.Lerp(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
            controller.center = Vector3.Lerp(controller.center, targetCenter, crouchTransitionSpeed * Time.deltaTime);
        }

        if (playerCamera != null)
        {
            float targetCamY = isCrouching ? crouchCameraY : standingCameraY;
            Vector3 camPos = playerCamera.localPosition;
            camPos.y = Mathf.Lerp(camPos.y, targetCamY, crouchTransitionSpeed * Time.deltaTime);
            playerCamera.localPosition = camPos;
        }
    }
}