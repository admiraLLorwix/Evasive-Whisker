using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;
using EvasiveWhisker.Cards;

[System.Serializable]
public class BackgroundMusicSettings
{
    public GameObject musicObject;

    [Header("Playback Settings")]
    public bool playOnAwake = false;
    public bool playOnEnable = false;
    public bool loop = true;
}

public class RoundStatusUI : MonoBehaviour
{
    public static RoundStatusUI Instance { get; private set; }

    [Header("Round UI")]
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private Image playerAvatar;
    [SerializeField] private TMP_Text playerNameText;

    [Header("Phase UI")]
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Image timerFillImage;

    [Header("Timer Colors")]
    [SerializeField] private Color timerNormalColor = Color.green;
    [SerializeField] private Color timerUrgentColor = Color.red;

    [Header("Background Music")]
    [SerializeField] private BackgroundMusicSettings earlyRoundMusic;
    [SerializeField] private BackgroundMusicSettings lateRoundMusic;

    private ulong activePlayerId;
    private Coroutine timerRoutine;

    private int currentMusicRound = -1;
    private BackgroundMusicSettings currentMusic;

    private bool gameOverMusicStopped = false;

    private void Awake()
    {
        Instance = this;
        HideTimer();

        StopAllSceneAudio();

        currentMusicRound = -1;
        currentMusic = null;

        StopAllBackgroundMusic();
    }

    private void Start()
    {
        if (!IsGameOver() && earlyRoundMusic != null)
        {
            PlayBackgroundMusic(earlyRoundMusic);
        }
    }

