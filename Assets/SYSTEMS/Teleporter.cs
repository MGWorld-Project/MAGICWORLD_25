using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

public class Teleporter : MonoBehaviour
{
	public string targetScene; // Name of the scene to load
	public string playerTag = "Player"; // Tag of the player to detect
	public float sceneLoadDelay = 0f; // Delay before loading the scene

	[System.Serializable]
	public class DelayedEvent
	{
		public UnityEvent unityEvent;
		public float delay;
	}

	public DelayedEvent[] events; // Array of Unity Events with delays

	public string noiseMessage; // Message sent via noise

	private void OnTriggerEnter(Collider other)
	{
		// Check if the colliding object matches the player tag
		if (other.CompareTag(playerTag))
		{
			DontDestroyOnLoad(other.gameObject); // Ensure player persists across scenes
			TriggerEvents();
			StartCoroutine(LoadTargetSceneWithDelay(other.gameObject));
		}
		else if (other.GetComponent<Listener>())
		{
			SendNoise(other.GetComponent<Listener>());
		}
	}

	private void TriggerEvents()
	{
		foreach (var delayedEvent in events)
		{
			StartCoroutine(InvokeEventWithDelay(delayedEvent));
		}
	}

	private System.Collections.IEnumerator InvokeEventWithDelay(DelayedEvent delayedEvent)
	{
		yield return new WaitForSeconds(delayedEvent.delay);
		delayedEvent.unityEvent?.Invoke();
	}

	private System.Collections.IEnumerator LoadTargetSceneWithDelay(GameObject player)
	{
		yield return new WaitForSeconds(sceneLoadDelay);

		if (string.IsNullOrEmpty(targetScene))
		{
			Debug.LogError("Target scene name is not set!");
			yield break;
		}

		// Load the target scene asynchronously
		AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(targetScene);
		while (!asyncLoad.isDone)
		{
			yield return null;
		}

		Debug.Log($"Scene {targetScene} loaded successfully!");

		// Wait a frame to ensure all objects in the new scene are initialized
		yield return null;

		// Find the "TeleportPosition B" object in the new scene
		TeleportPosition targetPosition = FindObjectOfType<TeleportPosition>();
		if (targetPosition != null && targetPosition.teleportKey == "B")
		{
			Debug.Log($"TeleportPosition B found at {targetPosition.transform.position}. Moving player.");
			player.transform.position = targetPosition.transform.position;
		}
		else
		{
			Debug.LogError("TeleportPosition B not found in the scene");
		}
	}

	private void SendNoise(Listener listener)
	{
		if (!string.IsNullOrEmpty(noiseMessage))
		{
			listener.ReceiveNoise(noiseMessage);
		}
	}
}
