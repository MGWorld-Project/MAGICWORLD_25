using System.Collections;
using UnityEngine;
using TMPro;

public class PersonalLeaderboard : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI personalScoreText;
    public TextMeshProUGUI dailyPointsText; // Optional: shows daily progress
    public TextMeshProUGUI pointsAwardedPopup; // Pop-up notification text

    [Header("Settings")]
    [SerializeField] private float initialFetchDelay = 2.5f;
    [SerializeField] private bool autoRefresh = true;
    [SerializeField] private float refreshInterval = 30f;
    [SerializeField] private bool checkLoginRewardOnStart = true;

    [Header("Popup Settings")]
    [SerializeField] private float popupDuration = 2f;
    [SerializeField] private float popupFadeInDuration = 0.3f;
    [SerializeField] private float popupFadeOutDuration = 0.5f;
    [SerializeField] private Vector3 popupMoveOffset = new Vector3(0, 50f, 0);

    private Coroutine refreshCoroutine;
    private Coroutine popupCoroutine;

    // Match CreditSystem constants
    private const int LOGIN_POINTS = 50;
    private const int NORMAL_ACTIVITY_POINTS = 20;
    private const int SPECIAL_ACTIVITY_POINTS = 100;

    void Start()
    {
        // Initialize popup as hidden
        if (pointsAwardedPopup != null)
        {
            pointsAwardedPopup.gameObject.SetActive(false);
        }

        // Subscribe to CreditSystem events for real-time updates
        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.OnPointsUpdated += OnPointsChanged;
            CreditSystem.Instance.OnPointsAwarded += OnPointsAwarded;
            CreditSystem.Instance.OnCooldownActive += OnCooldownActive;
            CreditSystem.Instance.OnDailyLimitReached += OnDailyLimitReached;
        }
        else
        {
            Debug.LogWarning("CreditSystem instance not found. Make sure CreditSystem is in the scene.");
        }

        // Initial fetch with delay and login reward check
        StartCoroutine(ExecuteInitialFetch(initialFetchDelay));
    }

    void OnDestroy()
    {
        // Unsubscribe from events to prevent memory leaks
        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.OnPointsUpdated -= OnPointsChanged;
            CreditSystem.Instance.OnPointsAwarded -= OnPointsAwarded;
            CreditSystem.Instance.OnCooldownActive -= OnCooldownActive;
            CreditSystem.Instance.OnDailyLimitReached -= OnDailyLimitReached;
        }

        // Stop coroutines
        if (refreshCoroutine != null)
        {
            StopCoroutine(refreshCoroutine);
        }
        if (popupCoroutine != null)
        {
            StopCoroutine(popupCoroutine);
        }
    }

    #region Coroutines
    IEnumerator ExecuteInitialFetch(float delay)
    {
        yield return new WaitForSeconds(delay);

        // Check and award login points if ready
        if (checkLoginRewardOnStart)
        {
            CheckAndAwardLoginPoints();
        }

        // Fetch current score
        FetchPlayerScore();

        // Start auto-refresh if enabled
        if (autoRefresh)
        {
            refreshCoroutine = StartCoroutine(AutoRefreshScore());
        }
    }

    IEnumerator AutoRefreshScore()
    {
        while (true)
        {
            yield return new WaitForSeconds(refreshInterval);
            FetchPlayerScore();
        }
    }
    #endregion

    #region Reward System - Public Methods
    /// <summary>
    /// Checks and awards daily login points (24-hour cooldown)
    /// Call this on player login or from a "Daily Reward" button
    /// </summary>
    public void ClaimLoginReward()
    {
        CheckAndAwardLoginPoints();
    }

    /// <summary>
    /// Awards normal activity points (1-hour cooldown)
    /// Call this when player completes a normal activity
    /// </summary>
    public void AwardNormalActivity()
    {
        if (CreditSystem.Instance == null)
        {
            Debug.LogError("CreditSystem instance not available.");
            return;
        }

        Debug.Log("Attempting to award Normal Activity points...");

        CreditSystem.Instance.AwardNormalActivityPoints(success =>
        {
            if (success)
            {
                Debug.Log($"Normal Activity reward of {NORMAL_ACTIVITY_POINTS} points awarded!");
                // Popup will be shown via OnPointsAwarded event
            }
            else
            {
                Debug.Log("Normal Activity reward not available yet (cooldown active or daily limit reached).");
            }
        });
    }

    /// <summary>
    /// Awards special activity points (6-hour cooldown)
    /// Call this when player completes a special activity
    /// </summary>
    public void AwardSpecialActivity()
    {
        if (CreditSystem.Instance == null)
        {
            Debug.LogError("CreditSystem instance not available.");
            return;
        }

        Debug.Log("Attempting to award Special Activity points...");

        CreditSystem.Instance.AwardSpecialActivityPoints(success =>
        {
            if (success)
            {
                Debug.Log($"Special Activity reward of {SPECIAL_ACTIVITY_POINTS} points awarded!");
                // Popup will be shown via OnPointsAwarded event
            }
            else
            {
                Debug.Log("Special Activity reward not available yet (cooldown active or daily limit reached).");
            }
        });
    }

    /// <summary>
    /// Gets remaining cooldown time for an activity type
    /// Useful for displaying "Available in X minutes" UI
    /// </summary>
    /// <param name="activityType">"login", "normal", or "special"</param>
    public void GetRemainingCooldown(string activityType, System.Action<System.TimeSpan> callback)
    {
        if (CreditSystem.Instance == null)
        {
            callback?.Invoke(System.TimeSpan.Zero);
            return;
        }

        CreditSystem.Instance.GetRemainingCooldown(activityType, callback);
    }
    #endregion

    #region Private Reward Methods
    /// <summary>
    /// Internal method to check and award login points
    /// </summary>
    private void CheckAndAwardLoginPoints()
    {
        if (CreditSystem.Instance == null)
        {
            Debug.LogError("CreditSystem instance not available.");
            return;
        }

        Debug.Log("Checking for daily login reward...");

        CreditSystem.Instance.AwardLoginPoints(success =>
        {
            if (success)
            {
                Debug.Log($"Daily login reward of {LOGIN_POINTS} points awarded!");
                // Popup will be shown via OnPointsAwarded event
            }
            else
            {
                Debug.Log("Login reward not available yet (cooldown active or daily limit reached).");
            }
        });
    }
    #endregion

    #region Fetch Methods
    /// <summary>
    /// Fetches the player's total score from CreditSystem
    /// </summary>
    public void FetchPlayerScore()
    {
        if (CreditSystem.Instance == null)
        {
            Debug.LogError("CreditSystem instance not available.");
            UpdateScoreDisplay(0);
            return;
        }

        CreditSystem.Instance.GetPoints(
            onSuccess: (playerScore) =>
            {
                Debug.Log($"Player Score Retrieved: {playerScore}");
                UpdateScoreDisplay(playerScore);
            },
            onFailure: (error) =>
            {
                Debug.LogError($"Failed to retrieve player score: {error}");
                UpdateScoreDisplay(0);
            }
        );
    }

    /// <summary>
    /// Fetches daily points progress (optional)
    /// </summary>
    public void FetchDailyProgress()
    {
        if (CreditSystem.Instance == null || dailyPointsText == null)
            return;

        CreditSystem.Instance.GetDailyPointsEarned((dailyPoints) =>
        {
            dailyPointsText.text = $"Today: {dailyPoints}/1000";
        });
    }
    #endregion

    #region UI Update Methods
    private void UpdateScoreDisplay(int score)
    {
        if (personalScoreText != null)
        {
            personalScoreText.text = $"Total Token: {score}";
        }

        // Also update daily progress if UI element exists
        if (dailyPointsText != null)
        {
            FetchDailyProgress();
        }
    }

    private void OnPointsChanged(int newTotal)
    {
        // Real-time update when points change
        UpdateScoreDisplay(newTotal);
    }

    private void OnPointsAwarded(int pointsAwarded, string activityName)
    {
        Debug.Log($"+{pointsAwarded} points from {activityName}!");

        // Show popup notification
        ShowPointsAwardedPopup(pointsAwarded, activityName);
    }

    private void OnCooldownActive(string activityName)
    {
        string message = activityName switch
        {
            "Login" => "Login reward already claimed today!",
            "Normal Activity" => "Normal activity reward on cooldown. Try again soon!",
            "Special Activity" => "Special activity reward on cooldown. Please wait!",
            _ => $"{activityName} reward is on cooldown!"
        };

        Debug.Log(message);
        ShowInfoPopup(message);
    }

    private void OnDailyLimitReached(string activityName)
    {
        string message = "Daily limit of 1000 points reached! Come back tomorrow.";
        Debug.Log(message);
        ShowInfoPopup(message);
    }
    #endregion

    #region Popup System
    /// <summary>
    /// Shows popup notification for awarded points
    /// </summary>
    private void ShowPointsAwardedPopup(int points, string activityName)
    {
        if (pointsAwardedPopup == null)
        {
            Debug.LogWarning("Points awarded popup text not assigned!");
            return;
        }

        // Set the popup text based on activity type
        string message = activityName switch
        {
            "Login" => $"+{points} Login Points Awarded!",
            "Normal Activity" => $"+{points} Normal Activity Points!",
            "Special Activity" => $"+{points} Special Activity Points!",
            _ => $"+{points} Points Awarded!"
        };

        pointsAwardedPopup.text = message;

        // Show and animate the popup
        if (popupCoroutine != null)
        {
            StopCoroutine(popupCoroutine);
        }
        popupCoroutine = StartCoroutine(AnimatePopup());
    }

    /// <summary>
    /// Shows info popup (for cooldown messages, daily limit, etc.)
    /// </summary>
    private void ShowInfoPopup(string message)
    {
        if (pointsAwardedPopup == null) return;

        pointsAwardedPopup.text = message;

        if (popupCoroutine != null)
        {
            StopCoroutine(popupCoroutine);
        }
        popupCoroutine = StartCoroutine(AnimatePopup());
    }

    private IEnumerator AnimatePopup()
    {
        GameObject popupObj = pointsAwardedPopup.gameObject;
        CanvasGroup canvasGroup = pointsAwardedPopup.GetComponent<CanvasGroup>();

        // Add CanvasGroup if not present
        if (canvasGroup == null)
        {
            canvasGroup = pointsAwardedPopup.gameObject.AddComponent<CanvasGroup>();
        }

        // Store original position
        Vector3 originalPosition = pointsAwardedPopup.transform.localPosition;
        Vector3 startPosition = originalPosition;
        Vector3 endPosition = originalPosition + popupMoveOffset;

        // Reset state
        popupObj.SetActive(true);
        canvasGroup.alpha = 0f;
        pointsAwardedPopup.transform.localPosition = startPosition;

        // Fade in and move up
        float elapsed = 0f;
        while (elapsed < popupFadeInDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / popupFadeInDuration;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            pointsAwardedPopup.transform.localPosition = Vector3.Lerp(startPosition, endPosition, t);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        pointsAwardedPopup.transform.localPosition = endPosition;

        // Hold for duration
        yield return new WaitForSeconds(popupDuration);

        // Fade out
        elapsed = 0f;
        while (elapsed < popupFadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / popupFadeOutDuration;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
            yield return null;
        }

        // Hide popup
        canvasGroup.alpha = 0f;
        popupObj.SetActive(false);
        pointsAwardedPopup.transform.localPosition = originalPosition;

        popupCoroutine = null;
    }
    #endregion

    #region Public Control Methods
    /// <summary>
    /// Manually refresh the score display
    /// </summary>
    public void RefreshScore()
    {
        FetchPlayerScore();
    }

    /// <summary>
    /// Enable/disable auto-refresh
    /// </summary>
    public void SetAutoRefresh(bool enable)
    {
        autoRefresh = enable;

        if (enable && refreshCoroutine == null)
        {
            refreshCoroutine = StartCoroutine(AutoRefreshScore());
        }
        else if (!enable && refreshCoroutine != null)
        {
            StopCoroutine(refreshCoroutine);
            refreshCoroutine = null;
        }
    }
    #endregion
}