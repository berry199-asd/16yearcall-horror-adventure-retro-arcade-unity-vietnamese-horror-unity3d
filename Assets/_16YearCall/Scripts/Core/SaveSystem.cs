using System;
using System.IO;
using UnityEngine;

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    public SaveData CurrentData { get; private set; } = new SaveData();
    public bool IsUsingBackup { get; private set; }
    public float SessionPlayTime { get; private set; }

    private string MainPath => Path.Combine(Application.persistentDataPath, "save_main.json");
    private string BackupPath => Path.Combine(Application.persistentDataPath, "save_main.bak");
    private string TempPath => Path.Combine(Application.persistentDataPath, "save_main.tmp");
    private string ThumbPath => Path.Combine(Application.persistentDataPath, "save_thumb.png");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        // Đếm thời gian chơi thực tế (không đếm lúc Time.timeScale == 0 hoặc đang ở MainMenu)
        if (Time.timeScale > 0f && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu")
        {
            SessionPlayTime += Time.unscaledDeltaTime;
        }
    }

    public bool HasAnySaveFile() => File.Exists(MainPath) || File.Exists(BackupPath);

    // Đọc file để hiển thị ở Main Menu (hỗ trợ fallback sang .bak nếu file chính lỗi)
    public bool TryLoadForMenu(out SaveData data, out bool usedBackup)
    {
        usedBackup = false;
        if (TryParseFile(MainPath, out data))
        {
            CurrentData = data;
            IsUsingBackup = false;
            return true;
        }

        if (TryParseFile(BackupPath, out data))
        {
            CurrentData = data;
            usedBackup = true;
            IsUsingBackup = true;
            return true;
        }

        data = null;
        return false; // Cả 2 đều hỏng hoặc chưa có save
    }

    private bool TryParseFile(string path, out SaveData data)
    {
        data = null;
        if (!File.Exists(path)) return false;
        try
        {
            string json = File.ReadAllText(path);
            data = JsonUtility.FromJson<SaveData>(json);
            return data != null && !string.IsNullOrEmpty(data.sceneName);
        }
        catch
        {
            return false;
        }
    }

    // Kiểm tra điều kiện được phép lưu ở Pause Menu
    public bool CanSaveNow(out string reason)
    {
        if (SaveBlockZone.ActiveZoneCount > 0)
        {
            reason = "Không thể lưu trong khu vực này.";
            return false;
        }

        // Kiểm tra xem có SecurityGuardAI nào đang bắt/truy đuổi không
        var guards = FindObjectsByType<SecurityGuardAI>(FindObjectsSortMode.None);
        foreach (var g in guards)
        {
            if (g != null && g.IsAlerted)
            {
                reason = "Không thể lưu lúc này!";
                return false;
            }
        }

        reason = string.Empty;
        return true;
    }

    public void RegisterDeath()
    {
        if (CurrentData == null) CurrentData = new SaveData();
        CurrentData.deathCount++;
    }

    public void ResetForNewGame(int startChapter = 1, string startScene = "level_1")
    {
        CurrentData = new SaveData
        {
            chapterIndex = startChapter,
            sceneName = startScene
        };
        SessionPlayTime = 0f;
        IsUsingBackup = false;
        WorldItemPickup.ClearCollectedCache();
        if (InventoryManager.Instance != null) InventoryManager.Instance.ClearAll();
        if (QuestManager.Instance != null) QuestManager.Instance.ResetAllQuests();
    }

    public bool SaveGameManual(int chapterIndex, string locationName, Camera gameplayCamera)
    {
        try
        {
            // 1. Thu thập dữ liệu Player
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                CurrentData.playerPosition = player.transform.position;
                CurrentData.playerRotationY = player.transform.eulerAngles.y;
            }

            CurrentData.chapterIndex = chapterIndex;
            CurrentData.sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            CurrentData.locationDisplayName = locationName;
            CurrentData.playTimeSeconds = SessionPlayTime;
            CurrentData.savedAtTimestamp = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

            if (InventoryManager.Instance != null)
            {
                CurrentData.inventory = InventoryManager.Instance.ExportToSave();
                CurrentData.readDocumentIds = InventoryManager.Instance.ExportReadDocs();
            }

            CurrentData.openedDoorIds.Clear();
            var doors = FindObjectsByType<DoorInteraction>(FindObjectsSortMode.None);
            foreach (var d in doors)
            {
                if (d != null && d.isOpen && !string.IsNullOrEmpty(d.doorId))
                    CurrentData.openedDoorIds.Add(d.doorId);
            }
            CurrentData.pickedWorldItemIds = WorldItemPickup.ExportCollectedIds();

            if (QuestManager.Instance != null)
            {
                CurrentData.questState = QuestManager.Instance.ExportToSave();
            }

            PlayerPrefs.SetInt("LastPlayedChapter", chapterIndex);
            PlayerPrefs.Save();

            // 2. Backup file cũ trước khi ghi file mới
            if (File.Exists(MainPath))
            {
                File.Copy(MainPath, BackupPath, true);
            }

            // 3. Ghi vào file tạm rồi đổi tên (tránh mất dữ liệu nếu crash giữa chừng)
            File.WriteAllText(TempPath, JsonUtility.ToJson(CurrentData, true));
            if (File.Exists(MainPath)) File.Delete(MainPath);
            File.Move(TempPath, MainPath);

            // 4. Chụp Thumbnail bằng Gameplay Camera (không dính Canvas Pause)
            if (gameplayCamera != null)
            {
                CaptureCameraThumbnail(gameplayCamera, 640, 360);
            }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Lỗi ghi file save: {e.Message}");
            return false;
        }
    }

    private void CaptureCameraThumbnail(Camera cam, int width, int height)
    {
        RenderTexture rt = new RenderTexture(width, height, 24);
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();

        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        Destroy(rt);

        File.WriteAllBytes(ThumbPath, tex.EncodeToPNG());
        Destroy(tex);
    }

    public Texture2D LoadThumbnailTexture()
    {
        if (!File.Exists(ThumbPath)) return null;
        byte[] bytes = File.ReadAllBytes(ThumbPath);
        Texture2D tex = new Texture2D(2, 2);
        tex.LoadImage(bytes);
        return tex;
    }

    // Gọi ngay sau khi SceneFlowManager load xong scene khi bấm "Tiếp tục"
    public void ApplyLoadedStateToScene()
    {
        SessionPlayTime = CurrentData.playTimeSeconds;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            // BẮT BUỘC tắt CharacterController trước khi gán transform.position
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            player.transform.position = CurrentData.playerPosition;
            player.transform.rotation = Quaternion.Euler(0f, CurrentData.playerRotationY, 0f);

            if (cc != null) cc.enabled = true;
        }

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.ImportFromSave(CurrentData.inventory, CurrentData.readDocumentIds);
        }

        WorldItemPickup.ImportCollectedIds(CurrentData.pickedWorldItemIds);

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.ImportFromSave(CurrentData.questState);
        }

        if (CurrentData.openedDoorIds != null && CurrentData.openedDoorIds.Count > 0)
        {
            var openSet = new System.Collections.Generic.HashSet<string>(CurrentData.openedDoorIds);
            var doors = FindObjectsByType<DoorInteraction>(FindObjectsSortMode.None);
            foreach (var d in doors)
            {
                if (d != null && !string.IsNullOrEmpty(d.doorId) && openSet.Contains(d.doorId))
                    d.SetOpenInstant(true);
            }
        }

        PlayerPrefs.SetInt("LastPlayedChapter", CurrentData.chapterIndex);
        PlayerPrefs.Save();
    }
}