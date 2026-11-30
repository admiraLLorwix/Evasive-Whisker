using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TurnActionUI : MonoBehaviour
{
    public static TurnActionUI Instance { get; private set; }

    [Header("hud")]
    [SerializeField] private TMP_Text instructionText;

    [Header("hud buttons")]
    [SerializeField] private Button accuseButton;
    [SerializeField] private Button cancelActionButton;
    [SerializeField] private Button endTurnButton;
    private Coroutine accuseShakeRoutine;

    [Header("accuse button sfx")]
    [SerializeField] private AudioSource accuseNotAvailableSfx;
    [SerializeField] private AudioSource accuseAvailableSfx;

    private void Awake()
    {
        Instance = this;

        if (accuseButton != null)
        {
            accuseButton.onClick.AddListener(OnAccuseClicked);
        }

        if (cancelActionButton != null) cancelActionButton.onClick.AddListener(OnCancelClicked);
        if (endTurnButton != null) endTurnButton.onClick.AddListener(OnEndTurnClicked);   // [M2a]

        HideAllActionPanels();
    }

    public void SetInstructionText(string instruction, string turnLabel = null)
    {
        if (instructionText != null) instructionText.text = instruction;
    }
    public void ShowTemporaryNotification(string message, float duration = 3.5f)
    {
        StartCoroutine(TempNoticeRoutine(message, duration));
    }

    private System.Collections.IEnumerator TempNoticeRoutine(string message, float duration)
    {
        string prevText = instructionText != null ? instructionText.text : "";
        if (instructionText != null) instructionText.text = message;
        yield return new WaitForSeconds(duration);
        if (instructionText != null && instructionText.text == message) instructionText.text = prevText;
    }

    public void ShowDrawPrompt(bool isMyTurn, string activePlayerName)
    {
        HideAllActionPanels();
        DrawDeckClick.Instance?.SetGlow(isMyTurn);

        if (isMyTurn)
        {
            SetInstructionText("Click the Draw Deck on the Center Island to draw a card");
            UIFocusManager.Instance?.FocusOn(FocusTarget.DrawDeck);
        }
        else
        {
            SetInstructionText($"Waiting for {activePlayerName} to draw...");
            UIFocusManager.Instance?.ClearFocus();
        }
    }

    public void ShowDiscardPrompt(int currentCount, int maxLimit)
    {
        HideAllActionPanels();
        DrawDeckClick.Instance?.SetGlow(false);
        UIFocusManager.Instance?.FocusOn(FocusTarget.Hand);

        SetInstructionText($"<color=red>HAND LIMIT EXCEEDED ({currentCount}/{maxLimit}) DRAG A CARD UP TO DISCARD IT</color>");
    }

    public void ShowActionPhase(bool isMyTurn, bool canAccuse, bool allowEndTurn)
    {
        DrawDeckClick.Instance?.SetGlow(false);

        if (!isMyTurn)
        {
            HideAllActionPanels();
            SetInstructionText("Waiting for opponents...");
            return;
        }
        SetInstructionText("Drag an Ability Card up to play, or click an opponent to view them");

        PlayerHandController.Instance?.SetAbilityCardsPlayable(true);
        UIFocusManager.Instance?.ClearFocus();

        StealManager.Instance?.SetActionPhaseHighlights(true);

        if (accuseButton != null)
        {
            accuseButton.gameObject.SetActive(canAccuse);
            accuseButton.interactable = true;
        }
        if (cancelActionButton != null) cancelActionButton.gameObject.SetActive(false);
        if (endTurnButton != null) endTurnButton.gameObject.SetActive(allowEndTurn);
    }
    public void ShowActionPrompt()
    {
        ShowActionPhase(true, true, false);
    }

    public void ShowCancelButton()
    {
        if (cancelActionButton != null) cancelActionButton.gameObject.SetActive(true);
    }

    public void HideCancelButton()
    {
        if (cancelActionButton != null) cancelActionButton.gameObject.SetActive(false);
    }



    private void OnAccuseClicked()
    {
        int myCustodyCount = 0;
        if (GameManager.Instance != null && Unity.Netcode.NetworkManager.Singleton != null)
        {
            ulong myId = Unity.Netcode.NetworkManager.Singleton.LocalClientId;
            myCustodyCount = GameManager.Instance.CountCustodyCards(myId);
        }

        if (myCustodyCount < 3)
        {
            if (accuseNotAvailableSfx != null) accuseNotAvailableSfx.Play();

            if (accuseShakeRoutine != null) StopCoroutine(accuseShakeRoutine);
            accuseShakeRoutine = StartCoroutine(ShakeAccuseButton("You need 3 Custody cards to accuse someone!"));
            return;
        }

        if (accuseAvailableSfx != null) accuseAvailableSfx.Play();

        //ReportStep(GameManager.DecisionStep.AccuseTarget);
        if (accuseButton != null) accuseButton.gameObject.SetActive(false);
        if (cancelActionButton != null) cancelActionButton.gameObject.SetActive(true);
        SetInstructionText("Click the Opponent you accuse of holding the WhiskerBlower");
        PlayerHandController.Instance?.SetAbilityCardsPlayable(false);

        StealManager.Instance?.EnableCustodianAccusationSelection();
    }

    private System.Collections.IEnumerator ShakeAccuseButton(string message)
    {
        if (accuseButton == null) yield break;

        RectTransform rt = accuseButton.transform as RectTransform;
        Graphic g = accuseButton.targetGraphic;

        Vector2 startPos = rt.anchoredPosition;
        Color startColor = g != null ? g.color : Color.white;

        float duration = 0.3f;
        float elapsed = 0f;
        float strength = 9f;

        if (g != null) g.color = new Color(1f, 0.3f, 0.3f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float fade = 1f - Mathf.Clamp01(elapsed / duration);
            float offset = Mathf.Sin(elapsed * 70f) * strength * fade;

            rt.anchoredPosition = startPos + new Vector2(offset, 0f);
            yield return null;
        }

        rt.anchoredPosition = startPos;
        if (g != null) g.color = startColor;

        ShowTemporaryNotification($"<color=red>{message}</color>", 3f);
    }

    public void OnCardDraggedUp()
    {
        if (cancelActionButton != null) cancelActionButton.gameObject.SetActive(true);
        if (accuseButton != null) accuseButton.gameObject.SetActive(false);
    }

    private void OnCancelClicked()
    {
        TargetingManager.Instance?.CancelTargeting();

        StealManager.Instance?.CancelSelection();

        if (cancelActionButton != null) cancelActionButton.gameObject.SetActive(false);
        if (accuseButton != null) accuseButton.gameObject.SetActive(true);

        SetInstructionText("Drag an Ability Card up to play, or click an opponent to view them");
        PlayerHandController.Instance?.SetAbilityCardsPlayable(true);
        UIFocusManager.Instance?.ClearFocus();
        //ReportStep(GameManager.DecisionStep.ChooseAction);
    }

    private void OnEndTurnClicked()
    {
        HideAllActionPanels();
        PlayerHandController.Instance?.SetAbilityCardsPlayable(false);
        GameManager.Instance?.SubmitEndTurnServerRpc();
    }
    //private void ReportStep(GameManager.DecisionStep step) =>
    //GameManager.Instance?.ReportDecisionStepServerRpc((int)step, "");

    public void HideAllActionPanels()
    {
        if (accuseButton != null) accuseButton.gameObject.SetActive(false);
        if (cancelActionButton != null) cancelActionButton.gameObject.SetActive(false);
        if (endTurnButton != null) endTurnButton.gameObject.SetActive(false);
        StealManager.Instance?.SetActionPhaseHighlights(false);
        UIFocusManager.Instance?.ClearFocus();
    }

    public void HideAllActions() => HideAllActionPanels();
}