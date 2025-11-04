using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine.UI;

public class AIRequestManager : MonoBehaviour
{
    public AIResponseHandler aiResponseHandler;
    public string apiUrl = "https://flowise-2-0.onrender.com/api/v1/prediction/cf6a8c2f-fe7d-4841-a18d-9e67a0209b43";
    public playerInputManager inputManager;
    public bl_MiniMap bl_MiniMap;
    public TMP_InputField flowiseInputField;
    public Image loadImage;

    [Header("Navigation Components")]
    public AIWaypointNavigator waypointNavigator;
    public NPCManager npcManager;
    public Transform playerTransform;

    [Header("Request Events")]
    public UnityEngine.Events.UnityEvent OnRequestSending;
    public UnityEngine.Events.UnityEvent OnRequestSuccess;
    public UnityEngine.Events.UnityEvent OnRequestError;
    public UnityEngine.Events.UnityEvent OnNavigationCommandDetected;

    [Header("Settings")]
    public bool handleNavigationDirectly = true;
    public bool showDebugLogs = true;

    private void Start()
    {
        // Auto-find navigation components if not assigned
        if (waypointNavigator == null)
            waypointNavigator = GetComponent<AIWaypointNavigator>();

        if (npcManager == null)
            npcManager = GetComponent<NPCManager>();

        if (aiResponseHandler == null)
            aiResponseHandler = GetComponent<AIResponseHandler>();

        // Find player if not assigned
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTransform = playerObj.transform;
        }

        if (bl_MiniMap == null)
        {
            Debug.LogWarning("Null Input");
            return;
        }
        SetInputManagerState(false);

        // Hide loading text at the start
        if (loadImage != null)
        {
            loadImage.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        SetInputManagerState(false);
    }

    private void OnDisable()
    {
        SetInputManagerState(true);
    }

    public void EnableInputMan()
    {
        SetInputManagerState(true);
    }

    private void SetInputManagerState(bool state)
    {
        if (bl_MiniMap != null)
        {
            bl_MiniMap.GetComponent<bl_MiniMap>().enabled = state;
            Debug.Log($"Input manager {(state ? "enabled" : "disabled")}");
        }
        else
        {
            Debug.LogError("Input manager reference not set!");
        }
    }

    public void OnFlowiseSendButtonPressed()
    {
        if (flowiseInputField != null)
        {
            string userMessage = flowiseInputField.text;
            if (!string.IsNullOrEmpty(userMessage))
            {
                // Process navigation BEFORE sending to AI
                ProcessNavigationCommand(userMessage);

                // Then send to AI for conversation
                SendUserRequest(userMessage);
            }
        }
        else
        {
            Debug.LogWarning("Flowise Input Field or AI Request Manager is not assigned.");
        }
    }

    public void OnSendButtonPressed()
    {
        if (!string.IsNullOrEmpty(flowiseInputField.text))
        {
            string userMessage = flowiseInputField.text;

            if (showDebugLogs)
                Debug.Log($"[AIRequestManager] User input: {userMessage}");

            // Trigger request sending event
            OnRequestSending?.Invoke();

            // FIRST: Check for navigation commands directly
            bool navigationHandled = ProcessNavigationCommand(userMessage);

            // THEN: Send to AI for response (regardless of navigation)
            SendUserRequest(userMessage);

            flowiseInputField.text = string.Empty; // Clear input after sending

            if (loadImage != null)
            {
                loadImage.gameObject.SetActive(true);
            }
        }
    }

    /// <summary>
    /// Process navigation commands directly from user input
    /// </summary>
    private bool ProcessNavigationCommand(string userInput)
    {
        if (!handleNavigationDirectly) return false;

        if (showDebugLogs)
            Debug.Log($"[AIRequestManager] Checking for navigation in: {userInput}");

        // Method 1: Try waypoint navigator
        if (waypointNavigator != null)
        {
            bool handled = waypointNavigator.ParseNavigationCommand(userInput, playerTransform);

            if (handled)
            {
                Debug.Log($"[AIRequestManager] ✓ Navigation command executed: {userInput}");

                // Trigger navigation detected event
                OnNavigationCommandDetected?.Invoke();

                // Optional: Show feedback in UI
                if (aiResponseHandler != null && aiResponseHandler.aiResponseText != null)
                {
                    aiResponseHandler.aiResponseText.text = "I'll take you there. Follow me!";
                }

                return true;
            }
            else
            {
                if (showDebugLogs)
                    Debug.Log("[AIRequestManager] No navigation pattern found in input");
            }
        }
        else
        {
            Debug.LogWarning("[AIRequestManager] AIWaypointNavigator not assigned!");
        }

        // Method 2: Check for basic follow/stop commands
        string lowerInput = userInput.ToLower();

        if (lowerInput.Contains("follow me") || lowerInput.Contains("come with me"))
        {
            if (npcManager != null)
            {
                npcManager.FollowPlayer();
                Debug.Log("[AIRequestManager] ✓ Follow command executed");
                return true;
            }
        }
        else if (lowerInput.Contains("stop following") || lowerInput.Contains("stay here"))
        {
            if (npcManager != null)
            {
                npcManager.StopFollow();
                Debug.Log("[AIRequestManager] ✓ Stop follow command executed");
                return true;
            }
        }

        return false;
    }

    public void SendUserRequest(string question)
    {
        StartCoroutine(SendRequestCoroutine(question));
        if (loadImage != null)
        {
            loadImage.gameObject.SetActive(true);
        }
    }

    IEnumerator SendRequestCoroutine(string question)
    {
        string jsonPayload = $"{{\"question\": \"{question}\"}}";
        byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonPayload);

        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(jsonBytes);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // For development only - remove in production
            request.certificateHandler = new ForceAcceptCertificate();

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Trigger success event
                OnRequestSuccess?.Invoke();

                // Pass the original user input along with the AI response
                if (aiResponseHandler != null)
                {
                    // Store the original question for reference
                    aiResponseHandler.lastUserInput = question;
                    aiResponseHandler.ProcessAIResponse(request.downloadHandler.text);
                }

                // Hide loading
                if (loadImage != null)
                {
                    loadImage.gameObject.SetActive(false);
                }
            }
            else
            {
                Debug.LogError($"API Error: {request.error}");

                // Trigger error event
                OnRequestError?.Invoke();

                // Hide loading
                if (loadImage != null)
                {
                    loadImage.gameObject.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// Test navigation directly (for debugging)
    /// </summary>
    [ContextMenu("Test Navigation Commands")]
    public void TestNavigationCommands()
    {
        Debug.Log("=== Testing Navigation Commands ===");

        if (waypointNavigator == null)
        {
            Debug.LogError("AIWaypointNavigator not assigned!");
            return;
        }

        var locations = waypointNavigator.GetAllLocationNames();
        Debug.Log($"Available locations: {string.Join(", ", locations)}");

        // Test various command formats
        string[] testCommands = {
            "take me to class",
            "go to library",
            "navigate to cafeteria",
            "where is the gym"
        };

        foreach (string cmd in testCommands)
        {
            Debug.Log($"Testing: '{cmd}'");
            bool handled = ProcessNavigationCommand(cmd);
            Debug.Log($"Result: {(handled ? "✓ Handled" : "✗ Not handled")}");
        }
    }

    // Temporary certificate handler (development only)
    public class ForceAcceptCertificate : CertificateHandler
    {
        protected override bool ValidateCertificate(byte[] certificateData) => true;
    }
}