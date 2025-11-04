using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

public class CreditManager : MonoBehaviour
{
    public int tokenCount; // Total player tokens
    public TextMeshProUGUI tokenCountText;
    private Coroutine tokenCoroutine;
    private int startingTokens; // Tokens at the start of a task
    public int score;
    private bool isTaskRunning = false; // Flag to track if the task is running
    public GameObject playerPref;
    bool playvisible;

    private void Start()
    {
        playerPref = GameObject.Find("READY PLAYER 1"); // Find and assign the GameObject
        if (playerPref == null)
        {
            Debug.LogError("READY PLAYER 1 GameObject not found in the scene.");
        }
        InitializeScene();
        StopTask();
        playvisible = false;
       
        // Ensure leaderboard updates before changing scenes
    }
    private void FindPlayerPref()
    {
        playerPref = GameObject.Find("READY PLAYER 1");
        if (playerPref != null)
        {
            Debug.Log("READY PLAYER 1 found and assigned to playerPref.");
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }


    private void Update()
    {
        if (playerPref == null) // Only search if not found
        {
            FindPlayerPref();
        }
        if (playerPref.activeSelf && !playvisible)
        {
            InitializeScene();
            playvisible = true;
        }
    }

    private void OnSceneUnloaded(Scene currentScene)
    {
        Debug.Log($"Scene {currentScene.name} is unloading. Saving player score...");
        SaveAndUpdateLeaderboard();
    }

    private void InitializeScene()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        Debug.Log("Scene Loaded: " + currentScene.name + " from CreditManager");

        score = PlayerPrefs.GetInt(PlayerPrefsKey.TotalCredits.ToString());
        Debug.Log("Total Credits: " + score);

        if (PlayfabManager.Instance.loginSuccessful)
        {
            tokenCountText = GameObject.Find("tokenPriceText")?.GetComponent<TextMeshProUGUI>();
            if (tokenCountText != null)
            {
                tokenCountText.text = "Tokens Earned: " + score;
                Debug.Log("Token Earned: " + score);
            }
        }
    }

    public void AddToken(int amount)
    {
        tokenCount += amount;
        score += amount;
        PlayerPrefs.SetInt(PlayerPrefsKey.TotalCredits.ToString(), score);

        if (tokenCountText != null)
        {
            tokenCountText.text = "Token Earned: " + score;
        }

        Debug.Log("Token Earned: " + tokenCount);
    }

    public void AddTokenForReferral(int amount)
    {
      //  LeaderboardManager.Instance.UpdatePlayerScore(amount);

        tokenCount += amount;
        score += amount;
        PlayerPrefs.SetInt(PlayerPrefsKey.TotalCredits.ToString(), score);

        Debug.Log("Token Earned: " + tokenCount);
    }

    public void StartTask()
    {
        if (!isTaskRunning)
        {
            isTaskRunning = true;
            startingTokens = tokenCount; // Save initial token count
            tokenCoroutine = StartCoroutine(TokenEarningRoutine());
            Debug.Log("Task started. Initial Tokens: $" + startingTokens);
        }
    }

    public void StopTask()
    {
        if (isTaskRunning)
        {
            isTaskRunning = false;

            if (tokenCoroutine != null)
            {
                StopCoroutine(tokenCoroutine);
                tokenCoroutine = null;
            }

            SaveAndUpdateLeaderboard();
        }
    }

    private void SaveAndUpdateLeaderboard()
    {
        int totalEarnedTokens = tokenCount - startingTokens;
        if (totalEarnedTokens > 0)
        {
            //LeaderboardManager.Instance.UpdatePlayerScore(totalEarnedTokens);
            Debug.Log($"Task stopped. Earned {totalEarnedTokens} tokens. Sending to leaderboard...");
        }
        startingTokens = 0;
    }

    private IEnumerator TokenEarningRoutine()
    {
        while (isTaskRunning)
        {
            yield return new WaitForSeconds(10f);
            AddToken(1);
        }
    }
}
































// using UnityEngine;
// using TMPro;
// using System.Collections;
// using UnityEngine.SceneManagement;

// public class CreditManager : MonoBehaviour
// {
//     public int tokenCount; // Total player tokens
//     public TextMeshProUGUI tokenCountText;
//     private Coroutine tokenCoroutine;
//     private int startingTokens; // Tokens at the start of a task
//     public int score;
//     private bool isTaskRunning = false; // Flag to track if the task is running
//     public GameObject playerPref;
//     bool playvisible;
//     private string lastSceneName;

