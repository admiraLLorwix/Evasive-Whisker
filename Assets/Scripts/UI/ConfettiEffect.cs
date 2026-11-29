
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ConfettiEffect : MonoBehaviour
{
    public enum PlayMode
    {
        OnAwake,
        OnEnable,
        Manual
    }

    [Header("UI Spawn Area")]
    [SerializeField] private RectTransform spawnPanel;
    [SerializeField] private Canvas canvas;

    [Header("Playback")]
    [SerializeField] private PlayMode playMode = PlayMode.OnEnable;
    [SerializeField] private bool loop = true;

    [Header("Confetti Settings")]
    [SerializeField] private int maxConfetti = 120;
    [SerializeField] private float spawnInterval = 0.04f;
    [SerializeField] private float lifetime = 5f;

    [Header("Movement")]
    [SerializeField] private float minFallSpeed = 150f;
    [SerializeField] private float maxFallSpeed = 300f;
    [SerializeField] private float horizontalDrift = 50f;
    [SerializeField] private float rotationSpeed = 360f;

    [Header("Appearance")]
    [SerializeField] private Vector2 confettiSize = new Vector2(8f, 18f);

    [SerializeField]
    private Color[] colors =
    {
        Color.red,
        Color.yellow,
        Color.blue,
        Color.green,
        Color.magenta,
        Color.cyan,
        new Color(1f, 0.5f, 0f)
    };

    [SerializeField] private Sprite confettiSprite;

    private Coroutine spawnCoroutine;
    private int activeConfetti;

    private void Awake()
    {
        if (canvas == null && spawnPanel != null)
            canvas = spawnPanel.GetComponentInParent<Canvas>();

        if (playMode == PlayMode.OnAwake)
            StartEffect();
    }

    private void OnEnable()
    {
        if (playMode == PlayMode.OnEnable)
            StartEffect();
    }

    private void OnDisable()
    {
        StopEffect();
    }

    public void StartEffect()
    {
        if (spawnPanel == null || canvas == null)
        {
            Debug.LogWarning("Assign Spawn Panel and Canvas!");
            return;
        }

        StopEffect();

        if (loop)
            spawnCoroutine = StartCoroutine(SpawnLoop());
        else
            SpawnAllConfetti();
    }

    public void StopEffect()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    public void PlayOnce()
    {
        SpawnAllConfetti();
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            if (activeConfetti < maxConfetti)
                CreateConfetti();

            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private void SpawnAllConfetti()
    {
        for (int i = 0; i < maxConfetti; i++)
        {
            CreateConfetti();
        }
    }

    private void CreateConfetti()
    {
        GameObject obj = new GameObject("Confetti");

        obj.transform.SetParent(spawnPanel, false);

        RectTransform rect = obj.AddComponent<RectTransform>();

        float width = Random.Range(confettiSize.x, confettiSize.y);
        float height = Random.Range(confettiSize.x, confettiSize.y);

        rect.sizeDelta = new Vector2(width, height);

        // Random horizontal spawn position at the top
        rect.anchoredPosition = new Vector2(
            Random.Range(
                -spawnPanel.rect.width / 2f,
                spawnPanel.rect.width / 2f
            ),
            spawnPanel.rect.height / 2f + height
        );

        Image image = obj.AddComponent<Image>();

        image.sprite = confettiSprite;
        image.color = colors[Random.Range(0, colors.Length)];

        ConfettiParticle particle =
            obj.AddComponent<ConfettiParticle>();

        particle.Initialize(
            Random.Range(minFallSpeed, maxFallSpeed),
            Random.Range(-horizontalDrift, horizontalDrift),
            Random.Range(-rotationSpeed, rotationSpeed),
            lifetime
        );

        activeConfetti++;

        particle.OnDestroyed = () => activeConfetti--;
    }
}

public class ConfettiParticle : MonoBehaviour
{
    private RectTransform rect;
    private Image image;

    private float fallSpeed;
    private float horizontalSpeed;
    private float rotationSpeed;
    private float lifetime;
    private float timer;

    public System.Action OnDestroyed;

    public void Initialize(
        float fall,
        float horizontal,
        float rotation,
        float duration)
    {
        rect = GetComponent<RectTransform>();
        image = GetComponent<Image>();

        fallSpeed = fall;
        horizontalSpeed = horizontal;
        rotationSpeed = rotation;
        lifetime = duration;
    }

    private void Update()
    {
        timer += Time.deltaTime;

        // Fall downward
        rect.anchoredPosition += new Vector2(
            horizontalSpeed,
            -fallSpeed
        ) * Time.deltaTime;

        // Rotate
        rect.Rotate(
            0f,
            0f,
            rotationSpeed * Time.deltaTime
        );

        // Fade near the end of its lifetime
        Color color = image.color;
        color.a = Mathf.Lerp(1f, 0f, timer / lifetime);
        image.color = color;

        if (timer >= lifetime)
        {
            OnDestroyed?.Invoke();
            Destroy(gameObject);
        }
    }
}
