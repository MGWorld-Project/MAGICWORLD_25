using System.Collections;
using UnityEngine;

public class DisableBots : MonoBehaviour
{
    public GameObject chatbot;
    private bool isCooldown; // Tracks if the cooldown is active

    void Update()
    {
        if (Input.GetKey(KeyCode.LeftArrow) && !isCooldown)
        {
            StartCoroutine(ToggleChatbotWithCooldown());
        }
    }

    private IEnumerator ToggleChatbotWithCooldown()
    {
        // Start the cooldown
        isCooldown = true;

        // Toggle the chatbot's active state
        chatbot.SetActive(!chatbot.activeSelf);

        // Wait for the cooldown duration
        yield return new WaitForSeconds(0.5f);

        // End the cooldown
        isCooldown = false;
    }
}
