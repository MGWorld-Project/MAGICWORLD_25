using UnityEngine;
using UnityEngine.Events;

public class Object2Script : MonoBehaviour
{
	public UnityEvent onCollisionWithObject1;

	private void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.CompareTag("Object1")) // Ensure Object 1 has this tag
		{
			onCollisionWithObject1?.Invoke();
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Object1"))
		{
			onCollisionWithObject1?.Invoke();
		}
	}
}
