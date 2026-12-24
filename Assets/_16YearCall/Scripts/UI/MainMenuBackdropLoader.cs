using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuBackdropLoader : MonoBehaviour
{
    private const string LastChapterKey = "LastPlayedChapter";

    [Header("Cấu hình Scene nền theo chương (index 0 = Ch1, 1 = Ch2...)")]
    [SerializeField]
    private string[] chapterBackdropScenes =
    {
        "MenuBG_Ch1",
        "MenuBG_Ch2",
        "MenuBG_Ch3",
        "MenuBG_Ch4"
    };

    private string currentLoadedBgScene;
    private Coroutine loadRoutine;

    private void Start()
    {
        // Đảm bảo mở khóa chuột khi từ Gameplay quay về Main Menu
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        int chapter = PlayerPrefs.GetInt(LastChapterKey, 1);
        if (SaveSystem.Instance != null && SaveSystem.Instance.TryLoadForMenu(out SaveData saveData, out _))
        {
            chapter = saveData.chapterIndex;
        }
        LoadBackdropForChapter(chapter);
    }

    public void LoadBackdropForChapter(int chapterIndex)
    {
        if (chapterBackdropScenes == null || chapterBackdropScenes.Length == 0) return;

        int arrayIdx = Mathf.Clamp(chapterIndex - 1, 0, chapterBackdropScenes.Length - 1);
        string targetScene = chapterBackdropScenes[arrayIdx];

        if (targetScene == currentLoadedBgScene) return;

        if (loadRoutine != null) StopCoroutine(loadRoutine);
        loadRoutine = StartCoroutine(SwitchBackdropRoutine(targetScene));
    }

    private IEnumerator SwitchBackdropRoutine(string targetScene)
    {
        if (!string.IsNullOrEmpty(currentLoadedBgScene))
        {
            Scene oldScene = SceneManager.GetSceneByName(currentLoadedBgScene);
            if (oldScene.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(oldScene);
            }
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Additive);
        if (op == null) yield break;

        while (!op.isDone)
        {
            yield return null;
        }

        currentLoadedBgScene = targetScene;

        // Đặt Scene nền làm Active Scene để áp dụng Fog & Lighting của chương đó
        Scene loadedScene = SceneManager.GetSceneByName(targetScene);
        if (loadedScene.IsValid() && loadedScene.isLoaded)
        {
            SceneManager.SetActiveScene(loadedScene);
        }
    }
}