//     private void Start()
//     {
//         // Call the method to initialize the scene-related logic
//         InitializeScene();
//         StopTask();
//         playvisible = false;
//         lastSceneName = SceneManager.GetActiveScene().name;
//     }

//     private void Update()
//     {
//         if (playerPref.activeSelf && !playvisible)
//         {
//             InitializeScene();
//             playvisible = true;
//         }

//         // Check if the scene has changed
//         if (SceneManager.GetActiveScene().name != lastSceneName)
//         {
//             lastSceneName = SceneManager.GetActiveScene().name;
//             UpdatePlayerScoreOnSceneChange();
//         }
//     }

//     private void InitializeScene()
//     {
//         Scene currentScene = SceneManager.GetActiveScene();
//         Debug.Log("Scene Loaded: " + currentScene.name + " from CreditManager");

//         score = PlayerPrefs.GetInt(PlayerPrefsKey.TotalCredits.ToString());
//         Debug.Log("Total Credits: " + score);

//         if (PlayfabManager.Instance.loginSuccessful)
//         {
//             tokenCountText = GameObject.Find("tokenPriceText")?.GetComponent<TextMeshProUGUI>();
//             if (tokenCountText != null)
//             {
//                 tokenCountText.text = "Tokens Earned: " + score;
//                 Debug.Log("Token Earned: " + score);
//             }
//         }
//         else
//         {
//             tokenCountText = GameObject.Find("tokenPriceText")?.GetComponent<TextMeshProUGUI>();
//             if (tokenCountText != null)
//             {
//                 tokenCountText.text = "";
//             }
//         }
//     }

//     public void OnLoginTask()
//     {
//         TextMeshProUGUI loginRewardText = GameObject.Find("executingTask(Txt)")?.GetComponent<TextMeshProUGUI>();
//         if (loginRewardText != null)
//         {
//             loginRewardText.text = "Token Earned From Logging In : +1";
//         }
//         AddToken(1);
//     }

//     public void AddToken(int amount)
//     {
//         tokenCount += amount;
//         score += tokenCount;
//         PlayerPrefs.SetInt(PlayerPrefsKey.TotalCredits.ToString(), score);

//         if (tokenCountText != null)
//         {
//             tokenCountText.text = "Token Earned: " + score;
//         }

//         Debug.Log("Token Earned: " + tokenCount);

//         // Only update leaderboard if the task is NOT running or a scene change is detected
//         if (!isTaskRunning || SceneManager.GetActiveScene().name != lastSceneName)
//         {
//             Debug.Log("Updating leaderboard as task is not running or scene changed.");
//             Debug.Log("Amount is = "+amount);
//             FindObjectOfType<LeaderboardManager>()?.UpdatePlayerScore(amount);
//         }
//     }

//     private void UpdatePlayerScoreOnSceneChange()
//     {
//         FindObjectOfType<LeaderboardManager>()?.UpdatePlayerScore(score);
//         Debug.Log("Scene changed. Updated leaderboard with score: " + score);
//     }

//     public void StartTask()
//     {
//         if (!isTaskRunning)
//         {
//             isTaskRunning = true;
//             startingTokens = tokenCount;
//             tokenCoroutine = StartCoroutine(TokenEarningRoutine());
//             Debug.Log("Task started. Initial Tokens: " + startingTokens);
//         }
//     }

//     public void StopTask()
//     {
//         if (isTaskRunning)
//         {
//             isTaskRunning = false;

//             if (tokenCoroutine != null)
//             {
//                 StopCoroutine(tokenCoroutine);
//                 tokenCoroutine = null;
//             }

//             int totalEarnedTokens = tokenCount - startingTokens;
//             FindObjectOfType<LeaderboardManager>()?.UpdatePlayerScore(totalEarnedTokens);
//             Debug.Log($"Task stopped. Earned {totalEarnedTokens} tokens. Sending to leaderboard...");
//             startingTokens = 0;
//         }
//     }

//     private IEnumerator TokenEarningRoutine()
//     {
//         while (isTaskRunning)
//         {
//             yield return new WaitForSeconds(25f);
//             AddToken(1);
//         }
//     }
// }
