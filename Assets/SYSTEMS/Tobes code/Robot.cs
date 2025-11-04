using UnityEngine;
using UnityEngine.Events;

public class Robot : MonoBehaviour
{
	[Header("Input Events")]
	public UnityEvent onZeroPressed;
	public UnityEvent onMinusPressed;
	public UnityEvent onEqualsPressed;

	void Update()
	{
		if (Input.GetKeyDown(KeyCode.Alpha0))
		{
			onZeroPressed?.Invoke();
		}
		else if (Input.GetKeyDown(KeyCode.Minus))
		{
			onMinusPressed?.Invoke();
		}
		else if (Input.GetKeyDown(KeyCode.Equals))
		{
			onEqualsPressed?.Invoke();
		}
	}
}
