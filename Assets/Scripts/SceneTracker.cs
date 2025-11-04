using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTracker : MonoBehaviour
{
    public string sceneName; // Auto-detect scene
    public Text playerCountText; // Unity UI Text to show player count

    void Start()
    {
        // Get the current scene name
        sceneName = SceneManager.GetActiveScene().name;

        // Tag the player in the scene segment
        UpdateSceneVisit(sceneName);

        // Get the player count in the segment
        Invoke("GetPlayerCountInSegment", 2f); // Add a delay for PlayFab to update
    }

    void UpdateSceneVisit(string scene)
    {
        var request = new UpdatePlayerStatisticsRequest
        {
            Statistics = new System.Collections.Generic.List<StatisticUpdate>
            {
                new StatisticUpdate
                {
                    StatisticName = "SceneVisit",
                    Value = SceneToInt(scene)
                }
            }
        };

        PlayFabClientAPI.UpdatePlayerStatistics(request, OnSuccess, OnError);
    }

    int SceneToInt(string scene)
    {
        switch (scene)
        {
            case "Farmworld": return 1;
            case "Cityworld": return 2;
            case "Vibeworld": return 3;
            default: return 0;
        }
    }

    void OnSuccess(UpdatePlayerStatisticsResult result)
    {
        Debug.Log("Player tagged in segment for scene: " + sceneName);
    }

    void OnError(PlayFabError error)
    {
        Debug.LogError("Error updating statistic: " + error.GenerateErrorReport());
    }

    void GetPlayerCountInSegment()
    {
        var request = new GetLeaderboardRequest
        {
            StatisticName = "SceneVisit",
            StartPosition = 0,
            MaxResultsCount = 100
        };

        PlayFabClientAPI.GetLeaderboard(request, OnLeaderboardSuccess, OnError);
    }

    void OnLeaderboardSuccess(GetLeaderboardResult result)
    {
        int playerCount = 0;

        foreach (var entry in result.Leaderboard)
        {
            if (entry.StatValue == SceneToInt(sceneName))
            {
                playerCount++;
            }
        }

        // Show the player count in Unity UI
        // playerCountText.text = "Players in " + sceneName + ": " + playerCount.ToString();
    }
}
