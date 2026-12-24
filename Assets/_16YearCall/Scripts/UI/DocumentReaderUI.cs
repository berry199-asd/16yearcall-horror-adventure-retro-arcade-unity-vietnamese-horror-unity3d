using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DocumentReaderUI : MonoBehaviour, IUIScreen
{
    [SerializeField] private GameObject rootObject;
    [SerializeField] private GameObject firstSelected;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text contentText;
    [SerializeField] private TMP_Text pageCounterText;
    [SerializeField] private Button prevPageButton;
    [SerializeField] private Button nextPageButton;
    [SerializeField] private Button closeButton;

    public GameObject RootObject => rootObject != null ? rootObject : gameObject;
    public GameObject FirstSelected => firstSelected != null ? firstSelected : (closeButton != null ? closeButton.gameObject : null);

    private readonly Dictionary<string, int> _lastPageByDocId = new Dictionary<string, int>();
    private ItemData _currentDoc;
    private int _currentPage;

    private void Awake()
    {
        if (prevPageButton != null) prevPageButton.onClick.AddListener(() => ChangePage(-1));
        if (nextPageButton != null) nextPageButton.onClick.AddListener(() => ChangePage(1));
        if (closeButton != null) closeButton.onClick.AddListener(RequestClose);
    }

    public void OpenDocument(ItemData doc)
    {
        if (doc == null) return;
        _currentDoc = doc;
        _currentPage = _lastPageByDocId.TryGetValue(doc.itemId, out int savedPage) ? savedPage : 0;

        if (UIStackManager.Instance != null)
            UIStackManager.Instance.PushScreen(this);
        else
        {
            RootObject.SetActive(true);
            OnOpen();
        }
    }

    public void OnOpen()
    {
        RefreshPage();
    }

    public void OnClose()
    {
        if (_currentDoc != null)
        {
            _lastPageByDocId[_currentDoc.itemId] = _currentPage;
            InventoryManager.Instance?.MarkDocumentRead(_currentDoc.itemId);
        }
    }

    public void RequestClose()
    {
        if (UIStackManager.Instance != null)
            UIStackManager.Instance.PopScreen();
        else
        {
            OnClose();
            RootObject.SetActive(false);
        }
    }

    private void ChangePage(int delta)
    {
        if (_currentDoc == null || _currentDoc.documentPages == null || _currentDoc.documentPages.Length == 0) return;
        _currentPage = Mathf.Clamp(_currentPage + delta, 0, _currentDoc.documentPages.Length - 1);
        RefreshPage();
    }

    private void RefreshPage()
    {
        if (_currentDoc == null) return;
        if (titleText != null) titleText.text = _currentDoc.itemName;

        string[] pages = _currentDoc.documentPages;
        int total = (pages != null && pages.Length > 0) ? pages.Length : 1;
        _currentPage = Mathf.Clamp(_currentPage, 0, total - 1);

        if (contentText != null)
            contentText.text = (pages != null && pages.Length > 0) ? pages[_currentPage] : _currentDoc.description;

        if (pageCounterText != null)
            pageCounterText.text = $"Trang {_currentPage + 1} / {total}";

        if (prevPageButton != null) prevPageButton.interactable = _currentPage > 0;
        if (nextPageButton != null) nextPageButton.interactable = _currentPage < total - 1;
    }
}
