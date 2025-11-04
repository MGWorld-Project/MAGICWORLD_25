using System;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

public class CreditSystem : MonoBehaviour
{
    public static CreditSystem Instance { get; private set; }

    #region Constants
    private const string DAILY_POINTS_KEY = "DailyPointsEarned";
    private const string DAILY_RESET_KEY = "LastDailyReset";
    private const string LAST_LOGIN_KEY = "LastLoginReward";
    private const string LAST_NORMAL_KEY = "LastNormalReward";
    private const string LAST_SPECIAL_KEY = "LastSpecialReward";
    private const string STATISTIC_NAME = "PlayerPointsStatistic";

    private const int LOGIN_POINTS = 50;
    private const int NORMAL_ACTIVITY_POINTS = 20;
    private const int SPECIAL_ACTIVITY_POINTS = 100;
    private const int MAX_DAILY_POINTS = 1000;

    private readonly TimeSpan LOGIN_COOLDOWN = TimeSpan.FromHours(24);
    private readonly TimeSpan NORMAL_COOLDOWN = TimeSpan.FromHours(1);
    private readonly TimeSpan SPECIAL_COOLDOWN = TimeSpan.FromHours(6);
    #endregion

    #region Events
    public event Action<int> OnPointsUpdated;
    public event Action<int, string> OnPointsAwarded;
    public event Action<int, string> OnPointsDeducted; // New event for deductions
    public event Action<string> OnCooldownActive;
    public event Action<string> OnDailyLimitReached;
    public event Action<string> OnError;
    #endregion

    private int cachedPoints = 0;
    private bool pointsLoaded = false;

