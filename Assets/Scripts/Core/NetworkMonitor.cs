using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class NetworkMonitor : MonoBehaviour
{
    [SerializeField] private GameObject noInternetPanel;

    private float checkTimer = 0f;
    private bool isShowingError = false;

    private void Start()
    {
        if (noInternetPanel != null) noInternetPanel.SetActive(false);
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.oKey.wasPressedThisFrame)
        {
            isShowingError = !isShowingError;
            if (noInternetPanel != null) noInternetPanel.SetActive(isShowingError);
            Debug.Log($"[netmon debug] forced no internet panel - {isShowingError}");

            if (isShowingError && NetworkManager.Singleton != null && (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsServer))
            {
                NetworkManager.Singleton.Shutdown();
            }
        }
#endif
        checkTimer = 0f;
        CheckConnection();
    }

    private void CheckConnection()
    {
        bool hasNoInternet = Application.internetReachability == NetworkReachability.NotReachable;

        if (hasNoInternet && !isShowingError)
        {
            isShowingError = true;
            if (noInternetPanel != null) noInternetPanel.SetActive(true);
            Debug.LogWarning("[netmon] no internet");

            if (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsServer))
            {
                NetworkManager.Singleton.Shutdown();
            }
        }
        else if (!hasNoInternet && isShowingError)
        {
            isShowingError = false;
            if (noInternetPanel != null) noInternetPanel.SetActive(false);
            Debug.Log("[netmon] internet restord");
        }
    }
}