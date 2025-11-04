using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using UnityEngine.SceneManagement;

public class DailyLoginRewards : MonoBehaviour
{
    [Header("UI References")]
    public Image[] rewardIcons; // UI images for each day's reward
    public Button claimButton;
    public Button doubleClaimButton; // Will be disabled for now
    public TextMeshProUGUI tokenText;
    public TextMeshProUGUI timerText; // Optional: Shows time until next reset
    public Slider progressBar;
    public GameObject loginPrompt; // Optional: Shows when not logged in

    [Header("Reward Settings")]
    private int[] tokenRewards = { 50, 100, 200, 300, 400, 700, 1500 }; // Rewards for each day

    private const string LAST_CLAIM_KEY = "LastStreakClaim";
    private const string STREAK_KEY = "LoginStreak";
    private const int RESET_HOUR = 1; // 1 AM reset time

    private int currentDay = 0;
    private int streakCount = 0;
    private bool hasClaimedToday = false;
    private bool isLoggedIn = false;

    private void OnEnable()
    {
        // Hide double claim button
        if (doubleClaimButton != null)
            doubleClaimButton.gameObject.SetActive(false);

        CheckPlayFabLogin();
    }

    private void Start()
    {
        StartCoroutine(UpdateTimerRoutine());
    }

    /// <summary>
    /// Check if player is logged into PlayFab
    /// </summary>
    private void CheckPlayFabLogin()
    {
        if (PlayFabClientAPI.IsClientLoggedIn())
        {
            isLoggedIn = true;

            CheckStreakStatus();
        }
        else
        {
            isLoggedIn = false;

            claimButton.interactable = false;
            tokenText.text = "Please log in to claim rewards";
            Debug.LogWarning("Player not logged into PlayFab");
        }
    }

