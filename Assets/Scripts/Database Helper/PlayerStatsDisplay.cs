using UnityEngine;
using TMPro;
using System;

/// <summary>
/// Displays comprehensive player statistics including available points, 
/// lifetime withdrawn, and total accumulated points
/// </summary>
public class PlayerStatsDisplay : MonoBehaviour
{
    [Header("UI Text References")]
    [SerializeField] private TextMeshProUGUI availablePointsText;
    [SerializeField] private TextMeshProUGUI lifetimeWithdrawnText;
    [SerializeField] private TextMeshProUGUI totalAccumulatedText;
    [SerializeField] private TextMeshProUGUI dailyProgressText;
    [SerializeField] private TextMeshProUGUI dailyLimitText;

    [Header("Display Settings")]
    [SerializeField] private bool useThousandsSeparator = true;
    [SerializeField] private string pointsLabel = "Available Points";
    [SerializeField] private string withdrawnLabel = "Lifetime Withdrawn";
    [SerializeField] private string accumulatedLabel = "Total Earned";
    [SerializeField] private string dailyProgressLabel = "Today's Progress";
    [SerializeField] private Color positiveColor = Color.green;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color maxedColor = Color.red;

    [Header("Auto-Refresh")]
    [SerializeField] private bool autoRefresh = true;
    [SerializeField] private float refreshInterval = 5f;

    private const string LIFETIME_WITHDRAWN_KEY = "LifetimeWithdrawn";
    private const string TOTAL_ACCUMULATED_KEY = "TotalAccumulated";
    private const int MAX_DAILY_POINTS = 1000;

    private int lifetimeWithdrawn = 0;
    private int totalAccumulated = 0;
    private float nextRefreshTime = 0f;

    #region Unity Lifecycle
    private void Start()
    {
        // Load lifetime stats
        LoadLifetimeStats();

        // Subscribe to events
        SubscribeToEvents();

        // Initial display update
        UpdateAllDisplays();

        // Set next refresh time
        nextRefreshTime = Time.time + refreshInterval;
    }

    private void Update()
    {
        if (autoRefresh && Time.time >= nextRefreshTime)
        {
            UpdateAllDisplays();
            nextRefreshTime = Time.time + refreshInterval;
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }
    #endregion

    #region Event Management
    private void SubscribeToEvents()
    {
        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.OnPointsUpdated += OnPointsChanged;
            CreditSystem.Instance.OnPointsAwarded += OnPointsAwarded;
            CreditSystem.Instance.OnPointsDeducted += OnPointsDeducted;
        }
    }

