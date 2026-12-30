using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventorySaveEntry
{
    public string itemId;
    public int quantity;
    public bool isEquipped;
}

[Serializable]
public class SaveData
{
    public int chapterIndex = 1; // Dùng để Main Menu biết load nền 3D chương nào
    public string sceneName = "level_1";
    public string locationDisplayName = "Hành lang tầng 1";
    public float playTimeSeconds = 0f;
    public int deathCount = 0;
    public string savedAtTimestamp = "";

    public Vector3 playerPosition;
    public float playerRotationY;

    public List<InventorySaveEntry> inventory = new List<InventorySaveEntry>();
    public List<string> readDocumentIds = new List<string>();
    public List<string> openedDoorIds = new List<string>();
    public List<string> pickedWorldItemIds = new List<string>();
    public QuestSystemSaveData questState = new QuestSystemSaveData();
}