    /// <summary>
    /// Check the player's current streak status
    /// </summary>
    private void CheckStreakStatus()
    {
        var request = new GetUserDataRequest
        {
            Keys = new List<string> { LAST_CLAIM_KEY, STREAK_KEY }
        };

        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                DateTime now = DateTime.UtcNow;
                DateTime lastClaim = DateTime.MinValue;
                DateTime todayReset = GetTodayResetTime();
                DateTime yesterdayReset = GetYesterdayResetTime();

                // Get last claim time
                if (result.Data != null && result.Data.ContainsKey(LAST_CLAIM_KEY))
                {
                    DateTime.TryParse(result.Data[LAST_CLAIM_KEY].Value, out lastClaim);
                }

                // Get current streak
                if (result.Data != null && result.Data.ContainsKey(STREAK_KEY))
                {
                    int.TryParse(result.Data[STREAK_KEY].Value, out streakCount);
                }

                // Check if already claimed today (after today's reset)
                if (lastClaim >= todayReset)
                {
                    hasClaimedToday = true;
                    currentDay = Mathf.Min(streakCount - 1, 6); // 0-indexed for UI
                    UpdateUI(false);
                    Debug.Log("Already claimed today's reward");
                    return;
                }

                // Check if streak is broken (didn't claim yesterday)
                if (lastClaim < yesterdayReset && lastClaim != DateTime.MinValue)
                {
                    // Streak broken - reset to day 1
                    streakCount = 0;
                    Debug.Log("Streak broken - resetting to Day 1");
                }

                hasClaimedToday = false;
                currentDay = Mathf.Min(streakCount, 6); // 0-indexed for UI
                UpdateUI(true);
            },
            error =>
            {
                Debug.LogError($"Failed to check streak status: {error.GenerateErrorReport()}");
                // Default to day 1 on error
                streakCount = 0;
                currentDay = 0;
                hasClaimedToday = false;
                UpdateUI(true);
            });
    }

    /// <summary>
    /// Update the UI based on current streak status
    /// </summary>
    private void UpdateUI(bool canClaim)
    {
        // Update day icons
        for (int i = 0; i < rewardIcons.Length; i++)
        {
            if (i < currentDay)
            {
                // Already claimed days - dim them
                rewardIcons[i].color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            }
            else if (i == currentDay)
            {
                // Current day - highlight
                rewardIcons[i].color = Color.white;
            }
            else
            {
                // Future days - slightly dim
                rewardIcons[i].color = new Color(1f, 1f, 1f, 0.6f);
            }
        }

        // Update progress bar
        progressBar.value = (currentDay + 1) / 7f;

        // Update text
        int displayDay = currentDay + 1;
        int rewardAmount = tokenRewards[currentDay];

        if (hasClaimedToday)
        {
            tokenText.text = $"Day {displayDay} Claimed! Come back after 1 AM";
            claimButton.interactable = false;
        }
        else
        {
            tokenText.text = $"Day {displayDay} - Claim {rewardAmount} Points!";
            claimButton.interactable = canClaim && isLoggedIn;
        }
    }

    /// <summary>
    /// Claim the daily streak reward
    /// </summary>
    public void ClaimReward()
    {
        if (!isLoggedIn)
        {
            Debug.LogWarning("Cannot claim - not logged in");
            return;
        }

        if (hasClaimedToday)
        {
            Debug.LogWarning("Already claimed today");
            return;
        }

        claimButton.interactable = false;
        int points = tokenRewards[currentDay];

        // Award points through CreditSystem
        CreditSystem.Instance.AddPoints(points, $"Day {currentDay + 1} Login Streak",
            success =>
            {
                if (success)
                {
                    // Update streak data
                    streakCount++;

                    // Loop back to day 1 after day 7
                    if (streakCount > 7)
                        streakCount = 1;

                    DateTime now = DateTime.UtcNow;
                    var updateData = new Dictionary<string, string>
                    {
                        { LAST_CLAIM_KEY, now.ToString("o") },
                        { STREAK_KEY, streakCount.ToString() }
                    };

                    PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest { Data = updateData },
                        result =>
                        {
                            Debug.Log($"Streak reward claimed! Day {streakCount}, Points: {points}");
                            hasClaimedToday = true;
                            currentDay = Mathf.Min(streakCount - 1, 6);
                            UpdateUI(false);

                            // Optional: Show success message
                            tokenText.text = $"✅ {points} Points Claimed!";

                            // Auto close after 2 seconds (optional)
                            StartCoroutine(AutoCloseAfterDelay(2f));
                        },
                        error =>
                        {
                            Debug.LogError($"Failed to update streak data: {error.GenerateErrorReport()}");
                            claimButton.interactable = true;
                        });
                }
                else
                {
                    Debug.LogError("Failed to award points");
                    claimButton.interactable = true;
                }
            });
    }

    /// <summary>
    /// Get today's reset time (1 AM UTC)
    /// </summary>
    private DateTime GetTodayResetTime()
    {
        DateTime now = DateTime.UtcNow;
        DateTime resetTime = new DateTime(now.Year, now.Month, now.Day, RESET_HOUR, 0, 0, DateTimeKind.Utc);

        // If it's before 1 AM, the reset time is still yesterday's 1 AM
        if (now.Hour < RESET_HOUR)
            resetTime = resetTime.AddDays(-1);

        return resetTime;
    }

    /// <summary>
    /// Get yesterday's reset time (1 AM UTC)
    /// </summary>
    private DateTime GetYesterdayResetTime()
    {
        return GetTodayResetTime().AddDays(-1);
    }

    /// <summary>
    /// Get time until next reset
    /// </summary>
    private TimeSpan GetTimeUntilReset()
    {
        DateTime now = DateTime.UtcNow;
        DateTime nextReset = GetTodayResetTime().AddDays(1);
        return nextReset - now;
    }

    /// <summary>
    /// Update timer display (optional)
    /// </summary>
    private IEnumerator UpdateTimerRoutine()
    {
        while (true)
        {
            if (timerText != null && hasClaimedToday)
            {
                TimeSpan timeUntil = GetTimeUntilReset();
                timerText.text = $"Next reward in: {timeUntil.Hours:D2}:{timeUntil.Minutes:D2}:{timeUntil.Seconds:D2}";
            }

            yield return new WaitForSeconds(1f);
        }
    }

    /// <summary>
    /// Auto close panel after delay (optional)
    /// </summary>
    private IEnumerator AutoCloseAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        CloseReward();
    }

    public void CloseReward()
    {
        SceneManager.LoadScene("character select");
    }

    /// <summary>
    /// Double claim - disabled for now
    /// </summary>
    public void DoubleClaim()
    {
        Debug.Log("Double claim not available yet");
        // Future implementation for watching ads, etc.
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
    }
}