    private void UnsubscribeFromEvents()
    {
        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.OnPointsUpdated -= OnPointsChanged;
            CreditSystem.Instance.OnPointsAwarded -= OnPointsAwarded;
            CreditSystem.Instance.OnPointsDeducted -= OnPointsDeducted;
        }
    }

    private void OnPointsChanged(int newTotal)
    {
        UpdateAvailablePointsDisplay(newTotal);
    }

    private void OnPointsAwarded(int pointsAwarded, string activityName)
    {
        // Update total accumulated when points are earned
        totalAccumulated += pointsAwarded;
        SaveLifetimeStats();
        UpdateTotalAccumulatedDisplay();
        UpdateDailyProgressDisplay();
    }

    private void OnPointsDeducted(int pointsDeducted, string reason)
    {
        // If reason is withdrawal, update lifetime withdrawn
        if (reason.ToLower().Contains("withdrawal") || reason.ToLower().Contains("claim"))
        {
            lifetimeWithdrawn += pointsDeducted;
            SaveLifetimeStats();
            UpdateLifetimeWithdrawnDisplay();
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Manually refresh all displays
    /// </summary>
    public void RefreshAllDisplays()
    {
        UpdateAllDisplays();
    }

    /// <summary>
    /// Reset all lifetime statistics (admin/testing only)
    /// </summary>
    public void ResetAllStats()
    {
        lifetimeWithdrawn = 0;
        totalAccumulated = 0;
        SaveLifetimeStats();
        UpdateAllDisplays();
        Debug.Log("All lifetime stats reset");
    }

    /// <summary>
    /// Get current stats as formatted string for debug/logging
    /// </summary>
    public string GetStatsString()
    {
        return $"Stats - Available: {GetFormattedNumber(GetCurrentPoints())}, " +
               $"Withdrawn: {GetFormattedNumber(lifetimeWithdrawn)}, " +
               $"Total Earned: {GetFormattedNumber(totalAccumulated)}";
    }
    #endregion

    #region Private Methods - Display Updates
    private void UpdateAllDisplays()
    {
        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.GetPoints(
                onSuccess: (points) =>
                {
                    UpdateAvailablePointsDisplay(points);
                },
                onFailure: (error) =>
                {
                    Debug.LogError($"Failed to fetch points: {error}");
                }
            );
        }

        UpdateLifetimeWithdrawnDisplay();
        UpdateTotalAccumulatedDisplay();
        UpdateDailyProgressDisplay();
        UpdateDailyLimitDisplay();
    }

    private void UpdateAvailablePointsDisplay(int points)
    {
        if (availablePointsText == null) return;

        string formattedPoints = GetFormattedNumber(points);
        availablePointsText.text = $"{pointsLabel}: {formattedPoints}";

        // Optional: Color based on amount
        if (points >= 1000)
            availablePointsText.color = positiveColor;
        else if (points >= 500)
            availablePointsText.color = warningColor;
        else
            availablePointsText.color = Color.white;
    }

    private void UpdateLifetimeWithdrawnDisplay()
    {
        if (lifetimeWithdrawnText == null) return;

        string formattedWithdrawn = GetFormattedNumber(lifetimeWithdrawn);
        lifetimeWithdrawnText.text = $"{withdrawnLabel}: {formattedWithdrawn}";
    }

    private void UpdateTotalAccumulatedDisplay()
    {
        if (totalAccumulatedText == null) return;

        string formattedAccumulated = GetFormattedNumber(totalAccumulated);
        totalAccumulatedText.text = $"{accumulatedLabel}: {formattedAccumulated}";
    }

    private void UpdateDailyProgressDisplay()
    {
        if (dailyProgressText == null || CreditSystem.Instance == null) return;

        CreditSystem.Instance.GetDailyPointsEarned((dailyPoints) =>
        {
            string formattedDaily = GetFormattedNumber(dailyPoints);
            string formattedMax = GetFormattedNumber(MAX_DAILY_POINTS);
            dailyProgressText.text = $"{dailyProgressLabel}: {formattedDaily}/{formattedMax}";

            // Color based on progress
            float percentage = (float)dailyPoints / MAX_DAILY_POINTS;
            if (percentage >= 1f)
                dailyProgressText.color = maxedColor;
            else if (percentage >= 0.75f)
                dailyProgressText.color = warningColor;
            else
                dailyProgressText.color = positiveColor;
        });
    }

    private void UpdateDailyLimitDisplay()
    {
        if (dailyLimitText == null) return;

        string formattedMax = GetFormattedNumber(MAX_DAILY_POINTS);
        dailyLimitText.text = $"Daily Limit: {formattedMax}";
    }
    #endregion

    #region Private Methods - Lifetime Stats
    private void LoadLifetimeStats()
    {
        lifetimeWithdrawn = PlayerPrefs.GetInt(LIFETIME_WITHDRAWN_KEY, 0);
        totalAccumulated = PlayerPrefs.GetInt(TOTAL_ACCUMULATED_KEY, 0);

        Debug.Log($"Loaded lifetime stats - Withdrawn: {lifetimeWithdrawn}, Accumulated: {totalAccumulated}");
    }

    private void SaveLifetimeStats()
    {
        PlayerPrefs.SetInt(LIFETIME_WITHDRAWN_KEY, lifetimeWithdrawn);
        PlayerPrefs.SetInt(TOTAL_ACCUMULATED_KEY, totalAccumulated);
        PlayerPrefs.Save();
    }

    private int GetCurrentPoints()
    {
        int points = 0;
        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.GetPoints(
                onSuccess: (p) => points = p,
                onFailure: null
            );
        }
        return points;
    }
    #endregion

    #region Utility Methods
    private string GetFormattedNumber(int number)
    {
        if (useThousandsSeparator)
        {
            return number.ToString("N0");
        }
        return number.ToString();
    }

    /// <summary>
    /// Calculate percentage of daily limit used
    /// </summary>
    public void GetDailyProgressPercentage(Action<float> callback)
    {
        if (CreditSystem.Instance == null)
        {
            callback?.Invoke(0f);
            return;
        }

        CreditSystem.Instance.GetDailyPointsEarned((dailyPoints) =>
        {
            float percentage = (float)dailyPoints / MAX_DAILY_POINTS * 100f;
            callback?.Invoke(percentage);
        });
    }

    /// <summary>
    /// Check if daily limit is reached
    /// </summary>
    public void IsDailyLimitReached(Action<bool> callback)
    {
        if (CreditSystem.Instance == null)
        {
            callback?.Invoke(false);
            return;
        }

        CreditSystem.Instance.GetDailyPointsEarned((dailyPoints) =>
        {
            callback?.Invoke(dailyPoints >= MAX_DAILY_POINTS);
        });
    }
    #endregion
}