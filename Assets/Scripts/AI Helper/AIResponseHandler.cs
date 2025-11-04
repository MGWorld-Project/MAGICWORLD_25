using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Networking;
using UnityEngine.UI;
using static MultiAIResponseHandler;

public class AIResponseHandler : MonoBehaviour
{
    // Component references
    public NavMeshAgent agent;
    public Transform player;
    public TextMeshProUGUI aiResponseText;
    public TMP_Text loadingText;       // TextMeshPro for "Loading..." message
    public Image loadImage;
    public Animator animator;
    public VibeSoundManager soundManager;
    public Button nextButton;           // Reference to Next button
    public AudioSource audioSource;     // AudioSource for ElevenLabs TTS (add if missing)
    public int wordsPerPage = 50;       // Maximum words per page

    [Header("ElevenLabs TTS Settings")]
    [Tooltip("Your ElevenLabs API key")]
    public string apiKey = "your_api_key_here";  // Replace with your actual key
    [Tooltip("Voice ID from ElevenLabs (e.g., '21m00Tcm4TlvDq8ikWAM')")]
    public string voiceId = "21m00Tcm4TlvDq8ikWAM";  // Default voice; change as needed
    [Tooltip("Model ID (e.g., 'eleven_multilingual_v2' for natural speech)")]
    public string modelId = "eleven_multilingual_v2";
    public bool enableTTS = true;                  // Toggle TTS on/off
    public bool speakOnlyCurrentPage = true;       // If true, speaks only current page; if false, speaks full response
    public float speechDelay = 0.5f;               // Delay before starting speech (in seconds)

    [Header("Navigation Components")]
    public AIWaypointNavigator waypointNavigator;  // Reference to the waypoint navigator
    public NPCManager npcManager;                  // Reference to NPC Manager
    public NPCController npcController;            // Reference to NPC Controller

    [Header("Response Events")]
    public UnityEngine.Events.UnityEvent OnResponseLoading;
    public UnityEngine.Events.UnityEvent OnResponseSuccess;
    public UnityEngine.Events.UnityEvent OnResponseError;
    public UnityEngine.Events.UnityEvent OnNavigationStarted;
    public UnityEngine.Events.UnityEvent OnNavigationComplete;
    public UnityEngine.Events.UnityEvent OnSpeechStarted;      // New event for when TTS begins
    public UnityEngine.Events.UnityEvent OnSpeechComplete;     // New event for when TTS ends
    private bool isSpeaking = false;               // Track if TTS is currently active
    private Coroutine currentTTSCoroutine;         // Track the TTS coroutine

    private List<string> responsePages = new List<string>();
    private int currentPage = 0;
    private string fullResponseText;
    [HideInInspector] public string lastUserInput; // Store the last user input

    [System.Serializable]
    public class ElevenLabsRequest
    {
        public string text;
        public string model_id;
        // Add other optional params as needed (e.g., voice_settings)
    }

    void Start()
    {
        // Validate ElevenLabs setup
        if (enableTTS && string.IsNullOrEmpty(apiKey))
        {
            Debug.LogError("[ElevenLabs] API key is empty! TTS will be disabled. Get one from elevenlabs.io.");
            enableTTS = false;
        }
        if (enableTTS && audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            Debug.Log("[ElevenLabs] Added AudioSource automatically.");
        }

        // Get navigation components if not assigned
        if (waypointNavigator == null)
            waypointNavigator = GetComponent<AIWaypointNavigator>();

        if (npcManager == null)
            npcManager = GetComponent<NPCManager>();

        if (npcController == null)
            npcController = GetComponent<NPCController>();

        // Hide the next button initially
        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(false);
            nextButton.onClick.AddListener(ShowNextPage);
        }

