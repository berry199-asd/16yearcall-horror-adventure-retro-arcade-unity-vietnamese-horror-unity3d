using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIStackManager : MonoBehaviour
{
    public static UIStackManager Instance { get; private set; }

    [Header("Các màn hình gốc từ Gameplay")]
    [SerializeField] private MonoBehaviour pauseScreenComponent;     // phải implement IUIScreen
    [SerializeField] private MonoBehaviour inventoryScreenComponent; // phải implement IUIScreen

    [Header("Điều khiển Gameplay cần khóa khi mở UI")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerInteract playerInteract;
    [SerializeField] private PlayerNoiseEmitter playerNoiseEmitter;

    [Header("Phím mở túi đồ")]
    [SerializeField] private KeyCode inventoryKey = KeyCode.Tab;

    // Cờ trạng thái cấm mở Pause/Inventory (Mục 4 & 5 của spec)
    public bool IsGameplayBlocked { get; set; } // true khi đang loading, cutscene, dialogue, game over

    private readonly Stack<IUIScreen> _stack = new Stack<IUIScreen>();
    private IUIScreen _pauseScreen;
    private IUIScreen _inventoryScreen;

    private void Awake()
    {
        Instance = this;
        _pauseScreen = pauseScreenComponent as IUIScreen;
        _inventoryScreen = inventoryScreenComponent as IUIScreen;
    }

    private void Update()
    {
        if (IsGameplayBlocked) return;

        // 1. Nhấn Esc: luôn xử lý lớp trên cùng
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_stack.Count > 0)
            {
                _stack.Peek().RequestClose();
            }
            else if (_pauseScreen != null)
            {
                PushScreen(_pauseScreen);
            }
            return;
        }

        // 2. Nhấn phím mở túi đồ (Tab/I): chỉ mở khi đang ở Gameplay hoặc đóng túi khi đang ở túi
        KeyCode activeInventoryKey = SettingsManager.Instance != null
            ? SettingsManager.Instance.GetKey("Inventory", inventoryKey)
            : inventoryKey;

        if (Input.GetKeyDown(activeInventoryKey))
        {
            if (_stack.Count == 0 && _inventoryScreen != null)
            {
                PushScreen(_inventoryScreen);
            }
            else if (_stack.Count == 1 && _stack.Peek() == _inventoryScreen)
            {
                PopScreen();
            }
        }
    }

    public bool ContainsScreen(IUIScreen screen) => screen != null && _stack.Contains(screen);

    public void PushScreen(IUIScreen screen)
    {
        if (screen == null) return;
        if (_stack.Count > 0 && _stack.Peek() == screen) return;

        _stack.Push(screen);
        screen.RootObject.SetActive(true);
        screen.OnOpen();

        ApplyPauseAndCursorState(true);

        if (EventSystem.current != null && screen.FirstSelected != null)
        {
            EventSystem.current.SetSelectedGameObject(screen.FirstSelected);
        }
    }

    public void PopScreen()
    {
        if (_stack.Count == 0) return;

        IUIScreen top = _stack.Pop();
        top.OnClose();
        top.RootObject.SetActive(false);

        if (_stack.Count > 0)
        {
            // Trả focus về nút đầu của màn hình bên dưới
            IUIScreen nextTop = _stack.Peek();
            if (EventSystem.current != null && nextTop.FirstSelected != null)
            {
                EventSystem.current.SetSelectedGameObject(nextTop.FirstSelected);
            }
        }
        else
        {
            ApplyPauseAndCursorState(false);
        }
    }

    public void CloseAll()
    {
        while (_stack.Count > 0)
        {
            IUIScreen top = _stack.Pop();
            top.OnClose();
            top.RootObject.SetActive(false);
        }
        ApplyPauseAndCursorState(false);
    }

    private void ApplyPauseAndCursorState(bool isUIOpen)
    {
        Time.timeScale = isUIOpen ? 0f : 1f;
        Cursor.lockState = isUIOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isUIOpen;

        if (playerMovement != null) playerMovement.enabled = !isUIOpen;
        if (playerInteract != null) playerInteract.enabled = !isUIOpen;
        if (playerNoiseEmitter != null) playerNoiseEmitter.enabled = !isUIOpen;
    }
}