// AIAgentController.cs
using UnityEngine;
using UnityEngine.Events;

public class AIAgentController : MonoBehaviour
{
    public AIProfile aiProfile;
    public UnityEvent<string> onResponseReceived;

    private MultiAIRequestManager requestManager;

    void Start()
    {
        requestManager = FindFirstObjectByType<MultiAIRequestManager>();
    }

    public void SendQuestionToAI(string question)
    {
        if (requestManager != null && aiProfile != null)
        {
            requestManager.QueueRequest(aiProfile.aiName, question, HandleResponse);
        }
    }

    private void HandleResponse(string response)
    {
        if (!string.IsNullOrEmpty(response))
        {
            onResponseReceived?.Invoke(response);
            // Add any AI-specific response handling here
        }
    }
}