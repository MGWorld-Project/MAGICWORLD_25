using UnityEngine;
using TMPro;

public class BuildTimer : MonoBehaviour
{
    [SerializeField] private float timerDuration = 60f;           // Duration in seconds
    [SerializeField] private GameObject targetObject;
    [SerializeField] private GameObject builderObject; // Object to activate/deactivate
    [SerializeField] private TextMeshProUGUI timerText;           // Reference to TextMeshPro text
    [SerializeField] private bool startActive = false;            // Should object start active?

    private float timeRemaining;
    private bool isTimerRunning = false;

    void Start()
    {
        // Set initial object state
        if (targetObject != null)
        {
            targetObject.SetActive(startActive);
        }

        // Initialize timer
        timeRemaining = timerDuration;
        isTimerRunning = true;
        builderObject.SetActive(true);
        UpdateTimerDisplay();
    }

    void Update()
    {
        if (isTimerRunning)
        {
            if (timeRemaining > 0)
            {
                timeRemaining -= Time.deltaTime;
                UpdateTimerDisplay();
            }
            else
            {
                timeRemaining = 0;
                isTimerRunning = false;
                TimerComplete();
                UpdateTimerDisplay();
            }
        }
    }

    private void UpdateTimerDisplay()
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(timeRemaining / 60);
            int seconds = Mathf.FloorToInt(timeRemaining % 60);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }

    private void TimerComplete()
    {
        if (targetObject != null)
        {
            // Toggle the object's active state
            targetObject.SetActive(!startActive);
            builderObject.SetActive(false);
        }
    }

    // Public method to reset and restart the timer
    public void ResetTimer()
    {
        timeRemaining = timerDuration;
        isTimerRunning = true;
        if (targetObject != null)
        {
            targetObject.SetActive(startActive);
        }
    }
}