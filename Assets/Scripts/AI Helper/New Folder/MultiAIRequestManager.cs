// MultiAIRequestManager.cs
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;

public class MultiAIRequestManager : MonoBehaviour
{
    [System.Serializable]
    public class AIEndpoint
    {
        public string aiID;
        public AIProfile profile;
        public bool isActive = true;
    }

    public List<AIEndpoint> activeEndpoints = new List<AIEndpoint>();

    [System.Serializable]
    public class AIRequest
    {
        public string aiID;
        public string question;
        public System.Action<string> callback;
    }

    private Queue<AIRequest> requestQueue = new Queue<AIRequest>();
    private bool isProcessing = false;

    public void QueueRequest(string aiID, string question, System.Action<string> callback)
    {
        requestQueue.Enqueue(new AIRequest
        {
            aiID = aiID,
            question = question,
            callback = callback
        });

        if (!isProcessing) StartCoroutine(ProcessQueue());
    }

    private IEnumerator ProcessQueue()
    {
        isProcessing = true;

        while (requestQueue.Count > 0)
        {
            AIRequest currentRequest = requestQueue.Dequeue();
            AIEndpoint endpoint = activeEndpoints.Find(e => e.aiID == currentRequest.aiID);

            if (endpoint != null && endpoint.isActive)
            {
                yield return StartCoroutine(SendRequest(endpoint.profile, currentRequest));
            }
            else
            {
                Debug.LogWarning($"AI {currentRequest.aiID} not found or inactive");
            }
        }

        isProcessing = false;
    }

    private IEnumerator SendRequest(AIProfile profile, AIRequest request)
    {
        string jsonPayload = $"{{\"question\": \"{request.question}\"}}";
        byte[] jsonBytes = System.Text.Encoding.UTF8.GetBytes(jsonPayload);

        using (UnityWebRequest webRequest = new UnityWebRequest(profile.apiURL, "POST"))
        {
            webRequest.uploadHandler = new UploadHandlerRaw(jsonBytes);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");

            // Add certificate handler if needed
            // webRequest.certificateHandler = new ForceAcceptCertificate();

            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                request.callback?.Invoke(webRequest.downloadHandler.text);
            }
            else
            {
                Debug.LogError($"AI {profile.aiName} Error: {webRequest.error}");
                request.callback?.Invoke(null);
            }
        }
    }
}