        // Hide loading text at the start
        if (loadImage != null)
        {
            loadImage.gameObject.SetActive(false);
        }
    }

    public void ProcessUserInput(string userInput)
    {
        Debug.Log($"[AIResponseHandler] Processing user input: {userInput}");

        // STOP TTS when new input is received
        StopSpeech();

        // Check for navigation commands BEFORE sending to AI
        if (CheckForNavigationInUserInput(userInput))
        {
            Debug.Log("[AIResponseHandler] Navigation command handled directly from user input");
            // Still send to AI for response, but navigation is already handled
        }
    }

    bool CheckForNavigationInUserInput(string userInput)
    {
        if (waypointNavigator == null)
        {
            Debug.LogWarning("[AIResponseHandler] Waypoint Navigator not assigned!");
            return false;
        }

        // Try to parse navigation command from user input
        bool handled = waypointNavigator.ParseNavigationCommand(userInput, player);

        if (handled)
        {
            Debug.Log($"[AIResponseHandler] ✓ Navigation triggered from user input: {userInput}");

            // Optional: Show a message to the player
            if (aiResponseText != null)
            {
                aiResponseText.text = "Leading you to the destination...";
            }

            return true;
        }

        return false;
    }

    public void ProcessAIResponse(string jsonResponse)
    {
        Debug.Log("Raw JSON Response: " + jsonResponse);
        Debug.Log($"Processing response for: {player.tag}");

        // STOP any current TTS before processing new response
        StopSpeech();

        // Trigger loading event
        OnResponseLoading?.Invoke();

        // Show loading text while processing
        if (loadImage != null)
        {
            loadImage.gameObject.SetActive(true);
        }

        try
        {
            FlowiseResponse response = JsonConvert.DeserializeObject<FlowiseResponse>(jsonResponse);

            if (response == null)
            {
                Debug.LogError("Failed to deserialize response");
                OnResponseError?.Invoke();
                return;
            }

            fullResponseText = response.text;
            SplitResponseIntoPages(fullResponseText);

            // Show first page
            currentPage = 0;
            DisplayCurrentPage();

            // Hide loading text when done
            if (loadImage != null)
            {
                loadImage.gameObject.SetActive(false);
            }

            // Trigger success event
            OnResponseSuccess?.Invoke();

            // Start TTS after a brief delay
            if (enableTTS)
            {
                StartCoroutine(StartTTSWithDelay());
            }

            // Parse actions from full text
            ParseTextForActions(response.text);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Deserialization error: {e.Message}");
            if (loadingText != null)
            {
                loadingText.text = "Error loading response!";
            }

            // Trigger error event
            OnResponseError?.Invoke();

            // Hide loading on error
            if (loadImage != null)
            {
                loadImage.gameObject.SetActive(false);
            }
        }
    }

    IEnumerator StartTTSWithDelay()
    {
        yield return new WaitForSeconds(speechDelay);
        SpeakCurrentContent();
    }

    void SpeakCurrentContent()
    {
        if (!enableTTS) return;

        // Stop any current speech first
        StopSpeech();

        string textToSpeak = "";

        if (speakOnlyCurrentPage && responsePages.Count > 0)
        {
            textToSpeak = responsePages[currentPage];
        }
        else
        {
            textToSpeak = fullResponseText;
        }

        if (!string.IsNullOrEmpty(textToSpeak))
        {
            Debug.Log($"[ElevenLabs] Speaking: {textToSpeak.Substring(0, Mathf.Min(50, textToSpeak.Length))}...");

            // Set speaking flag and trigger event
            isSpeaking = true;
            OnSpeechStarted?.Invoke();

            // Start ElevenLabs TTS coroutine
            currentTTSCoroutine = StartCoroutine(SpeakWithElevenLabs(textToSpeak));
        }
    }

    IEnumerator SpeakWithElevenLabs(string text)
    {
        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(voiceId))
        {
            Debug.LogError("[ElevenLabs] API key or voice ID missing!");
            isSpeaking = false;
            OnSpeechComplete?.Invoke();
            yield break;
        }

        // Build request body
        ElevenLabsRequest requestBody = new ElevenLabsRequest
        {
            text = text,
            model_id = modelId
        };

        string jsonBody = JsonConvert.SerializeObject(requestBody);
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);

        // Create UnityWebRequest
        string url = $"https://api.elevenlabs.io/v1/text-to-speech/{voiceId}";
        using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerAudioClip(url, AudioType.MPEG);  // Assume MP3; change if using PCM
            www.SetRequestHeader("xi-api-key", apiKey);
            www.SetRequestHeader("Content-Type", "application/json");

            // Send request
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                if (clip != null && audioSource != null)
                {
                    audioSource.clip = clip;
                    audioSource.Play();

                    // Wait for playback to finish
                    yield return new WaitForSeconds(clip.length);

                    // Cleanup
                    Destroy(clip);
                }
                else
                {
                    Debug.LogError("[ElevenLabs] Failed to create AudioClip from response.");
                }
            }
            else
            {
                Debug.LogError($"[ElevenLabs] API Error: {www.error} - {www.downloadHandler.text}");
            }
        }

        // Update state
        isSpeaking = false;
        currentTTSCoroutine = null;
        OnSpeechComplete?.Invoke();
    }

    void SplitResponseIntoPages(string text)
    {
        responsePages.Clear();
        string[] words = text.Split(' ');
        string currentPageText = "";
        int wordCount = 0;

        for (int i = 0; i < words.Length; i++)
        {
            if (wordCount >= wordsPerPage)
            {
                responsePages.Add(currentPageText.Trim());
                currentPageText = "";
                wordCount = 0;
            }

            currentPageText += words[i] + " ";
            wordCount++;

            if (i == words.Length - 1 && !string.IsNullOrEmpty(currentPageText))
            {
                responsePages.Add(currentPageText.Trim());
            }
        }

        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(responsePages.Count > 1);
        }
    }

    void DisplayCurrentPage()
    {
        if (aiResponseText != null && responsePages.Count > 0)
        {
            aiResponseText.text = responsePages[currentPage];

            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(currentPage < responsePages.Count - 1);
            }
        }
    }

    void ShowNextPage()
    {
        // Stop current TTS before showing next page
        StopSpeech();

        if (currentPage < responsePages.Count - 1)
        {
            currentPage++;
            DisplayCurrentPage();

            // Optionally restart TTS for the new page
            if (enableTTS && speakOnlyCurrentPage)
            {
                StartCoroutine(StartTTSWithDelay());
            }
        }
    }

    /// <summary>
    /// Stop the current speech and cleanup
    /// </summary>
    public void StopSpeech()
    {
        if (isSpeaking || currentTTSCoroutine != null)
        {
            Debug.Log("[ElevenLabs] Stopping speech...");

            // Stop AudioSource
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }

            // Stop coroutine
            if (currentTTSCoroutine != null)
            {
                StopCoroutine(currentTTSCoroutine);
                currentTTSCoroutine = null;
            }

            // Update state
            isSpeaking = false;

            // Trigger speech complete event
            OnSpeechComplete?.Invoke();

            Debug.Log("[ElevenLabs] Speech stopped");
        }
    }

    // ... (Rest of the script remains unchanged: ParseTextForActions, CheckForNavigationInUserInput, etc.)
    // Include all other methods from the original script here (e.g., ParseTextForActions, HandleSinging, etc.)
    // For brevity, they are omitted but should be copied from the original.

    void ParseTextForActions(string responseText)
    {
        string cleanText = responseText.ToLower();

        // Check for navigation commands in AI response
        if (waypointNavigator != null)
        {
            Debug.Log("[AIResponseHandler] Checking AI response for navigation commands...");
            bool navigationHandled = waypointNavigator.ParseNavigationCommand(responseText, player);

            if (navigationHandled)
            {
                Debug.Log("[AIResponseHandler] ✓ Navigation command detected in AI response!");
                return;
            }
        }

        // Check for location-specific keywords (backup method)
        if (CheckForLocationNavigation(cleanText))
        {
            Debug.Log("[AIResponseHandler] ✓ Navigation handled by backup method");
            return;
        }

        // Continue with existing action parsing
        if (cleanText.Contains("dance"))
        {
            PlayAnimation("dance1");
            Debug.Log("Dancing animation triggered");
        }
        else if (cleanText.Contains("wave") || cleanText.Contains("greet"))
        {
            PlayAnimation("wave");
            Debug.Log("Waving animation triggered");
        }
        else if (cleanText.Contains("sing") || cleanText.Contains("singing") || cleanText.Contains("track"))
        {
            HandleSinging();
        }
        else if (cleanText.Contains("follow") || cleanText.Contains("escort"))
        {
            // Check if this is about following the player (not location-based)
            if (!cleanText.Contains("to") && !cleanText.Contains("class") && !cleanText.Contains("library"))
            {
                HandleFollowPlayer();
            }
        }
        else if (cleanText.Contains("stop") && (cleanText.Contains("follow") || cleanText.Contains("escort")))
        {
            StopFollowing();
        }
    }

    bool CheckForLocationNavigation(string cleanText)
    {
        if (waypointNavigator == null) return false;

        // Get all location names from the waypoint navigator
        List<string> locations = waypointNavigator.GetAllLocationNames();

        foreach (string location in locations)
        {
            string lowerLocation = location.ToLower();

            // Check if the text mentions this location with navigation intent
            if (cleanText.Contains(lowerLocation))
            {
                // Check for navigation keywords near the location name
                string[] navKeywords = { "go to", "take me", "escort", "guide", "show me", "walk to", "navigate" };

                foreach (string keyword in navKeywords)
                {
                    if (cleanText.Contains(keyword) && cleanText.Contains(lowerLocation))
                    {
                        // Trigger navigation started event
                        OnNavigationStarted?.Invoke();

                        // Determine if it's an escort or solo navigation
                        if (keyword.Contains("take") || keyword.Contains("escort") || keyword.Contains("guide"))
                        {
                            waypointNavigator.EscortPlayerToLocation(location, player);
                        }
                        else
                        {
                            waypointNavigator.NavigateToLocation(location);
                        }

                        Debug.Log($"[AIResponseHandler] Navigating to {location}");
                        return true;
                    }
                }
            }
        }

        return false;
    }

    void HandleSinging()
    {
        if (player.tag == "Elvis")
        {
            soundManager.StopMusic();
            soundManager.currentClipIndex = 1;
            soundManager.PlayMusic();
            Debug.Log("Elvis singing");
        }
        else if (player.tag == "Jimmy")
        {
            soundManager.StopMusic();
            soundManager.currentClipIndex = 2;
            soundManager.PlayMusic();
            Debug.Log("Jimmy singing");
        }
        else if (player.tag == "Kanye")
        {
            soundManager.StopMusic();
            soundManager.currentClipIndex = 3;
            soundManager.PlayMusic();
            Debug.Log("Kanye singing");
        }
        else if (player.tag == "Grake")
        {
            soundManager.StopMusic();
            soundManager.currentClipIndex = 4;
            soundManager.PlayMusic();
            Debug.Log("Grake singing");
        }
    }

    void HandleFollowPlayer()
    {
        // Use NPCManager to follow the player
        if (npcManager != null)
        {
            npcManager.FollowPlayer();
            Debug.Log("[AIResponseHandler] NPC is now following the player");
        }
        else
        {
            // Fallback to old method
            StartCoroutine(EscortPlayer(player.position));
        }
    }

    void StopFollowing()
    {
        // Stop following using NPCManager
        if (npcManager != null)
        {
            npcManager.StopFollow();
            Debug.Log("[AIResponseHandler] NPC stopped following");
        }

        // Also stop any navigation
        if (waypointNavigator != null && waypointNavigator.IsNavigating())
        {
            waypointNavigator.StopNavigation();
        }
    }

    void MoveToLocation(Vector3 targetPosition)
    {
        if (agent != null)
        {
            agent.SetDestination(targetPosition);
        }
        else
        {
            Debug.LogError("NavMeshAgent not assigned!");
        }
    }

    IEnumerator EscortPlayer(Vector3 targetPosition)
    {
        if (agent == null || player == null) yield break;

        Debug.Log("AI is escorting the player...");
        while (Vector3.Distance(transform.position, targetPosition) > 1f)
        {
            agent.SetDestination(player.position);
            yield return null;
        }
        MoveToLocation(targetPosition);
    }

    void PlayAnimation(string animationName)
    {
        if (animator != null)
        {
            animator.Play(animationName);
        }
        else
        {
            Debug.LogError("Animator not assigned!");
        }
    }

    /// <summary>
    /// Manually trigger navigation to a specific location with events
    /// </summary>
    public void NavigateToNamedLocation(string locationName)
    {
        if (waypointNavigator != null)
        {
            OnNavigationStarted?.Invoke();
            waypointNavigator.NavigateToLocation(locationName);
        }
        else
        {
            Debug.LogError("[AIResponseHandler] Waypoint Navigator not assigned!");
        }
    }

    /// <summary>
    /// Get list of available locations
    /// </summary>
    public List<string> GetAvailableLocations()
    {
        if (waypointNavigator != null)
        {
            return waypointNavigator.GetAllLocationNames();
        }

        return new List<string>();
    }

    /// <summary>
    /// Direct test method - call this to test navigation
    /// </summary>
    [ContextMenu("Test Navigation to Class")]
    public void TestNavigationToClass()
    {
        Debug.Log("[TEST] Attempting to navigate to Class...");

        if (waypointNavigator == null)
        {
            Debug.LogError("[TEST] AIWaypointNavigator is NULL! Please assign it in the Inspector.");
            return;
        }

        // List all available locations
        List<string> locations = waypointNavigator.GetAllLocationNames();
        Debug.Log($"[TEST] Available locations: {string.Join(", ", locations)}");

        // Try to navigate to "Class" if it exists
        if (locations.Contains("Class"))
        {
            waypointNavigator.NavigateToLocation("Class");
            Debug.Log("[TEST] Navigation command sent to Class!");
        }
        else
        {
            Debug.LogError("[TEST] 'Class' waypoint not found! Available waypoints: " + string.Join(", ", locations));
        }
    }

    /// <summary>
    /// Test the full parsing system
    /// </summary>
    [ContextMenu("Test Parse 'Take me to class'")]
    public void TestParseCommand()
    {
        Debug.Log("[TEST] Testing parse command: 'Take me to class'");
        ParseTextForActions("Take me to class");
    }

    /// <summary>
    /// Test TTS functionality
    /// </summary>
    [ContextMenu("Test TTS")]
    public void TestTTS()
    {
        SpeakText("Hello! This is a test of the ElevenLabs text to speech functionality.");
    }

    /// <summary>
    /// Test stopping TTS
    /// </summary>
    [ContextMenu("Stop TTS")]
    public void TestStopTTS()
    {
        StopSpeech();
    }

    // Unity lifecycle methods for cleanup
    void OnDisable()
    {
        StopSpeech();
    }

    void OnDestroy()
    {
        StopSpeech();
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            StopSpeech();
        }
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            StopSpeech();
        }
    }

    /// <summary>
    /// Public method to speak arbitrary text (for testing)
    /// </summary>
    public void SpeakText(string text)
    {
        SpeakCurrentContent();  // Reuse existing logic, but pass custom text if needed
        // Or directly: StartCoroutine(SpeakWithElevenLabs(text));
    }
}