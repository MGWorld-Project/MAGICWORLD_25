using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using PlayFab;
using PlayFab.ClientModels;

public class SocialMediaShare : MonoBehaviour
{
    private string facebookPageURL = "https://www.facebook.com/MagikWorlds";

    [Header("UI References")]
    public GameObject referralPanel;
    public GameObject[] uiButtons;

    [Header("Reward Settings")]
    [SerializeField] private int followReward = 20; // Points for following
    [SerializeField] private int shareReward = 30; // Points for sharing
    [SerializeField] private float rewardDelay = 4f; // Delay before awarding points

    [Header("Share Tracking")]
    [SerializeField] private bool enableShareTracking = true; // Track shares to prevent spam
    [SerializeField] private int maxSharesPerDay = 5; // Max shares per day

    // PlayFab keys for tracking
    private const string SHARE_FACEBOOK_KEY = "ShareFacebook";
    private const string SHARE_TWITTER_KEY = "ShareTwitter";
    private const string SHARE_WHATSAPP_KEY = "ShareWhatsApp";
    private const string SHARE_TELEGRAM_KEY = "ShareTelegram";
    private const string FOLLOW_FACEBOOK_KEY = "FollowFacebook";
    private const string FOLLOW_TWITTER_KEY = "FollowTwitter";
    private const string FOLLOW_LINKEDIN_KEY = "FollowLinkedIn";
    private const string FOLLOW_DISCORD_KEY = "FollowDiscord";
    private const string FOLLOW_YOUTUBE_KEY = "FollowYouTube";
    private const string DAILY_SHARES_KEY = "DailySharesCount";
    private const string LAST_SHARE_RESET_KEY = "LastShareReset";

    private bool isToggled = false;

    private void Start()
    {
        // Check if CreditSystem is available
        if (CreditSystem.Instance == null)
        {
            Debug.LogError("CreditSystem not found! Make sure it exists in the scene.");
        }

        // Reset daily share count if needed
        if (enableShareTracking)
        {
            CheckAndResetDailyShares();
        }
    }

    private void Update()
    {
        // Toggle UI buttons visibility
        foreach (var ui in uiButtons)
        {
            ui.SetActive(!isToggled);
        }
    }

    public void ToggleReferralPanel()
    {
        isToggled = !isToggled;
        referralPanel.SetActive(isToggled);
    }

    #region Social Media Follow Methods
    public void FollowOnFacebook()
    {
        string facebookPageURL = "https://www.facebook.com/MagikWorlds";
        Application.OpenURL(facebookPageURL);
        TrackAndReward(FOLLOW_FACEBOOK_KEY, followReward, "Facebook Follow", false);
    }

    public void FollowOnTwitter()
    {
        string twitterURL = "https://x.com/magicworlds3";
        Application.OpenURL(twitterURL);
        TrackAndReward(FOLLOW_TWITTER_KEY, followReward, "Twitter Follow", false);
    }

    public void FollowOnLinkedIn()
    {
        string linkedInURL = "https://www.linkedin.com/company/magic-worlds/";
        Application.OpenURL(linkedInURL);
        TrackAndReward(FOLLOW_LINKEDIN_KEY, followReward, "LinkedIn Follow", false);
    }

    public void JoinDiscord()
    {
        string discordURL = "https://discord.com/channels/985834046774972427/985834047433486377";
        Application.OpenURL(discordURL);
        TrackAndReward(FOLLOW_DISCORD_KEY, followReward, "Discord Join", false);
    }

    public void SubscribeOnYouTube()
    {
        string youtubeURL = "https://youtube.com/@magicworldstv?si=FHtkbuWJh5aYKmQy";
        Application.OpenURL(youtubeURL);
        TrackAndReward(FOLLOW_YOUTUBE_KEY, followReward, "YouTube Subscribe", false);
    }

    public void FollowOnSocials()
    {
        Application.OpenURL(facebookPageURL);
        TrackAndReward(FOLLOW_FACEBOOK_KEY, followReward, "Social Media Follow", false);
    }
    #endregion

    #region Social Media Share Methods
    public void ShareOnFacebook()
    {
        string gameURL = "https://magicworlds.itch.io/magic-world";
        string shareText = "I'm playing this awesome game! Join me now!";

        string facebookURL = "https://www.facebook.com/sharer/sharer.php?u=" + UnityWebRequest.EscapeURL(gameURL)
                            + "&quote=" + UnityWebRequest.EscapeURL(shareText);

        Application.OpenURL(facebookURL);
        TrackAndReward(SHARE_FACEBOOK_KEY, shareReward, "Facebook Share", true);
    }

