using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System;
using TMPro;
using Newtonsoft.Json;
using System.Collections.Generic;

public class DailyLoginTrackerWithHistory : MonoBehaviour
{
    private string loginDatesKey = "LoginDates"; // Key for storing the array of login dates
    public TextMeshProUGUI loginStreakText; // Reference to the UI text element for displaying the streak

    private void Start()
    {
        // Check if the player is logged in
        if (PlayFabClientAPI.IsClientLoggedIn())
        {
            TrackDailyLogin();
        }
        else
        {
            Debug.LogError("Player is not logged in.");
        }
    }

    private void TrackDailyLogin()
    {
        // Fetch the player's data to get the last login date and streak
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), OnUserDataFetched, OnError);
    }

    private void OnUserDataFetched(GetUserDataResult result)
    {
        DateTime currentDate = DateTime.UtcNow.Date; // Get the current date in UTC

        List<DateTime> loginDates = new List<DateTime>();

        // Deserialize existing login dates if any
        if (result.Data != null && result.Data.ContainsKey(loginDatesKey))
        {
            try
            {
                loginDates = JsonConvert.DeserializeObject<List<DateTime>>(result.Data[loginDatesKey].Value);
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to deserialize login dates: {e.Message}");
            }
        }

        // Add today's date if not already present
        if (!loginDates.Contains(currentDate))
        {
            loginDates.Add(currentDate);
            UpdatePlayerData(loginDatesKey, JsonConvert.SerializeObject(loginDates));
        }

        DisplayLoginHistory(loginDates);
    }

    private void UpdatePlayerData(string key, string value)
    {
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { key, value }
            },
            Permission = UserDataPermission.Public // You can set appropriate permission level
        };
        PlayFabClientAPI.UpdateUserData(request, OnDataUpdated, OnError);
    }

    private void OnDataUpdated(UpdateUserDataResult result)
    {
        Debug.Log("Player data updated successfully.");
    }

    private void OnError(PlayFabError error)
    {
        Debug.LogError("Error: " + error.GenerateErrorReport());
    }

    private void DisplayLoginHistory(List<DateTime> loginDates)
    {
        if (loginDates != null && loginDates.Count > 0)
        {
            loginStreakText.text = $"Login History: {string.Join(", ", loginDates)}";
            Debug.Log($"Login History: {string.Join(", ", loginDates)}");
        }
        else
        {
            Debug.LogWarning("No login history found.");
            loginStreakText.text = "Login History: None";
        }
    }
}