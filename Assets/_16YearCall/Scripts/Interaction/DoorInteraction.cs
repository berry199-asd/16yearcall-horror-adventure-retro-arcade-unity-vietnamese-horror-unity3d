using System.Collections;
using UnityEngine;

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
        isOpen = targetState;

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
}