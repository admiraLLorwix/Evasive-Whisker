using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using EvasiveWhisker.Cards;

public class CardGalleryController : MonoBehaviour
{
    public static CardGalleryController Instance { get; private set; }

    [Header("Preview UI")]
    [SerializeField] private Image previewImageDisplay;
    [SerializeField] private TMP_Text previewNameText;
    [SerializeField] private TMP_Text previewDescriptionText;

    [Header("Card Click Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip cardClickSound;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.7f;

    [Header("for discard pile")]
    [SerializeField] private Transform dynamicCardContainer;
    [SerializeField] private GameObject dynamicCardPrefab;
    [SerializeField] private Button largePreviewButton;
    [SerializeField] private Button closeButton; [SerializeField] private Button backgroundCloseButton;

    private CanvasGroup _previewCanvasGroup;
    private CanvasGroup _rootCanvasGroup;

    private List<NetworkCard> dynamicCards = new List<NetworkCard>();
    private System.Action<int> onDynamicConfirm;
    private int selectedDynamicIndex = -1;
    private bool isShimoMode = false;

    private void Awake()
    {
        Instance = this;

        _rootCanvasGroup = GetComponent<CanvasGroup>();
        if (_rootCanvasGroup == null) _rootCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        HidePanel();

        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;

        if (largePreviewButton != null) largePreviewButton.onClick.AddListener(OnLargePreviewClicked);
        if (closeButton != null) closeButton.onClick.AddListener(ClearDynamicMode);
        if (backgroundCloseButton != null) backgroundCloseButton.onClick.AddListener(ClearDynamicMode);


        if (previewImageDisplay != null)
        {
            previewImageDisplay.raycastTarget = true;
            _previewCanvasGroup = previewImageDisplay.GetComponent<CanvasGroup>();
            if (_previewCanvasGroup == null)
                _previewCanvasGroup = previewImageDisplay.gameObject.AddComponent<CanvasGroup>();
        }
    }

    //private void Start()
    //{
    //    if (showDefaultPreview && cards.Count > 0)
    //    {
    //        SelectCard(Mathf.Clamp(defaultCardIndex, 0, cards.Count - 1));
    //    }
    //}

    public void ShowDynamicCards(NetworkCard[] cardsToShow, string panelTitle, System.Action<int> onConfirm = null, bool shimoMode = false)
    {
        isShimoMode = shimoMode;

        dynamicCards = new List<NetworkCard>(cardsToShow);
        onDynamicConfirm = onConfirm;
        selectedDynamicIndex = -1;

        if (dynamicCardContainer != null)
        {
            foreach (Transform child in dynamicCardContainer) Destroy(child.gameObject);
        }

        for (int i = 0; i < dynamicCards.Count; i++)
        {
            int index = i;
            GameObject btnObj = Instantiate(dynamicCardPrefab, dynamicCardContainer);
            Image img = btnObj.GetComponentInChildren<Image>();
            Button btn = btnObj.GetComponent<Button>();

            Sprite sprite = CardDatabase.Instance != null ? CardDatabase.Instance.GetCardSprite(dynamicCards[i].CardId) : null;
            if (img != null)
            {
                img.sprite = sprite;
                img.color = sprite != null ? Color.white : Color.cyan;
            }

            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectDynamicCard(index));
            }
        }

        if (previewNameText != null) previewNameText.text = panelTitle;
        if (previewDescriptionText != null)
        {
            if (isShimoMode)
            {
                previewDescriptionText.text = "";
                DrawDeckClick.Instance?.SetGlow(false);
                TurnActionUI.Instance?.HideAllActionPanels();
                TurnActionUI.Instance?.SetInstructionText("Click a card to view it. Click the large image on the right to confirm taking it.");
            }
            else
            {
                previewDescriptionText.text = "Click a card to view it.";
            }
        }

        if (previewImageDisplay != null)
        {
            previewImageDisplay.sprite = null;
            previewImageDisplay.color = new Color(1f, 1f, 1f, 0f);
        }

        if (_previewCanvasGroup != null)
        {
            _previewCanvasGroup.alpha = 1f;
            _previewCanvasGroup.blocksRaycasts = true;
        }

        ShowPanel();
    }

    private void SelectDynamicCard(int index)
    {
        selectedDynamicIndex = index;
        Sprite sprite = CardDatabase.Instance != null ? CardDatabase.Instance.GetCardSprite(dynamicCards[index].CardId) : null;


        if (_previewCanvasGroup != null)
        {
            _previewCanvasGroup.alpha = 1f;
            _previewCanvasGroup.blocksRaycasts = true;
        }

        if (previewImageDisplay != null)
        {
            previewImageDisplay.sprite = sprite;
            previewImageDisplay.color = new Color(1f, 1f, 1f, 1f);
            previewImageDisplay.enabled = true;
        }

        if (previewNameText != null) previewNameText.text = GameManager.FormatCardName(dynamicCards[index].CardId);
        if (previewDescriptionText != null && !isShimoMode)
            previewDescriptionText.text = "Click the large image to confirm selection.";

        if (audioSource != null && cardClickSound != null)
            audioSource.PlayOneShot(cardClickSound, clickVolume);
    }

    private void OnLargePreviewClicked()
    {
        if (onDynamicConfirm != null && selectedDynamicIndex >= 0)
        {
            var callback = onDynamicConfirm;

            int indexToConfirm = selectedDynamicIndex;

            ClearDynamicMode();
            callback.Invoke(indexToConfirm);
        }
    }

    public void ClearDynamicMode()
    {
        onDynamicConfirm = null;
        selectedDynamicIndex = -1;
        isShimoMode = false;

        if (dynamicCardContainer != null)
        {
            foreach (Transform child in dynamicCardContainer) Destroy(child.gameObject);
        }

        if (TurnActionUI.Instance != null && GameManager.Instance.CurrentState.Value == GameState.PlayerTurn_Action)
            TurnActionUI.Instance.ShowActionPrompt();

        HidePanel();
    }
    private void HidePanel()
    {
        if (_rootCanvasGroup != null)
        {
            _rootCanvasGroup.alpha = 0f;
            _rootCanvasGroup.blocksRaycasts = false;
            _rootCanvasGroup.interactable = false;
        }
    }

    private void ShowPanel()
    {
        gameObject.SetActive(true);

        if (_rootCanvasGroup != null)
        {
            _rootCanvasGroup.alpha = 1f;
            _rootCanvasGroup.blocksRaycasts = true;
            _rootCanvasGroup.interactable = true;
        }
    }
}