    #region Unity Lifecycle
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        LoadPointsFromStatistic();
    }
    #endregion

    #region Public API
    public void GetPoints(Action<int> onSuccess, Action<string> onFailure = null)
    {
        if (pointsLoaded)
        {
            onSuccess?.Invoke(cachedPoints);
            return;
        }

        LoadPointsFromStatistic(onSuccess, onFailure);
    }

    public void ResetPoints(Action onSuccess = null, Action<string> onFailure = null)
    {
        UpdatePointsOnStatistic(0,
            () =>
            {
                Debug.Log("Points successfully reset to 0");
                onSuccess?.Invoke();
            },
            onFailure);
    }

    /// <summary>
    /// Deducts a specific amount of points from the player's balance
    /// </summary>
    public void DeductPoints(int amount, string reason = "Withdrawal", Action<bool> callback = null)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("Cannot deduct zero or negative points");
            callback?.Invoke(false);
            return;
        }

        GetPoints(currentPoints =>
        {
            if (currentPoints < amount)
            {
                Debug.LogWarning($"Insufficient points. Have {currentPoints}, need {amount}");
                callback?.Invoke(false);
                return;
            }

            int newTotal = currentPoints - amount;
            UpdatePointsOnStatistic(newTotal,
                () =>
                {
                    Debug.Log($"Deducted {amount} points for {reason}. New balance: {newTotal}");
                    OnPointsDeducted?.Invoke(amount, reason);
                    callback?.Invoke(true);
                },
                error =>
                {
                    Debug.LogError($"Failed to deduct points: {error}");
                    callback?.Invoke(false);
                });
        },
        error =>
        {
            Debug.LogError($"Failed to get current points for deduction: {error}");
            callback?.Invoke(false);
        });
    }

    /// <summary>
    /// Adds points directly (admin/bonus use)
    /// </summary>
    public void AddPoints(int amount, string reason = "Bonus", Action<bool> callback = null)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("Cannot add zero or negative points");
            callback?.Invoke(false);
            return;
        }

        GetPoints(currentPoints =>
        {
            int newTotal = currentPoints + amount;
            UpdatePointsOnStatistic(newTotal,
                () =>
                {
                    Debug.Log($"Added {amount} points for {reason}. New balance: {newTotal}");
                    OnPointsAwarded?.Invoke(amount, reason);
                    callback?.Invoke(true);
                },
                error =>
                {
                    Debug.LogError($"Failed to add points: {error}");
                    callback?.Invoke(false);
                });
        },
        error =>
        {
            Debug.LogError($"Failed to get current points for addition: {error}");
            callback?.Invoke(false);
        });
    }

    public void AwardLoginPoints(Action<bool> callback = null)
    {
        AwardPointsWithChecks(LAST_LOGIN_KEY, LOGIN_POINTS, LOGIN_COOLDOWN, "Login", callback);
    }

    public void AwardNormalActivityPoints(Action<bool> callback = null)
    {
        AwardPointsWithChecks(LAST_NORMAL_KEY, NORMAL_ACTIVITY_POINTS, NORMAL_COOLDOWN, "Normal Activity", callback);
    }

    public void AwardSpecialActivityPoints(Action<bool> callback = null)
    {
        AwardPointsWithChecks(LAST_SPECIAL_KEY, SPECIAL_ACTIVITY_POINTS, SPECIAL_COOLDOWN, "Special Activity", callback);
    }

    public void GetRemainingCooldown(string activityType, Action<TimeSpan> callback)
    {
        string key = GetKeyForActivity(activityType);
        TimeSpan cooldown = GetCooldownForActivity(activityType);

        if (key == null || cooldown == TimeSpan.Zero)
        {
            callback?.Invoke(TimeSpan.Zero);
            return;
        }

        var request = new GetUserDataRequest { Keys = new List<string> { key } };
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                DateTime lastTime = DateTime.MinValue;
                if (result.Data != null && result.Data.ContainsKey(key))
                {
                    DateTime.TryParse(result.Data[key].Value, out lastTime);
                }

                DateTime now = DateTime.UtcNow;
                TimeSpan elapsed = now - lastTime;
                TimeSpan remaining = cooldown - elapsed;

                callback?.Invoke(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
            },
            error =>
            {
                Debug.LogError($"Failed to get cooldown: {error.GenerateErrorReport()}");
                callback?.Invoke(TimeSpan.Zero);
            });
    }

    public void GetDailyPointsEarned(Action<int> callback)
    {
        CheckAndResetDaily(() =>
        {
            var request = new GetUserDataRequest { Keys = new List<string> { DAILY_POINTS_KEY } };
            PlayFabClientAPI.GetUserData(request,
                result =>
                {
                    int dailyPoints = 0;
                    if (result.Data != null && result.Data.ContainsKey(DAILY_POINTS_KEY))
                    {
                        int.TryParse(result.Data[DAILY_POINTS_KEY].Value, out dailyPoints);
                    }
                    callback?.Invoke(dailyPoints);
                },
                error =>
                {
                    Debug.LogError($"Failed to get daily points: {error.GenerateErrorReport()}");
                    callback?.Invoke(0);
                });
        });
    }
    #endregion

    #region Statistics Integration
    private void LoadPointsFromStatistic(Action<int> onSuccess = null, Action<string> onFailure = null)
    {
        var request = new GetPlayerStatisticsRequest
        {
            StatisticNames = new List<string> { STATISTIC_NAME }
        };

        PlayFabClientAPI.GetPlayerStatistics(request,
            result =>
            {
                int points = 0;

                if (result.Statistics != null)
                {
                    foreach (var stat in result.Statistics)
                    {
                        if (stat.StatisticName == STATISTIC_NAME)
                        {
                            points = stat.Value;
                            break;
                        }
                    }
                }

                cachedPoints = points;
                pointsLoaded = true;

                Debug.Log($"Loaded points from statistic: {points}");
                onSuccess?.Invoke(points);
            },
            error =>
            {
                string errorMsg = $"Failed to load points: {error.GenerateErrorReport()}";
                Debug.LogError(errorMsg);
                OnError?.Invoke(errorMsg);
                onFailure?.Invoke(errorMsg);
            });
    }

    private void UpdatePointsOnStatistic(int newTotal, Action onSuccess = null, Action<string> onFailure = null)
    {
        var request = new UpdatePlayerStatisticsRequest
        {
            Statistics = new List<StatisticUpdate>
            {
                new StatisticUpdate
                {
                    StatisticName = STATISTIC_NAME,
                    Value = newTotal
                }
            }
        };

        PlayFabClientAPI.UpdatePlayerStatistics(request,
            success =>
            {
                cachedPoints = newTotal;
                pointsLoaded = true;

                Debug.Log($"Points updated successfully! New total: {newTotal}");
                OnPointsUpdated?.Invoke(newTotal);
                onSuccess?.Invoke();
            },
            error =>
            {
                string errorMsg = $"Failed to update points: {error.GenerateErrorReport()}";
                Debug.LogError(errorMsg);
                OnError?.Invoke(errorMsg);
                onFailure?.Invoke(errorMsg);
            });
    }
    #endregion

    #region Internal Logic
    private void AwardPointsWithChecks(string cooldownKey, int pointsToAdd, TimeSpan cooldown, string activityName, Action<bool> callback)
    {
        CheckAndResetDaily(() =>
        {
            CheckDailyLimit(pointsToAdd, canAward =>
            {
                if (!canAward)
                {
                    string msg = $"Daily limit of {MAX_DAILY_POINTS} points reached. Cannot award {activityName} points.";
                    Debug.LogWarning(msg);
                    OnDailyLimitReached?.Invoke(activityName);
                    callback?.Invoke(false);
                    return;
                }

                CheckCooldown(cooldownKey, cooldown, isReady =>
                {
                    if (!isReady)
                    {
                        string msg = $"Cooldown active for {activityName}. Cannot award points yet.";
                        Debug.Log(msg);
                        OnCooldownActive?.Invoke(activityName);
                        callback?.Invoke(false);
                        return;
                    }

                    AwardPoints(cooldownKey, pointsToAdd, activityName, callback);
                });
            });
        });
    }

    private void CheckAndResetDaily(Action onComplete)
    {
        var request = new GetUserDataRequest { Keys = new List<string> { DAILY_RESET_KEY, DAILY_POINTS_KEY } };
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                DateTime now = DateTime.UtcNow;
                DateTime lastReset = DateTime.MinValue;

                if (result.Data != null && result.Data.ContainsKey(DAILY_RESET_KEY))
                {
                    DateTime.TryParse(result.Data[DAILY_RESET_KEY].Value, out lastReset);
                }

                if (now.Date > lastReset.Date)
                {
                    var updateData = new Dictionary<string, string>
                    {
                        { DAILY_RESET_KEY, now.ToString("o") },
                        { DAILY_POINTS_KEY, "0" }
                    };

                    PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest { Data = updateData },
                        success =>
                        {
                            Debug.Log("Daily points reset for new day");
                            onComplete?.Invoke();
                        },
                        error =>
                        {
                            Debug.LogError($"Failed to reset daily points: {error.GenerateErrorReport()}");
                            onComplete?.Invoke();
                        });
                }
                else
                {
                    onComplete?.Invoke();
                }
            },
            error =>
            {
                Debug.LogError($"Failed to check daily reset: {error.GenerateErrorReport()}");
                onComplete?.Invoke();
            });
    }

    private void CheckDailyLimit(int pointsToAdd, Action<bool> callback)
    {
        var request = new GetUserDataRequest { Keys = new List<string> { DAILY_POINTS_KEY } };
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                int dailyPoints = 0;
                if (result.Data != null && result.Data.ContainsKey(DAILY_POINTS_KEY))
                {
                    int.TryParse(result.Data[DAILY_POINTS_KEY].Value, out dailyPoints);
                }

                bool canAward = (dailyPoints + pointsToAdd) <= MAX_DAILY_POINTS;
                callback?.Invoke(canAward);
            },
            error =>
            {
                Debug.LogError($"Failed to check daily limit: {error.GenerateErrorReport()}");
                callback?.Invoke(true);
            });
    }

    private void CheckCooldown(string key, TimeSpan cooldown, Action<bool> callback)
    {
        var request = new GetUserDataRequest { Keys = new List<string> { key } };
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                DateTime now = DateTime.UtcNow;
                DateTime lastTime = DateTime.MinValue;

                if (result.Data != null && result.Data.ContainsKey(key))
                {
                    DateTime.TryParse(result.Data[key].Value, out lastTime);
                }

                bool isReady = (now - lastTime) >= cooldown;
                callback?.Invoke(isReady);
            },
            error =>
            {
                Debug.LogError($"Failed to check cooldown: {error.GenerateErrorReport()}");
                callback?.Invoke(false);
            });
    }

    private void AwardPoints(string cooldownKey, int pointsToAdd, string activityName, Action<bool> callback)
    {
        DateTime now = DateTime.UtcNow;

        GetPoints(currentPoints =>
        {
            var request = new GetUserDataRequest { Keys = new List<string> { DAILY_POINTS_KEY } };
            PlayFabClientAPI.GetUserData(request,
                result =>
                {
                    int currentDailyPoints = 0;
                    if (result.Data != null && result.Data.ContainsKey(DAILY_POINTS_KEY))
                    {
                        int.TryParse(result.Data[DAILY_POINTS_KEY].Value, out currentDailyPoints);
                    }

                    int newDailyPoints = currentDailyPoints + pointsToAdd;

                    var updateData = new Dictionary<string, string>
                    {
                        { cooldownKey, now.ToString("o") },
                        { DAILY_POINTS_KEY, newDailyPoints.ToString() }
                    };

                    PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest { Data = updateData },
                        success =>
                        {
                            int newTotal = currentPoints + pointsToAdd;
                            UpdatePointsOnStatistic(newTotal,
                                () =>
                                {
                                    Debug.Log($"Awarded {pointsToAdd} points for {activityName}. Total: {newTotal}, Daily: {newDailyPoints}/{MAX_DAILY_POINTS}");
                                    OnPointsAwarded?.Invoke(pointsToAdd, activityName);
                                    callback?.Invoke(true);
                                },
                                error =>
                                {
                                    callback?.Invoke(false);
                                });
                        },
                        error =>
                        {
                            Debug.LogError($"Failed to update cooldown: {error.GenerateErrorReport()}");
                            callback?.Invoke(false);
                        });
                },
                error =>
                {
                    Debug.LogError($"Failed to get daily points: {error.GenerateErrorReport()}");
                    callback?.Invoke(false);
                });
        });
    }

    private string GetKeyForActivity(string activityType)
    {
        return activityType.ToLower() switch
        {
            "login" => LAST_LOGIN_KEY,
            "normal" => LAST_NORMAL_KEY,
            "special" => LAST_SPECIAL_KEY,
            _ => null
        };
    }

    private TimeSpan GetCooldownForActivity(string activityType)
    {
        return activityType.ToLower() switch
        {
            "login" => LOGIN_COOLDOWN,
            "normal" => NORMAL_COOLDOWN,
            "special" => SPECIAL_COOLDOWN,
            _ => TimeSpan.Zero
        };
    }
    #endregion
}