    public void ShareOnTwitter()
    {
        string tweetText = "I'm playing this awesome game! Join me here:";
        string gameURL = "https://magicworlds.itch.io/magic-world";
        string twitterURL = "https://twitter.com/intent/tweet?text=" + UnityWebRequest.EscapeURL(tweetText)
                          + "&url=" + UnityWebRequest.EscapeURL(gameURL);

        Application.OpenURL(twitterURL);
        TrackAndReward(SHARE_TWITTER_KEY, shareReward, "Twitter Share", true);
    }

    public void ShareOnWhatsApp()
    {
        string gameURL = "https://magicworlds.itch.io/magic-world";
        string shareText = "I'm playing this awesome game! Join me now!";
        string message = UnityWebRequest.EscapeURL($"{shareText} {gameURL}");

        Application.OpenURL($"https://wa.me/?text={message}");
        TrackAndReward(SHARE_WHATSAPP_KEY, shareReward, "WhatsApp Share", true);
    }

    public void ShareOnTelegram()
    {
        string gameURL = "https://magicworlds.itch.io/magic-world";
        string shareText = "I'm playing this awesome game! Join me now!";

        Application.OpenURL($"https://t.me/share/url?url={gameURL}&text={UnityWebRequest.EscapeURL(shareText)}");
        TrackAndReward(SHARE_TELEGRAM_KEY, shareReward, "Telegram Share", true);
    }
    #endregion

