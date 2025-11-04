// MultiAIResponseHandler.cs
using UnityEngine;
using Newtonsoft.Json;
using System.Collections.Generic;
using TMPro;

public class MultiAIResponseHandler : MonoBehaviour
{
    [System.Serializable]
    public class AIBehaviorMapping
    {
        public string aiID;
        public Color responseColor;
        public AudioSource audioSource;
        public Transform targetTransform;
    }

    public List<AIBehaviorMapping> behaviorMappings = new List<AIBehaviorMapping>();

    [System.Serializable]
    public class FlowiseResponse
    {
        public string text;
        public string question;
        public string chatId;
        public string chatMessageId;
        public bool isStreamValid;
        public string sessionId;
        public string memoryType;
    }

    public void ProcessAIResponse(string aiID, string jsonResponse)
    {
        AIBehaviorMapping mapping = behaviorMappings.Find(m => m.aiID == aiID);

        try
        {
            FlowiseResponse response = JsonConvert.DeserializeObject<FlowiseResponse>(jsonResponse);

            if (mapping != null)
            {
                // Handle visual response
                if (mapping.targetTransform != null)
                {
                    TextMeshPro textDisplay = mapping.targetTransform.GetComponent<TextMeshPro>();
                    if (textDisplay != null)
                    {
                        textDisplay.text = response.text;
                        textDisplay.color = mapping.responseColor;
                    }
                }

                // Handle audio response
                if (mapping.audioSource != null)
                {
                    mapping.audioSource.Play();
                }

                // Add AI-specific behavior here
                ParseAISpecificActions(aiID, response.text);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error processing {aiID} response: {e.Message}");
        }
    }

    private void ParseAISpecificActions(string aiID, string responseText)
    {
        // Implement AI-specific behavior logic here
        switch (aiID)
        {
            case "TrumpAI":
                if (responseText.Contains("great"))
                {
                    // Trigger special animation
                }
                break;

            case "AssistantAI":
                if (responseText.Contains("help"))
                {
                    // Show help menu
                }
                break;
        }
    }
}