    private void OnEnable()
    {
        if (IsGameOver())
            return;

        if (earlyRoundMusic != null && earlyRoundMusic.playOnEnable)
        {
            PlayBackgroundMusic(earlyRoundMusic);
        }
        else if (lateRoundMusic != null && lateRoundMusic.playOnEnable)
        {
            PlayBackgroundMusic(lateRoundMusic);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        StopAllBackgroundMusic();
    }

    private bool IsGameOver()
    {
        return GameManager.Instance != null &&
               GameManager.Instance.CurrentState.Value == GameState.GameOver;
    }

    private void StopAllSceneAudio()
    {
        AudioSource[] allAudioSources =
            FindObjectsByType<AudioSource>(FindObjectsSortMode.None);

        foreach (AudioSource source in allAudioSources)
        {
            if (source != null && source.isPlaying)
            {
                source.Stop();
            }
        }
    }

    public void UpdateTurnUI(ulong activeId, string playerName, int roundNumber)
    {
        activePlayerId = activeId;

        if (roundText != null)
            roundText.text = $"ROUND {roundNumber} / 10";

        UpdateBackgroundMusic(roundNumber);

        if (playerNameText != null)
        {
            playerNameText.text = playerName;

            bool isLocal =
                NetworkManager.Singleton != null &&
                NetworkManager.Singleton.LocalClientId == activeId;

            playerNameText.color = isLocal
                ? new Color(0.15f, 0.5f, 0.2f)
                : Color.black;
        }

        if (playerAvatar != null &&
            CardDatabase.Instance != null &&
            GameManager.Instance != null)
        {
            DetectiveCatType cat =
                GameManager.Instance.GetPlayerDetective(activeId);

            Sprite sprite =
                CardDatabase.Instance.GetIslandProfileSprite(cat);

            if (sprite != null)
            {
                playerAvatar.sprite = sprite;
                playerAvatar.gameObject.SetActive(true);
            }
            else
            {
                playerAvatar.gameObject.SetActive(false);
            }
        }
    }

    private void UpdateBackgroundMusic(int roundNumber)
    {

        if (IsGameOver())
        {
            StopGameOverMusic();
            return;
        }

        if (currentMusicRound == roundNumber)
            return;

        currentMusicRound = roundNumber;

        if (roundNumber >= 1 && roundNumber <= 6)
        {
            if (currentMusic != earlyRoundMusic)
                PlayBackgroundMusic(earlyRoundMusic);
        }
        else if (roundNumber >= 7 && roundNumber <= 10)
        {
            if (currentMusic != lateRoundMusic)
                PlayBackgroundMusic(lateRoundMusic);
        }
    }

    private void PlayBackgroundMusic(BackgroundMusicSettings settings)
    {

        if (IsGameOver())
            return;

        if (settings == null || settings.musicObject == null)
            return;

        AudioSource source =
            settings.musicObject.GetComponentInChildren<AudioSource>(true);

        if (source == null)
        {
            Debug.LogWarning(
                $"Missing AudioSource on {settings.musicObject.name}"
            );
            return;
        }

        StopAllBackgroundMusic();

        settings.musicObject.SetActive(true);
        source.gameObject.SetActive(true);

        source.loop = settings.loop;
        source.Play();

        currentMusic = settings;
    }

    private void StopAllBackgroundMusic()
    {
        StopBackgroundMusic(earlyRoundMusic);
        StopBackgroundMusic(lateRoundMusic);

        currentMusic = null;
    }

    private void StopBackgroundMusic(BackgroundMusicSettings settings)
    {
        if (settings == null || settings.musicObject == null)
            return;

        AudioSource source =
            settings.musicObject.GetComponentInChildren<AudioSource>(true);

        if (source != null)
        {
            source.Stop();
        }

        settings.musicObject.SetActive(false);
    }

    private void StopGameOverMusic()
    {
        if (gameOverMusicStopped)
            return;

        StopAllBackgroundMusic();

        gameOverMusicStopped = true;

        Debug.Log("Game Over: All background music stopped.");
    }

    private void Update()
    {
        if (phaseText == null || GameManager.Instance == null)
            return;

        GameState state = GameManager.Instance.CurrentState.Value;

        switch (state)
        {
            case GameState.PlayerTurn_Draw:
                phaseText.text = "Drawing...";
                break;

            case GameState.PlayerTurn_Action:
                phaseText.text = "Choosing Action...";
                break;

            case GameState.PlayerTurn_DiscardPrompt:
                phaseText.text = "<color=red>Discarding...</color>";
                break;

            case GameState.PlayerTurn_Resolving:
                phaseText.text = "Resolving...";
                break;

            case GameState.GameOver:
                phaseText.text = "Game Over";
                StopGameOverMusic();
                break;

            default:
                phaseText.text = "Waiting...";
                break;
        }

        if (state != GameState.GameOver)
        {
            gameOverMusicStopped = false;
        }
    }

    public void ShowTimer(float seconds)
    {
        if (timerRoutine != null)
            StopCoroutine(timerRoutine);

        timerRoutine = StartCoroutine(CountdownRoutine(seconds));
    }

    public void HideTimer()
    {
        if (timerRoutine != null)
            StopCoroutine(timerRoutine);

        timerRoutine = null;

        if (timerText != null)
            timerText.gameObject.SetActive(false);

        if (timerFillImage != null)
            timerFillImage.gameObject.SetActive(false);
    }

    private IEnumerator CountdownRoutine(float totalSeconds)
    {
        if (timerText != null)
            timerText.gameObject.SetActive(true);

        if (timerFillImage != null)
            timerFillImage.gameObject.SetActive(true);

        float endTime = Time.unscaledTime + totalSeconds;

        while (Time.unscaledTime < endTime)
        {
            float remaining = endTime - Time.unscaledTime;

            if (timerText != null)
                timerText.text = Mathf.CeilToInt(remaining).ToString();

            if (timerFillImage != null)
            {
                float fill = remaining / totalSeconds;

                timerFillImage.fillAmount = fill;

                timerFillImage.color =
                    remaining <= 3f ? timerUrgentColor : timerNormalColor;

                if (timerText != null)
                {
                    timerText.color =
                        remaining <= 3f ? timerUrgentColor : Color.black;
                }
            }

            yield return null;
        }

        HideTimer();
    }
}