    #region Share Tracking System
    /// <summary>
    /// Track and reward social media actions, preventing duplicates and spam
    /// </summary>
    private void TrackAndReward(string actionKey, int points, string reason, bool isShare)
    {
        if (!PlayFabClientAPI.IsClientLoggedIn())
        {
            Debug.LogWarning("Not logged in to PlayFab. Cannot track or reward.");
            return;
        }

        // Check if already completed (for follows) or daily limit (for shares)
        var request = new GetUserDataRequest
        {
            Keys = new List<string> { actionKey, DAILY_SHARES_KEY }
        };

        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                bool alreadyCompleted = false;
                int dailyShares = 0;

                // Check if action already completed (for follows)
                if (!isShare && result.Data != null && result.Data.ContainsKey(actionKey))
                {
                    alreadyCompleted = true;
                    Debug.Log($"Already completed: {reason}. No reward given.");
                    return;
                }

                // Check daily share limit (for shares)
                if (isShare && enableShareTracking)
                {
                    if (result.Data != null && result.Data.ContainsKey(DAILY_SHARES_KEY))
                    {
                        int.TryParse(result.Data[DAILY_SHARES_KEY].Value, out dailyShares);
                    }

                    if (dailyShares >= maxSharesPerDay)
                    {
                        Debug.LogWarning($"Daily share limit reached ({maxSharesPerDay}). No reward given.");
                        return;
                    }
                }

                // Award points after delay
                StartCoroutine(RewardPointsAfterDelayTracked(actionKey, points, reason, isShare, dailyShares));
            },
            error =>
            {
                Debug.LogError($"Failed to check action status: {error.GenerateErrorReport()}");
                // Award anyway on error (benefit of doubt)
                StartCoroutine(RewardPointsAfterDelay(points, reason));
            });
    }

    /// <summary>
    /// Reward points and update tracking data
    /// </summary>
    private IEnumerator RewardPointsAfterDelayTracked(string actionKey, int pointAmount, string reason, bool isShare, int currentDailyShares)
    {
        yield return new WaitForSeconds(rewardDelay);

        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.AddPoints(pointAmount, reason, success =>
            {
                if (success)
                {
                    Debug.Log($"✅ Awarded {pointAmount} points for {reason}");

                    // Update tracking data
                    var updateData = new Dictionary<string, string>();

                    if (!isShare)
                    {
                        // Mark follow action as completed (one-time only)
                        updateData[actionKey] = System.DateTime.UtcNow.ToString("o");
                    }
                    else if (enableShareTracking)
                    {
                        // Increment daily share count
                        updateData[DAILY_SHARES_KEY] = (currentDailyShares + 1).ToString();

                        // Also track individual share with timestamp
                        updateData[actionKey + "_Last"] = System.DateTime.UtcNow.ToString("o");
                    }

                    if (updateData.Count > 0)
                    {
                        PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest { Data = updateData },
                            result => Debug.Log($"Tracking data updated for {reason}"),
                            error => Debug.LogError($"Failed to update tracking: {error.GenerateErrorReport()}"));
                    }
                }
                else
                {
                    Debug.LogError($"❌ Failed to award points for {reason}");
                }
            });
        }
        else
        {
            Debug.LogError("CreditSystem.Instance is null! Cannot award points.");
        }
    }

    /// <summary>
    /// Check and reset daily share count
    /// </summary>
    private void CheckAndResetDailyShares()
    {
        var request = new GetUserDataRequest
        {
            Keys = new List<string> { LAST_SHARE_RESET_KEY, DAILY_SHARES_KEY }
        };

        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                System.DateTime now = System.DateTime.UtcNow;
                System.DateTime lastReset = System.DateTime.MinValue;

                if (result.Data != null && result.Data.ContainsKey(LAST_SHARE_RESET_KEY))
                {
                    System.DateTime.TryParse(result.Data[LAST_SHARE_RESET_KEY].Value, out lastReset);
                }

                // Reset if it's a new day
                if (now.Date > lastReset.Date)
                {
                    var updateData = new Dictionary<string, string>
                    {
                        { LAST_SHARE_RESET_KEY, now.ToString("o") },
                        { DAILY_SHARES_KEY, "0" }
                    };

                    PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest { Data = updateData },
                        success => Debug.Log("Daily share count reset"),
                        error => Debug.LogError($"Failed to reset daily shares: {error.GenerateErrorReport()}"));
                }
            },
            error => Debug.LogError($"Failed to check daily reset: {error.GenerateErrorReport()}"));
    }

    /// <summary>
    /// Get remaining shares today
    /// </summary>
    public void GetRemainingShares(System.Action<int> callback)
    {
        var request = new GetUserDataRequest { Keys = new List<string> { DAILY_SHARES_KEY } };

        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                int dailyShares = 0;
                if (result.Data != null && result.Data.ContainsKey(DAILY_SHARES_KEY))
                {
                    int.TryParse(result.Data[DAILY_SHARES_KEY].Value, out dailyShares);
                }

                int remaining = maxSharesPerDay - dailyShares;
                callback?.Invoke(remaining > 0 ? remaining : 0);
            },
            error =>
            {
                Debug.LogError($"Failed to get remaining shares: {error.GenerateErrorReport()}");
                callback?.Invoke(maxSharesPerDay);
            });
    }
    #endregion

    #region Basic Reward System (Fallback)
    private IEnumerator RewardPointsAfterDelay(int pointAmount, string reason)
    {
        yield return new WaitForSeconds(rewardDelay);

        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.AddPoints(pointAmount, reason, success =>
            {
                if (success)
                {
                    Debug.Log($"✅ Awarded {pointAmount} points for {reason}");
                }
                else
                {
                    Debug.LogError($"❌ Failed to award points for {reason}");
                }
            });
        }
        else
        {
            Debug.LogError("CreditSystem.Instance is null! Cannot award points.");
        }
    }
    #endregion

    #region Referral System
    public void CopyReferralLink()
    {
        string referralMessage = GetReferralMessage();
        GUIUtility.systemCopyBuffer = referralMessage;
        Debug.Log("✅ Referral link copied: " + referralMessage);

        // Optional: Award points for copying referral link (one-time)
        if (CreditSystem.Instance != null)
        {
            TrackAndReward("CopyReferral", 5, "Referral Link Copied", false);
        }
    }

    private string GetReferralMessage()
    {
        string userTag = PlayerPrefs.GetString(PlayerPrefsKey.USER_TAG.ToString(), "UnknownUser");
        string gameDownloadLink = "https://magicworlds.itch.io/magic-world";

        return $"Join me in Magic World! Sign up using my referral code: {userTag}\nDownload here: {gameDownloadLink}";
    }

    public void ShareReferralLink()
    {
        string referralMessage = GetReferralMessage();

        // Copy to clipboard (works on all platforms)
        GUIUtility.systemCopyBuffer = referralMessage;
        Debug.Log("✅ Referral link copied to clipboard");

        // Track and reward
        TrackAndReward("ReferralShare", 10, "Referral Share", true);
    }
    #endregion
}