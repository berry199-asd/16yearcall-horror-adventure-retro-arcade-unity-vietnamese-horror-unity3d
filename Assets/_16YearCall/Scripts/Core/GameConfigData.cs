using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class KeyBindingEntry
{
    public string actionId;
    public KeyCode key;
}

[Serializable]
public class GameConfigData
{
    // --- Tab 1: Video ---
    public int resolutionWidth = 1920;
    public int resolutionHeight = 1080;
    public int fullScreenMode = (int)FullScreenMode.FullScreenWindow;
    public bool vSync = true;
    public int fpsLimit = 60;          // -1 = không giới hạn
    public int qualityLevel = 2;       // 0: Low, 1: Medium, 2: High, 3: Ultra
    public float gamma = 0f;           // PostExposure (-1.5 đến +1.5)
    public float fov = 60f;

    // --- Tab 2: Âm thanh (0..100) ---
    public float masterVol = 100f;
    public float musicVol = 80f;
    public float sfxVol = 100f;
    public float voiceVol = 100f;
    public float jumpscareVol = 100f;
    public float ambientVol = 80f;

    // --- Tab 3: Điều khiển ---
    public float mouseSensitivity = 2f;
    public bool invertY = false;
    public bool crouchIsToggle = true; // true = Toggle (bấm C), false = Hold (giữ C)
    public List<KeyBindingEntry> keyBindings = new List<KeyBindingEntry>
    {
        new KeyBindingEntry { actionId = "Interact", key = KeyCode.E },
        new KeyBindingEntry { actionId = "Flashlight", key = KeyCode.F },
        new KeyBindingEntry { actionId = "Crouch", key = KeyCode.C },
        new KeyBindingEntry { actionId = "Run", key = KeyCode.LeftShift },
        new KeyBindingEntry { actionId = "Inventory", key = KeyCode.Tab }
    };

    // --- Tab 4: Accessibility ---
    public bool photosensitivitySafe = false;
    public int languageIndex = 0;      // 0 = Tiếng Việt, 1 = English
    public bool subtitlesEnabled = true;
    public int subtitleSize = 1;       // 0 = Nhỏ, 1 = Vừa, 2 = Lớn

    public GameConfigData Clone()
    {
        return JsonUtility.FromJson<GameConfigData>(JsonUtility.ToJson(this));
    }

    public bool ContentEquals(GameConfigData other)
    {
        return other != null && JsonUtility.ToJson(this) == JsonUtility.ToJson(other);
    }
}