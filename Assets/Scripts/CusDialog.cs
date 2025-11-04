using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class CusDialog : MonoBehaviour
{
    [Header("Core Configuration")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameObject dialogCanvas;
    [SerializeField] private float maxInteractionDistance = 3f;
    [SerializeField] private bool rewindOnDistanceExit = true;

    [Header("Player Control")]
    [SerializeField] private playerController playerController;
    [SerializeField] private usingDevicesSystem devicesSystem;


    [Header("Events")]
    public UnityEvent OnDialogStart = new UnityEvent();
    public UnityEvent OnDialogEnd = new UnityEvent();

    private Transform currentNpcTransform;
    private bool isDialogActive;

    private void Start()
    {
        ValidateDependencies();
      
        dialogCanvas.SetActive(false);
    }

    private void ValidateDependencies()
    {
        if (!playerTransform)
            Debug.LogError("Player Transform not assigned in CusDialog!");

        if (!dialogCanvas)
            Debug.LogError("Dialog Canvas not assigned in CusDialog!");
    }

    private void Update()
    {
        if (isDialogActive)
        {
            HandleDistanceCheck();
        
        }
    }

    public void StartDialog(Transform npcTransform)
    {
        if (isDialogActive) return;

        currentNpcTransform = npcTransform;
        isDialogActive = true;

        SetPlayerState(false);
        dialogCanvas.SetActive(true);
        OnDialogStart.Invoke();
    }

    public void EndDialog()
    {
        if (!isDialogActive) return;

        SetPlayerState(true);
        dialogCanvas.SetActive(false);
        OnDialogEnd.Invoke();

        currentNpcTransform = null;
        isDialogActive = false;
    }

    private void HandleDistanceCheck()
    {
        if (!currentNpcTransform) return;

        float distance = Vector3.Distance(
            playerTransform.position,
            currentNpcTransform.position
        );

        if (distance > maxInteractionDistance)
        {
            if (rewindOnDistanceExit)
            {
                // Implement dialog rewind logic if needed
            }
            EndDialog();
        }
    }

    private void SetPlayerState(bool state)
    {
        if (playerController)
        {
            playerController.setCanMoveState(state);
            playerController.resetOtherInputFields();
        }

        if (devicesSystem)
        {
            devicesSystem.setCanUseDevicesState(state);
        }
    }


    public bool IsDialogActive() => isDialogActive;

    // AI Response Integration Point
    public void ProcessAIResponse(string response)
    {
        // Implement response handling logic
        Debug.Log($"AI Response: {response}");
    }
}