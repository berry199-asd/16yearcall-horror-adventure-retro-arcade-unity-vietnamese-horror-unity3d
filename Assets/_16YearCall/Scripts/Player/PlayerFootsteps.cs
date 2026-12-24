using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerFootsteps : MonoBehaviour
{
    [Header("Âm thanh bước chân (file dài/loop)")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip footstepLoopClip; // Chọn 1 file BuocChan1/2/3

    [Header("Tốc độ phát (Pitch) & Âm lượng")]
    [SerializeField] private float walkPitch = 1.0f;
    [SerializeField] private float runPitch = 1.45f;
    [SerializeField] private float crouchPitch = 0.75f;

    [SerializeField][Range(0f, 1f)] private float walkVolume = 0.65f;
    [SerializeField][Range(0f, 1f)] private float runVolume = 1.0f;
    [SerializeField][Range(0f, 1f)] private float crouchVolume = 0.35f;

    private CharacterController controller;
    private PlayerMovement movement;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<PlayerMovement>();
        if (footstepSource == null) footstepSource = GetComponent<AudioSource>();

        if (footstepSource != null)
        {
            footstepSource.loop = true;
            footstepSource.playOnAwake = false;
            if (footstepLoopClip != null) footstepSource.clip = footstepLoopClip;
        }
    }

    private void Update()
    {
        if (footstepSource == null || footstepSource.clip == null) return;

        if (movement.IsMoving && controller.isGrounded)
        {
            bool isCrouching = movement.IsCrouching;
            bool isRunning = movement.IsRunning;

            footstepSource.pitch = isCrouching ? crouchPitch : (isRunning ? runPitch : walkPitch);
            footstepSource.volume = isCrouching ? crouchVolume : (isRunning ? runVolume : walkVolume);

            if (!footstepSource.isPlaying)
                footstepSource.Play();
        }
        else
        {
            if (footstepSource.isPlaying)
                footstepSource.Stop();
        }
    }
}