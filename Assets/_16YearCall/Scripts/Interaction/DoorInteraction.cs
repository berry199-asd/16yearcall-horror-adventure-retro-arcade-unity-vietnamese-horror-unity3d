using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class DoorInteraction : MonoBehaviour
{
    [Header("Cấu hình bản lề (Cửa đơn dùng 1, cửa đôi dùng cả 2)")]
    public Transform leftDoorPivot;
    public Transform rightDoorPivot;

    [Header("Cài đặt góc mở và tốc độ")]
    public float leftOpenAngle = -95f;
    public float rightOpenAngle = 95f;
    public float openSpeed = 5f;
    public bool isOpen = false;

    [Header("Lưu trạng thái (tùy chọn)")]
    public string doorId;

    [Header("Âm thanh cửa (3D SFX)")]
    public AudioSource doorAudioSource;
    public AudioMixerGroup sfxMixerGroup;
    public AudioClip[] doorSounds;
    [Range(0f, 1f)] public float soundVolume = 0.85f;
    public float minPitch = 0.92f;
    public float maxPitch = 1.08f;
    public float minHearDistance = 1.5f;
    public float maxHearDistance = 12f;

    private int _lastClipIndex = -1;

    private Quaternion _leftClosedRot;
    private Quaternion _leftOpenRot;
    private Quaternion _rightClosedRot;
    private Quaternion _rightOpenRot;
    private Coroutine _currentCoroutine;
    private bool _initialized;

    void Start()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        // Nếu quên kéo bản lề và đây là cửa đơn, tự lấy chính transform hiện tại
        if (leftDoorPivot == null && rightDoorPivot == null)
        {
            leftDoorPivot = transform;
        }

        if (leftDoorPivot != null)
        {
            _leftClosedRot = leftDoorPivot.localRotation;
            _leftOpenRot = _leftClosedRot * Quaternion.Euler(0f, 0f, leftOpenAngle);
        }

        if (rightDoorPivot != null)
        {
            _rightClosedRot = rightDoorPivot.localRotation;
            _rightOpenRot = _rightClosedRot * Quaternion.Euler(0f, 0f, rightOpenAngle);
        }
        if (doorAudioSource == null)
        {
            doorAudioSource = GetComponent<AudioSource>();
            if (doorAudioSource == null)
            {
                doorAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        doorAudioSource.playOnAwake = false;
        doorAudioSource.loop = false;
        doorAudioSource.spatialBlend = 1f; // 1 = âm thanh 3D hoàn toàn
        doorAudioSource.rolloffMode = AudioRolloffMode.Linear;
        doorAudioSource.minDistance = minHearDistance;
        doorAudioSource.maxDistance = maxHearDistance;

        if (sfxMixerGroup != null)
        {
            doorAudioSource.outputAudioMixerGroup = sfxMixerGroup;
        }
    }

    public void SetOpenInstant(bool open)
    {
        EnsureInitialized();
        if (_currentCoroutine != null)
        {
            StopCoroutine(_currentCoroutine);
            _currentCoroutine = null;
        }

        isOpen = open;
        if (leftDoorPivot != null) leftDoorPivot.localRotation = open ? _leftOpenRot : _leftClosedRot;
        if (rightDoorPivot != null) rightDoorPivot.localRotation = open ? _rightOpenRot : _rightClosedRot;
    }

    public void Interact()
    {
        SetDoorOpen(!isOpen);
    }

    public void Open()
    {
        if (!isOpen)
        {
            SetDoorOpen(true);
        }
    }

    public void Close()
    {
        if (isOpen)
        {
            SetDoorOpen(false);
        }
    }

    private void SetDoorOpen(bool targetState)
    {
        EnsureInitialized();
        isOpen = targetState;
        PlayDoorSound();

        if (_currentCoroutine != null)
        {
            StopCoroutine(_currentCoroutine);
        }
        _currentCoroutine = StartCoroutine(AnimateDoor(targetState));
    }

    private IEnumerator AnimateDoor(bool targetState)
    {
        Quaternion targetLeft = targetState ? _leftOpenRot : _leftClosedRot;
        Quaternion targetRight = targetState ? _rightOpenRot : _rightClosedRot;

        float elapsed = 0f;
        while (elapsed < 1.5f)
        {
            elapsed += Time.deltaTime;

            if (leftDoorPivot != null)
            {
                leftDoorPivot.localRotation = Quaternion.Lerp(
                    leftDoorPivot.localRotation,
                    targetLeft,
                    Time.deltaTime * openSpeed
                );
            }

            if (rightDoorPivot != null)
            {
                rightDoorPivot.localRotation = Quaternion.Lerp(
                    rightDoorPivot.localRotation,
                    targetRight,
                    Time.deltaTime * openSpeed
                );
            }

            yield return null;
        }

        if (leftDoorPivot != null) leftDoorPivot.localRotation = targetLeft;
        if (rightDoorPivot != null) rightDoorPivot.localRotation = targetRight;
        _currentCoroutine = null;
    }
    private void PlayDoorSound()
    {
        if (doorAudioSource == null || doorSounds == null || doorSounds.Length == 0)
            return;

        int index = Random.Range(0, doorSounds.Length);
        if (doorSounds.Length > 1 && index == _lastClipIndex)
        {
            index = (index + Random.Range(1, doorSounds.Length)) % doorSounds.Length;
        }
        _lastClipIndex = index;

        AudioClip clip = doorSounds[index];
        if (clip == null) return;

        doorAudioSource.Stop();
        doorAudioSource.clip = clip;
        doorAudioSource.volume = soundVolume;
        doorAudioSource.pitch = Random.Range(minPitch, maxPitch);
        doorAudioSource.Play();
    }
}