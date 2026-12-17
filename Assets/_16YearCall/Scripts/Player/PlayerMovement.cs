using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Tốc độ di chuyển")]
    public float walkSpeed = 2f;
    public float runSpeed = 4.5f;
    public float crouchSpeed = 1.2f;
    public float gravity = -19.82f;

    [Header("Xoay camera (góc nhìn thứ nhất)")]
    public Transform playerCamera;
    public float mouseSensitivity = 2f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    private CharacterController controller;
    private Vector3 velocity;
    private float xRotation = 0f;
    private bool isCrouching = false;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        if (animator == null)
            animator = GetComponent<Animator>();

        // Khóa và ẩn con trỏ chuột khi chơi
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        // --- 1. Xoay Camera theo chuột ---
        if (playerCamera != null)
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);

            playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }

        // --- 2. Di chuyển & Đi khom ---
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        if (Input.GetKeyDown(KeyCode.C))
        {
            isCrouching = !isCrouching;
        }

        Vector3 move = transform.right * x + transform.forward * z;
        bool isMoving = move.sqrMagnitude > 0.01f;
        bool isRunning = isMoving && !isCrouching && Input.GetKey(KeyCode.LeftShift);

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
}