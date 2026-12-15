using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Tốc độ di chuyển")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 6.5f;
    public float gravity = -19.62f;

    [Header("Xoay camera (Tùy chọn cho góc nhìn thứ 1)")]
    public Transform playerCamera;
    public float mouseSensitivity = 2.0f;

    private CharacterController controller;
    private Vector3 velocity;
    private float xRotation = 0f;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        // Khóa con trỏ chuột vào giữa màn hình khi chơi
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // 1. Xoay góc nhìn bằng chuột (nếu đã gán Camera)
        if (playerCamera != null)
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);

            playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }

        // 2. Kiểm tra chạm đất để reset trọng lực
        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        // 3. Nhận phím di chuyển (WASD / Mũi tên) và phím chạy (Left Shift)
        float moveX = Input.GetAxis("Horizontal");
        float moveZ = Input.GetAxis("Vertical");

        Vector3 move = transform.right * moveX + transform.forward * moveZ;
        float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;

        controller.Move(move * currentSpeed * Time.deltaTime);

        // 4. Áp dụng trọng lực để không bị bay lơ lửng
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
}