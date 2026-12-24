using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;
using UnityEngine.Video;

public class IntroCutsceneController : MonoBehaviour
{
    [Header("UI & Skip")]
    [SerializeField] private GameObject cutsceneRoot;
    [SerializeField] private Button skipButton;

    [Header("Nguồn phát Cutscene (chọn 1 nếu có, không có sẽ tự kết thúc theo duration)")]
    [SerializeField] private PlayableDirector timelineDirector;
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private float fallbackDuration = 5f;

    private bool _isPlaying;
    private float _elapsed;
    private Action _onCompleted;

    private void Awake()
    {
        if (skipButton != null)
            skipButton.onClick.AddListener(Skip);
        if (cutsceneRoot != null)
            cutsceneRoot.SetActive(false);
    }

    public void PlayIntro(Action onCompleted = null)
    {
        _onCompleted = onCompleted;
        _isPlaying = true;
        _elapsed = 0f;

        if (cutsceneRoot != null) cutsceneRoot.SetActive(true);

        if (UIStackManager.Instance != null)
            UIStackManager.Instance.IsGameplayBlocked = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (EventSystem.current != null && skipButton != null)
            EventSystem.current.SetSelectedGameObject(skipButton.gameObject);

        if (timelineDirector != null)
        {
            timelineDirector.stopped += OnDirectorStopped;
            timelineDirector.Play();
        }
        else if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;
            videoPlayer.Play();
        }
    }

    private void Update()
    {
        if (!_isPlaying) return;

        if (timelineDirector == null && videoPlayer == null)
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= fallbackDuration)
                FinishIntro();
        }
    }

    public void Skip()
    {
        if (!_isPlaying) return;
        FinishIntro();
    }

    private void OnDirectorStopped(PlayableDirector director) => FinishIntro();
    private void OnVideoFinished(VideoPlayer vp) => FinishIntro();

    private void FinishIntro()
    {
        if (!_isPlaying) return;
        _isPlaying = false;

        if (timelineDirector != null)
        {
            timelineDirector.stopped -= OnDirectorStopped;
            timelineDirector.Stop();
        }
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.Stop();
        }

        if (cutsceneRoot != null) cutsceneRoot.SetActive(false);

        if (UIStackManager.Instance != null)
            UIStackManager.Instance.IsGameplayBlocked = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _onCompleted?.Invoke();
        _onCompleted = null;
    }
}
