using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using TMPro;
using Newtonsoft.Json;


[System.Serializable]
public class ChatbotResponse
{
    public string text; // The chatbot's response
    public string question; // The question asked (optional)
    // Add other fields if needed
}
public class ChatbotManager : MonoBehaviour
{
    private string apiUrl = "https://flowise-2-0.onrender.com/api/v1/prediction/9f1781bd-ad88-42a8-8baf-554a0e7b1ac9";

    public TextMeshProUGUI npcDialogueText; // Reference to UI text
    public TMP_InputField playerInputField; // Player input field
    menuPause pauseM;

    private void Update()
    {
       // pauseM.showOrHideCursor(true);
    }

    public void SendPlayerMessage()
    {
        string message = playerInputField.text;
        SendMessageToChatbot(message);
    }

    public void SendMessageToChatbot(string message)
    {
        StartCoroutine(SendRequest(message));
    }

    private IEnumerator SendRequest(string userMessage)
    {
        string jsonPayload = "{\"question\": \"" + userMessage + "\"}";
        byte[] postData = Encoding.UTF8.GetBytes(jsonPayload);

        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(postData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = request.downloadHandler.text;
                Debug.Log("Response: " + jsonResponse);

                string botReply = ParseResponse(jsonResponse);
                if (npcDialogueText != null)
                {
                    npcDialogueText.text = botReply;
                }
            }
            else
            {
                Debug.LogError("Error: " + request.error);
            }
        }
    }

    private string ParseResponse(string jsonResponse)
    {
        try
        {
            ChatbotResponse response = JsonConvert.DeserializeObject<ChatbotResponse>(jsonResponse);
            return response.text; // Return only the "text" field
        }
        catch
        {
            Debug.LogError("Failed to parse JSON response: " + jsonResponse);
            return "Error: Could not parse chatbot response.";
        }
    }
}
