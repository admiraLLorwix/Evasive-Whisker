using EvasiveWhisker.UI;
using System;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using EvasiveWhisker.Cards;

public class GameOverUI : MonoBehaviour
{
    public static GameOverUI Instance { get; private set; }

    [SerializeField] private GameObject gameOverModal;
    [SerializeField] private TMP_Text winnerText; [SerializeField] private Image winnerAvatar;
    [SerializeField] private TMP_Text reasonText;
    [SerializeField] private Button returnToLobbyButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";


    [SerializeField] private GameObject secondPlaceGroup;
    [SerializeField] private Image secondPlaceAvatar;
    [SerializeField] private TMP_Text secondPlaceName;
    [SerializeField] private TMP_Text secondPlaceReason;

    [SerializeField] private GameObject thirdPlaceGroup;
    [SerializeField] private Image thirdPlaceAvatar;
    [SerializeField] private TMP_Text thirdPlaceName;
    [SerializeField] private TMP_Text thirdPlaceReason;

    private bool _isShown;
    private bool _busy;

    public bool IsShowing() => _isShown;

    private void Awake()
    {
        Instance = this;
        if (gameOverModal != null) gameOverModal.SetActive(false);
        if (returnToLobbyButton != null) returnToLobbyButton.onClick.AddListener(OnReturnToLobbyClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    public void ShowWinner(string winnerName, string reason) => ShowPodium(0, winnerName, reason, ulong.MaxValue, "", ulong.MaxValue, "");

    public void ShowMatchEnded(string reason)
    {
        if (_isShown) return;
        _isShown = true;
        gameObject.SetActive(true);
        if (gameOverModal != null) gameOverModal.SetActive(true);

        if (winnerText != null) { winnerText.gameObject.SetActive(false); }
        if (winnerAvatar != null) { winnerAvatar.gameObject.SetActive(false); }
        if (secondPlaceGroup != null) secondPlaceGroup.SetActive(false);
        if (thirdPlaceGroup != null) thirdPlaceGroup.SetActive(false);
        if (reasonText != null) reasonText.text = reason;
    }

    public void ShowPodium(ulong winnerId, string winnerName, string reason, ulong secondId, string secondReason, ulong thirdId, string thirdReason)
    {
        if (_isShown) return;
        _isShown = true;

        gameObject.SetActive(true);
        if (gameOverModal != null) gameOverModal.SetActive(true);

        transform.SetAsLastSibling();

        if (winnerText != null)
        {
            winnerText.gameObject.SetActive(true);
            winnerText.text = $"<color=white>{winnerName}</color>";
        }

        if (winnerAvatar != null && !string.IsNullOrEmpty(winnerName) && GameManager.Instance != null && CardDatabase.Instance != null)
        {
            DetectiveCatType cat = GameManager.Instance.GetPlayerDetective(winnerId);
            Sprite sprite = CardDatabase.Instance.GetIslandProfileSprite(cat);
            if (sprite != null)
            {
                winnerAvatar.sprite = sprite;
                winnerAvatar.gameObject.SetActive(true);
            }
            else
            {
                winnerAvatar.gameObject.SetActive(false);
            }
        }
        else if (winnerAvatar != null)
        {
            winnerAvatar.gameObject.SetActive(false);
        }

        if (reasonText != null) reasonText.text = reason;


        if (secondId != ulong.MaxValue && secondPlaceGroup != null)
        {
            secondPlaceGroup.SetActive(true);
            if (secondPlaceName != null) secondPlaceName.text = GameManager.Instance.GetPlayerName(secondId);
            if (secondPlaceReason != null) secondPlaceReason.text = secondReason;

            if (secondPlaceAvatar != null && GameManager.Instance != null && CardDatabase.Instance != null)
            {
                DetectiveCatType cat = GameManager.Instance.GetPlayerDetective(secondId);
                secondPlaceAvatar.sprite = CardDatabase.Instance.GetIslandProfileSprite(cat);
            }
        }
        else if (secondPlaceGroup != null) secondPlaceGroup.SetActive(false);

        if (thirdId != ulong.MaxValue && thirdPlaceGroup != null)
        {
            thirdPlaceGroup.SetActive(true);
            if (thirdPlaceName != null) thirdPlaceName.text = GameManager.Instance.GetPlayerName(thirdId);
            if (thirdPlaceReason != null) thirdPlaceReason.text = thirdReason;

            if (thirdPlaceAvatar != null && GameManager.Instance != null && CardDatabase.Instance != null)
            {
                DetectiveCatType cat = GameManager.Instance.GetPlayerDetective(thirdId);
                thirdPlaceAvatar.sprite = CardDatabase.Instance.GetIslandProfileSprite(cat);
            }
        }
        else if (thirdPlaceGroup != null) thirdPlaceGroup.SetActive(false);
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        if (returnToLobbyButton != null) returnToLobbyButton.interactable = !busy;
        if (mainMenuButton != null) mainMenuButton.interactable = !busy;
    }

    private async void OnReturnToLobbyClicked()
    {
        if (_busy) return;
        SetBusy(true);
        Debug.Log("[go] return to lobby");

        LoadingScreenManager.Instance?.Show("Returning to Lobby");
        try
        {
            if (NetworkManager.Singleton != null &&
                (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsServer))
            {
                NetworkManager.Singleton.Shutdown();
                await Task.Delay(150);
            }

            _isShown = false;
            if (gameObject != null) gameObject.SetActive(false);

            SceneManager.LoadScene(mainMenuSceneName);
            await Task.Delay(200);

            if (OnlineLobbyManager.Instance == null)
                throw new Exception("OnlineLobbyManager unavailable.");

            await OnlineLobbyManager.Instance.ReturnToLobbyAsync();

            UIManager.Instance?.ShowLobbyScreen();

            LoadingScreenManager.Instance?.Hide();
        }
        catch (Exception e)
        {
            Debug.LogError($"[go] Return-to-Lobby failed: {e.Message}");

            LoadingScreenManager.Instance?.Hide();
            _isShown = false;
            ShowMatchEnded(e.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnMainMenuClicked()
    {
        if (_busy) return;
        SetBusy(true);
        Debug.Log("[go] exiting to main menu");

        _isShown = false;
        if (gameObject != null) gameObject.SetActive(false);

        try
        {
            if (OnlineLobbyManager.Instance != null)
                await OnlineLobbyManager.Instance.LeaveAllAsync();
        }
        catch (Exception e) { Debug.LogWarning($"[go] LeaveAll warning: {e.Message}"); }
        finally
        {
            if (NetworkManager.Singleton != null)
            {
                try { NetworkManager.Singleton.Shutdown(); } catch { }
            }
            SceneManager.LoadScene(mainMenuSceneName);
            UIManager.Instance?.ShowPlayScreen();
            SetBusy(false);
        }
    }
}