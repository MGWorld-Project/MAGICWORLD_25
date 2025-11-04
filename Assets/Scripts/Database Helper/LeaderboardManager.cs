using PlayFab;
using PlayFab.ClientModels;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LeaderboardManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject leaderboardEntryPrefab;
    public Transform leaderboardContainer;

    [Header("Settings")]
    [SerializeField] private bool autoRefreshOnScoreUpdate = true;
    [SerializeField] private float refreshDelay = 1.5f;
    [SerializeField] private int maxEntries = 10;

    public static LeaderboardManager Instance;

    private const string STATISTIC_NAME = "PlayerPointsStatistic"; // Match CreditSystem
    private bool isRefreshing = false;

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

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.OnPointsUpdated += OnPlayerPointsUpdated;
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (CreditSystem.Instance != null)
        {
            CreditSystem.Instance.OnPointsUpdated -= OnPlayerPointsUpdated;
        }
    }

    private void Start()
    {
        Debug.Log("LeaderboardManager initialized");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "HUB")
        {
            GameObject containerObj = GameObject.Find("PositionHolder");
            if (containerObj != null)
            {
                leaderboardContainer = containerObj.transform;
                StartCoroutine(OnLoadLeaderboard());
            }
            else
            {
                Debug.LogError("PositionHolder not found in HUB scene!");
            }
        }
    }

    private IEnumerator OnLoadLeaderboard()
    {
        yield return new WaitForSeconds(refreshDelay);
        FetchLeaderboard();
        Debug.Log("Leaderboard fetched on scene load");
    }

    #region Leaderboard Fetching
    /// <summary>
    /// Fetches and displays the leaderboard using Client API
    /// </summary>
    public void FetchLeaderboard()
    {
        if (isRefreshing)
        {
            Debug.Log("Leaderboard refresh already in progress...");
            return;
        }

        if (leaderboardContainer == null)
        {
            Debug.LogWarning("Leaderboard container not assigned. Cannot display leaderboard.");
            return;
        }

        isRefreshing = true;

        var request = new GetLeaderboardRequest
        {
            StatisticName = STATISTIC_NAME,
            StartPosition = 0,
            MaxResultsCount = maxEntries
        };

        PlayFabClientAPI.GetLeaderboard(request, OnLeaderboardFetched, OnLeaderboardFetchFailed);
    }

    private void OnLeaderboardFetched(GetLeaderboardResult result)
    {
        Debug.Log($"Leaderboard fetched successfully! {result.Leaderboard.Count} entries found.");

        // Clear existing entries
        foreach (Transform child in leaderboardContainer)
        {
            Destroy(child.gameObject);
        }

        // Populate new entries
        int entriesProcessed = 0;
        for (int i = 0; i < result.Leaderboard.Count; i++)
        {
            var entry = result.Leaderboard[i];
            GameObject entryObject = Instantiate(leaderboardEntryPrefab, leaderboardContainer);
            LeaderboardEntry leaderboardEntry = entryObject.GetComponent<LeaderboardEntry>();

            if (leaderboardEntry != null)
            {
                // Fetch the username or display name for the player
                FetchUsernameOrDisplayName(entry.PlayFabId, (name) =>
                {
                    leaderboardEntry.SetData(entry.Position + 1, name, entry.StatValue);
                    entriesProcessed++;

                    // Mark refresh as complete when all entries are processed
                    if (entriesProcessed >= result.Leaderboard.Count)
                    {
                        isRefreshing = false;
                    }
                });
            }
            else
            {
                Debug.LogError("LeaderboardEntry component not found on prefab!");
                entriesProcessed++;
            }
        }

        // If no entries, mark as complete immediately
        if (result.Leaderboard.Count == 0)
        {
            isRefreshing = false;
        }
    }

    private void FetchUsernameOrDisplayName(string playFabId, Action<string> callback)
    {
        var request = new GetAccountInfoRequest
        {
            PlayFabId = playFabId
        };

        PlayFabClientAPI.GetAccountInfo(request, result =>
        {
            if (result.AccountInfo != null)
            {
                // Check if Username is available
                if (!string.IsNullOrEmpty(result.AccountInfo.Username))
                {
                    callback(result.AccountInfo.Username);
                }
                // Fallback to DisplayName if Username is not available
                else if (result.AccountInfo.TitleInfo != null && !string.IsNullOrEmpty(result.AccountInfo.TitleInfo.DisplayName))
                {
                    callback(result.AccountInfo.TitleInfo.DisplayName);
                }
                else
                {
                    Debug.LogWarning($"Neither Username nor DisplayName found for PlayFabId: {playFabId}");
                    callback("Unknown Player");
                }
            }
            else
            {
                Debug.LogWarning($"AccountInfo not found for PlayFabId: {playFabId}");
                callback("Unknown Player");
            }
        }, error =>
        {
            Debug.LogError($"Failed to fetch account info for PlayFabId: {playFabId}. Error: {error.GenerateErrorReport()}");
            callback("Unknown Player");
        });
    }

    private void OnLeaderboardFetchFailed(PlayFabError error)
    {
        Debug.LogError("Failed to fetch leaderboard: " + error.GenerateErrorReport());
        isRefreshing = false;
    }
    #endregion

    #region Event Handlers
    /// <summary>
    /// Called when player points are updated in CreditSystem
    /// </summary>
    private void OnPlayerPointsUpdated(int newScore)
    {
        Debug.Log($"Player points updated to {newScore}. Leaderboard will auto-refresh.");

        // Refresh leaderboard if in HUB scene and auto-refresh is enabled
        if (autoRefreshOnScoreUpdate && leaderboardContainer != null)
        {
            StartCoroutine(DelayedRefresh());
        }
    }

    private IEnumerator DelayedRefresh()
    {
        yield return new WaitForSeconds(0.5f); // Small delay to ensure PlayFab updates
        FetchLeaderboard();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Manually refresh the leaderboard display
    /// </summary>
    public void RefreshLeaderboard()
    {
        FetchLeaderboard();
    }

    /// <summary>
    /// Check if leaderboard is currently visible/active
    /// </summary>
    public bool IsLeaderboardActive()
    {
        return leaderboardContainer != null && leaderboardContainer.gameObject.activeInHierarchy;
    }
    #endregion
}