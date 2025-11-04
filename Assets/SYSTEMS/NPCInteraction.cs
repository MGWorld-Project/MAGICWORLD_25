using UnityEngine;

public class NPCInteraction : MonoBehaviour
{
	public ChatbotManager chatbotManager;

	void Update()
	{
		if (Input.GetKeyDown(KeyCode.E))  // Press 'E' to talk
		{
			chatbotManager.SendMessageToChatbot("Hello!"); // Replace with player input if needed
		}
	}
}
