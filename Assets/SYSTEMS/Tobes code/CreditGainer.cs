// CreditGainer.cs
using UnityEngine;
using TMPro;

public class CreditGainer : MonoBehaviour
{
	[Tooltip("The amount of credits this object provides.")]
	public int creditValue = 10;

	[Tooltip("The interval in seconds at which credits are added.")]
	public float intervalInSeconds = 1f;

	[Tooltip("The duration in seconds after which credit addition stops.")]
	public float stoppageTime = 10f;

	[Tooltip("TextMeshPro to display 'Mining' (optional).")]
	public TMP_Text displayText;

	private float timer;
	private float activeTime;
	private bool isActive = true;

	public delegate void CreditGainedEvent(int value);
	public static event CreditGainedEvent OnCreditGained;

	private void Start()
	{
		if (displayText != null)
		{
			displayText.text = "Mining";
		}

		Debug.Log("creditgainer is "+gameObject.name);
	}

	private void Update()
	{
		if (!isActive) return;

		activeTime += Time.deltaTime;
		if (activeTime >= stoppageTime)
		{
			isActive = false;
			// Debug.Log($"CreditGainer stopped after {stoppageTime} seconds.");
			return;
		}

		timer += Time.deltaTime;
		if (timer >= intervalInSeconds)
		{
			timer = 0f;
			OnCreditGained?.Invoke(creditValue);
			// Debug.Log($"CreditGainer added {creditValue} credits at {activeTime} seconds.");
		}
	}
}
