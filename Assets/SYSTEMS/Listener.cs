using UnityEngine;
using UnityEngine.Events;

public class Listener : MonoBehaviour
{
	[System.Serializable]
	public class StringEvent
	{
		public string triggerMessage; // Message to trigger the event
		public UnityEvent unityEvent;
		public float delay;
	}

	public StringEvent[] stringEvents; // Array of string-based events

	public void ReceiveNoise(string noiseMessage)
	{
		Debug.Log($"Listener received noise message: {noiseMessage}");

		foreach (var stringEvent in stringEvents)
		{
			if (stringEvent.triggerMessage == noiseMessage)
			{
				Debug.Log($"Triggering event for message: {noiseMessage} with delay: {stringEvent.delay}");
				StartCoroutine(InvokeEventWithDelay(stringEvent));
			}
		}
	}

	private System.Collections.IEnumerator InvokeEventWithDelay(StringEvent stringEvent)
	{
		yield return new WaitForSeconds(stringEvent.delay);
		Debug.Log($"Executing UnityEvent for message: {stringEvent.triggerMessage}");
		stringEvent.unityEvent?.Invoke();
	}
}
