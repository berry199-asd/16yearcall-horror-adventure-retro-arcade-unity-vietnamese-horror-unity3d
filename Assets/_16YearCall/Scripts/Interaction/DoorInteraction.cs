using System.Collections;
using UnityEngine;

public class DoorInteraction : MonoBehaviour
{
    [Header("Cài đặt góc mở và tốc độ")]
    public float openAngle = 90f;
    public float openSpeed = 5f;
    public bool isOpen = false;

    [Header("Khoảng cách tương tác")]
    public float interactDistance = 2.5f;
    public KeyCode interactKey = KeyCode.E;

    private Quaternion _closedRotation;
    private Quaternion _openRotation;
    private Coroutine _currentCoroutine;
    private Transform _player;

    void Start()
    {
        // Dùng localRotation để cửa xoay đúng trục bản lề dù đặt trong nhóm Environment
        _closedRotation = transform.localRotation;
        _openRotation = Quaternion.Euler(transform.localEulerAngles + new Vector3(0f, 0f, openAngle));

        // Tự động tìm nhân vật theo Tag "Player"
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            _player = playerObj.transform;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(interactKey) && IsPlayerNearby())
        {
            if (_currentCoroutine != null)
            {
                StopCoroutine(_currentCoroutine);
            }
            _currentCoroutine = StartCoroutine(ToggleDoor());
        }
    }

    private bool IsPlayerNearby()
    {
        if (_player == null) return false;
        return Vector3.Distance(transform.position, _player.position) <= interactDistance;
    }

    private IEnumerator ToggleDoor()
    {
        Quaternion targetRotation = isOpen ? _closedRotation : _openRotation;
        isOpen = !isOpen;

        while (Quaternion.Angle(transform.localRotation, targetRotation) > 0.01f)
        {
            transform.localRotation = Quaternion.Lerp(
                transform.localRotation,
                targetRotation,
                Time.deltaTime * openSpeed
            );
            yield return null;
        }

        transform.localRotation = targetRotation;
    }
}