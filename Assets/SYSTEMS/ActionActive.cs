using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using System.Collections;

public class Object1Script : MonoBehaviour
{
	public UnityEvent onCollisionWithObject2; // Event for entering collision
	public UnityEvent onExitCollisionWithObject2; // Event for exiting collision
	public float delayBeforeEnterEvent = 0f; // Delay before invoking the event

	private bool isCollisionActive = false; // To prevent re-triggering during the delay

	private void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.CompareTag("Object2") && !isCollisionActive)
		{
			StartCoroutine(InvokeWithDelay(onCollisionWithObject2));
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Object2") && !isCollisionActive)
		{
			StartCoroutine(InvokeWithDelay(onCollisionWithObject2));
		}
	}

	private void OnCollisionExit(Collision collision)
	{
		if (collision.gameObject.CompareTag("Object2"))
		{
			onExitCollisionWithObject2?.Invoke();
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Object2"))
		{
			onExitCollisionWithObject2?.Invoke();
		}
	}

	private IEnumerator InvokeWithDelay(UnityEvent unityEvent)
	{
		isCollisionActive = true; // Prevent duplicate triggers
		yield return new WaitForSeconds(delayBeforeEnterEvent); // Wait for the delay
		unityEvent?.Invoke(); // Invoke the event
		isCollisionActive = false; // Allow re-triggering after delay
	}
}
