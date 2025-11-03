using UnityEngine;
using UnityEngine.Events;
using System.Collections;

public class NPCManager : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private NPCController npcController;

    [Header("Detection Settings")]
    [SerializeField] private float detectionRadius = 10f;
    [SerializeField] private float stopDistance = 2f;
    [SerializeField] private float scanInterval = 0.2f;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private string playerTag = "Player";

    [Header("Raycast Configuration")]
    [SerializeField] private int numberOfRays = 8;
    [SerializeField] private float rayHeight = 1f;
    [SerializeField] private bool useFieldOfView = false;
    [SerializeField] private float fieldOfViewAngle = 120f;
    [SerializeField] private bool requireLineOfSight = true;
    [SerializeField] private bool use3DDetection = true;
    [SerializeField] private float verticalDetectionRange = 5f;

    [Header("Events")]
    public UnityEvent OnPlayerFirstDetected;
    public UnityEvent OnPlayerReachedStopDistance;
    public UnityEvent OnPlayerExitedStopDistance;
    public UnityEvent OnPlayerLost;
    public UnityEvent OnReturnedToOrigin;

    [Header("Debug")]
    [SerializeField] private bool showDebugRays = true;
    [SerializeField] private bool showDebugInfo = true;

    [Header("Cancel Settings")]
    [SerializeField] private KeyCode cancelKey = KeyCode.Escape;
    [SerializeField] private bool canCancelEvents = true;
    [SerializeField] private bool showCancelPrompt = true;

    // Event for when cancellation is available
    public UnityEvent OnCancelAvailable;
    public UnityEvent OnCancelUnavailable;
    public UnityEvent OnEventCancelled;

    // Internal state
    private bool isCancelAvailable = false;
    private bool wasFollowingBeforeCancel = false;

    // Internal state
    private enum AIState
    {
        Idle,
        Patrolling,
        Detected,
        Approaching,
        NearPlayer,
        Following,
        Returning,
        Disabled
    }

    [Header("Runtime Info (Read Only)")]
    [SerializeField] private AIState currentState = AIState.Patrolling;
    [SerializeField] private float currentDistanceToPlayer = 0f;
    [SerializeField] private bool playerInRange = false;
    [SerializeField] private bool playerAtStopDistance = false;

    private Transform detectedPlayer;
    private Vector3 homePosition;
    private Coroutine scanCoroutine;
    private bool isFollowModeActive = false;
    private bool rememberToIgnorePlayer = false;
    private float lastScanTime;

    private void Awake()
    {
        // Store home position
        homePosition = transform.position;

        // Get NPCController if not assigned
        if (npcController == null)
        {
            npcController = GetComponent<NPCController>();
            if (npcController == null)
            {
                Debug.LogError($"[NPCManager] No NPCController found on {gameObject.name}!");
                enabled = false;
                return;
            }
        }
    }

    private void Start()
    {
        // Configure NPC Controller
        ConfigureNPCController();

        // Start scanning for players
        StartScanning();

        Debug.Log($"[NPCManager] {gameObject.name} initialized at position {homePosition}");
    }

    private void ConfigureNPCController()
    {
        // Pass detection settings to controller
        npcController.detectionRadius = detectionRadius;
        npcController.playerLayer = playerLayer;
        npcController.playerTag = playerTag;

        // Start in patrol mode
        npcController.ResumePatrol();
    }

    private void StartScanning()
    {
        if (scanCoroutine != null)
            StopCoroutine(scanCoroutine);

        scanCoroutine = StartCoroutine(ScanForPlayer());
    }

    /// <summary>
    /// Force disable during navigation (prevents player detection interference)
    /// </summary>
    public void ForceDisableDuringNavigation()
    {
        currentState = AIState.Disabled;
        playerInRange = false;
        playerAtStopDistance = false;
        detectedPlayer = null;

        // Stop any scanning
        if (scanCoroutine != null)
        {
            StopCoroutine(scanCoroutine);
            scanCoroutine = null;
        }

        // Make sure NPCController is in manual mode
        if (npcController != null)
        {
            npcController.StopMovement();
        }

        Debug.Log($"[NPCManager] Force disabled for navigation");
    }

    private IEnumerator ScanForPlayer()
    {
        WaitForSeconds wait = new WaitForSeconds(scanInterval);

        while (true)
        {
            // Don't scan if we're disabled or returning home
            if (currentState != AIState.Disabled && currentState != AIState.Returning)
            {
                PerformScan();
            }

            yield return wait;
        }
    }

    private void PerformScan()
    {
        // Skip scanning if we're completely disabled (during navigation)
        if (currentState == AIState.Disabled)
            return;
        // Skip if we should ignore the player
        if (rememberToIgnorePlayer && currentState != AIState.Following)
            return;

        Transform nearestPlayer = null;
        float nearestDistance = float.MaxValue;

        // First try sphere detection for 3D detection (catches jumping players)
        if (use3DDetection)
        {
            nearestPlayer = ScanWithSphere(out nearestDistance);
        }

        // If no player found with sphere or sphere detection is off, use raycasts
        if (nearestPlayer == null)
        {
            if (useFieldOfView)
            {
                nearestPlayer = ScanWithFieldOfView(out nearestDistance);
            }
            else
            {
                nearestPlayer = ScanFullCircle(out nearestDistance);
            }
        }

        // Process scan results
        ProcessScanResults(nearestPlayer, nearestDistance);
    }

    private Transform ScanWithSphere(out float nearestDistance)
    {
        nearestDistance = float.MaxValue;
        Transform nearest = null;

        // Use OverlapSphere to detect players in 3D space (including above/below)
        Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius, playerLayer);

        foreach (Collider col in colliders)
        {
            if (col.CompareTag(playerTag))
            {
                // Check vertical range
                float heightDifference = Mathf.Abs(col.transform.position.y - transform.position.y);
                if (heightDifference > verticalDetectionRange)
                    continue;

                float distance = Vector3.Distance(transform.position, col.transform.position);

                // Check line of sight if required
                if (!requireLineOfSight || HasLineOfSight(col.transform))
                {
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearest = col.transform;
                    }
                }
            }
        }

        return nearest;
    }

    private Transform ScanFullCircle(out float nearestDistance)
    {
        nearestDistance = float.MaxValue;
        Transform nearest = null;

        Vector3 scanOrigin = transform.position + Vector3.up * rayHeight;
        float angleStep = 360f / numberOfRays;

        for (int i = 0; i < numberOfRays; i++)
        {
            float angle = angleStep * i;
            Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;

            RaycastHit hit;
            if (Physics.Raycast(scanOrigin, direction, out hit, detectionRadius, playerLayer))
            {
                if (hit.collider.CompareTag(playerTag))
                {
                    float distance = Vector3.Distance(transform.position, hit.collider.transform.position);

                    // Check line of sight if required
                    if (!requireLineOfSight || HasLineOfSight(hit.collider.transform))
                    {
                        if (distance < nearestDistance)
                        {
                            nearestDistance = distance;
                            nearest = hit.collider.transform;
                        }
                    }
                }
            }

            // Debug visualization
            if (showDebugRays)
            {
                Color rayColor = (hit.collider != null && hit.collider.CompareTag(playerTag))
                    ? Color.green : Color.red;
                Debug.DrawRay(scanOrigin, direction * detectionRadius, rayColor, scanInterval);
            }
        }

        return nearest;
    }

    private Transform ScanWithFieldOfView(out float nearestDistance)
    {
        nearestDistance = float.MaxValue;
        Transform nearest = null;

        Vector3 scanOrigin = transform.position + Vector3.up * rayHeight;
        float angleStep = fieldOfViewAngle / (numberOfRays - 1);
        float startAngle = -fieldOfViewAngle / 2f;

        for (int i = 0; i < numberOfRays; i++)
        {
            float angle = startAngle + (angleStep * i);
            Vector3 direction = Quaternion.Euler(0, angle, 0) * transform.forward;

            RaycastHit hit;
            if (Physics.Raycast(scanOrigin, direction, out hit, detectionRadius, playerLayer))
            {
                if (hit.collider.CompareTag(playerTag))
                {
                    float distance = Vector3.Distance(transform.position, hit.collider.transform.position);

                    // Check line of sight if required
                    if (!requireLineOfSight || HasLineOfSight(hit.collider.transform))
                    {
                        if (distance < nearestDistance)
                        {
                            nearestDistance = distance;
                            nearest = hit.collider.transform;
                        }
                    }
                }
            }

            // Debug visualization
            if (showDebugRays)
            {
                Color rayColor = (hit.collider != null && hit.collider.CompareTag(playerTag))
                    ? Color.green : Color.red;
                Debug.DrawRay(scanOrigin, direction * detectionRadius, rayColor, scanInterval);
            }
        }

        return nearest;
    }

    private bool HasLineOfSight(Transform target)
    {
        // Use multiple ray heights to check line of sight (handles jumping)
        Vector3[] originHeights = new Vector3[]
        {
            transform.position + Vector3.up * 0.5f,  // Low
            transform.position + Vector3.up * rayHeight,  // Middle
            transform.position + Vector3.up * 2f  // High
        };

        foreach (Vector3 origin in originHeights)
        {
            Vector3 targetPos = target.position + Vector3.up * 1f;  // Aim at player's center
            Vector3 direction = (targetPos - origin).normalized;
            float distance = Vector3.Distance(origin, targetPos);

            RaycastHit hit;
            if (Physics.Raycast(origin, direction, out hit, distance))
            {
                if (hit.collider.transform == target || hit.collider.CompareTag(playerTag))
                {
                    return true;  // Found line of sight at this height
                }
            }
            else
            {
                return true;  // No obstruction
            }
        }

        return false;  // No line of sight at any height
    }

    private void ProcessScanResults(Transform nearestPlayer, float distance)
    {
        currentDistanceToPlayer = distance;

        if (nearestPlayer != null)
        {
            // Player detected
            if (!playerInRange)
            {
                // First detection
                HandleFirstDetection(nearestPlayer);
            }
            else
            {
                // Already detected, update distance checks
                UpdateDistanceChecks(nearestPlayer, distance);
            }

            detectedPlayer = nearestPlayer;
        }
        else
        {
            // No player detected
            if (playerInRange)
            {
                HandlePlayerLost();
            }
        }
    }

    private void HandleFirstDetection(Transform player)
    {
        playerInRange = true;
        detectedPlayer = player;

        // Don't react if we're in special states
        if (currentState == AIState.Returning || currentState == AIState.Disabled)
            return;

        currentState = AIState.Detected;
        OnPlayerFirstDetected?.Invoke();

        Debug.Log($"[NPCManager] Player detected at distance: {currentDistanceToPlayer:F2}");

        // Start approaching
        StartApproaching();
    }

    private void UpdateDistanceChecks(Transform player, float distance)
    {
        // Check if player reached stop distance
        if (distance <= stopDistance && !playerAtStopDistance)
        {
            HandlePlayerReachedStopDistance();
        }
        // Check if player left stop distance
        else if (distance > stopDistance + 0.5f && playerAtStopDistance)
        {
            HandlePlayerLeftStopDistance();
        }

        // Update behavior based on state
        UpdateStateBehavior();
    }

    private void HandlePlayerReachedStopDistance()
    {
        playerAtStopDistance = true;

        if (isFollowModeActive)
        {
            // In follow mode, just stop but stay ready
            currentState = AIState.Following;
            npcController.StopMovement();

            // Make cancel available in follow mode when near player
            UpdateCancelAvailability(true);
            wasFollowingBeforeCancel = true;
        }
        else
        {
            // Normal behavior - stop and face player
            currentState = AIState.NearPlayer;
            npcController.StopMovement();
            OnPlayerReachedStopDistance?.Invoke();

            // Make cancel available
            UpdateCancelAvailability(true);
            wasFollowingBeforeCancel = false;
        }

        // Face the player
        if (detectedPlayer != null)
        {
            npcController.FaceTarget(detectedPlayer.position);
        }

        Debug.Log($"[NPCManager] Player reached stop distance");
    }

    private void HandlePlayerLeftStopDistance()
    {
        playerAtStopDistance = false;

        if (isFollowModeActive)
        {
            // Continue following
            currentState = AIState.Following;
            if (detectedPlayer != null)
            {
                npcController.SetChaseMode(true);
                npcController.SetChaseTarget(detectedPlayer);
            }

            // Cancel is no longer available when moving
            UpdateCancelAvailability(false);
        }
        else if (currentState == AIState.NearPlayer)
        {
            // Resume approaching
            currentState = AIState.Approaching;
            StartApproaching();

            // Cancel is no longer available when moving
            UpdateCancelAvailability(false);
        }

        OnPlayerExitedStopDistance?.Invoke();
        Debug.Log($"[NPCManager] Player left stop distance");
    }

    private void HandlePlayerLost()
    {
        playerInRange = false;
        playerAtStopDistance = false;
        detectedPlayer = null;

        // Don't change state if returning or disabled
        if (currentState == AIState.Returning || currentState == AIState.Disabled)
            return;

        currentState = AIState.Patrolling;
        npcController.ResumePatrol();

        // Cancel is no longer available when player is lost
        UpdateCancelAvailability(false);

        OnPlayerLost?.Invoke();
        Debug.Log($"[NPCManager] Player lost");
    }

    private void StartApproaching()
    {
        if (detectedPlayer == null)
            return;

        currentState = AIState.Approaching;
        npcController.SetChaseMode(true);
        npcController.SetChaseTarget(detectedPlayer);
    }

    private void UpdateStateBehavior()
    {
        switch (currentState)
        {
            case AIState.Approaching:
                // Keep chasing if not at stop distance
                if (!playerAtStopDistance && detectedPlayer != null)
                {
                    npcController.SetChaseTarget(detectedPlayer);
                }
                break;

            case AIState.Following:
                // Follow but maintain stop distance
                if (detectedPlayer != null)
                {
                    if (currentDistanceToPlayer > stopDistance + 0.5f)
                    {
                        npcController.SetChaseMode(true);
                        npcController.SetChaseTarget(detectedPlayer);
                    }
                    else
                    {
                        npcController.StopMovement();
                        npcController.FaceTarget(detectedPlayer.position);
                    }
                }
                break;

            case AIState.NearPlayer:
                // Stay stopped and face player
                if (detectedPlayer != null)
                {
                    npcController.FaceTarget(detectedPlayer.position);
                }
                break;
        }
    }

    // PUBLIC METHODS

    /// <summary>
    /// Make the NPC follow the player continuously
    /// </summary>
    public void FollowPlayer()
    {
        isFollowModeActive = true;
        rememberToIgnorePlayer = false;
        currentState = AIState.Following;

        if (detectedPlayer != null)
        {
            npcController.SetChaseMode(true);
            npcController.SetChaseTarget(detectedPlayer);
        }

        Debug.Log($"[NPCManager] Follow mode activated");
    }

    /// <summary>
    /// Stop following and return to original position. NPC will ignore player even if they re-enter detection range
    /// </summary>
    public void StopFollow()
    {
        isFollowModeActive = false;
        rememberToIgnorePlayer = true;
        currentState = AIState.Returning;

        // Clear detection states
        playerInRange = false;
        playerAtStopDistance = false;
        detectedPlayer = null;

        // Return to home
        npcController.SetReturnToPosition(homePosition);

        // Start checking if we've reached home
        StartCoroutine(CheckReturnComplete());

        Debug.Log($"[NPCManager] Returning to home position and will ignore player");
    }

    /// <summary>
    /// Reset the NPC to normal behavior (will detect players again)
    /// </summary>
    public void ResetBehavior()
    {
        isFollowModeActive = false;
        rememberToIgnorePlayer = false;
        currentState = AIState.Patrolling;

        playerInRange = false;
        playerAtStopDistance = false;
        detectedPlayer = null;

        npcController.ResumePatrol();

        // Cancel is no longer available after reset
        UpdateCancelAvailability(false);

        Debug.Log($"[NPCManager] Behavior reset to normal");
    }


    /// <summary>
    /// Temporarily disable the NPC (stops all behavior)
    /// </summary>
    public void DisableNPC()
    {
        currentState = AIState.Disabled;
        npcController.StopMovement();

        if (scanCoroutine != null)
        {
            StopCoroutine(scanCoroutine);
            scanCoroutine = null;
        }

        Debug.Log($"[NPCManager] NPC disabled");
    }

    /// <summary>
    /// Re-enable the NPC
    /// </summary>
    public void EnableNPC()
    {
        if (currentState == AIState.Disabled)
        {
            ResetBehavior();
            StartScanning();
            Debug.Log($"[NPCManager] NPC enabled");
        }
    }

    private void TryCancelEvent()
    {
        if (isCancelAvailable && currentState == AIState.NearPlayer)
        {
            CancelCurrentEvent();
        }
    }

    private void CancelCurrentEvent()
    {
        Debug.Log($"[NPCManager] Event cancelled by player");

        // Reset the NPC behavior
        ResetBehavior();

        // Trigger cancellation event
        OnEventCancelled?.Invoke();

        // Update cancel availability
        UpdateCancelAvailability(false);

        // Show a message to the player
        if (showCancelPrompt)
        {
            Debug.Log("Event cancelled. NPC returned to normal behavior.");
        }
    }

    private void UpdateCancelAvailability(bool available)
    {
        isCancelAvailable = available;

        if (available)
        {
            OnCancelAvailable?.Invoke();

            if (showCancelPrompt)
            {
                Debug.Log("Press Escape to cancel the current interaction.");
            }
        }
        else
        {
            OnCancelUnavailable?.Invoke();
        }
    }

    private IEnumerator CheckReturnComplete()
    {
        while (currentState == AIState.Returning)
        {
            float distanceToHome = Vector3.Distance(transform.position, homePosition);

            if (distanceToHome < 0.5f)
            {
                // Reached home
                currentState = AIState.Patrolling;
                npcController.ResumePatrol();
                OnReturnedToOrigin?.Invoke();
                Debug.Log($"[NPCManager] Returned to home position");
                break;
            }

            yield return new WaitForSeconds(0.5f);
        }
    }

    /// <summary>
    /// Enable cursor and unlock it from center of screen
    /// </summary>
    public void CursorOn()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Debug.Log($"[NPCManager] Cursor enabled");
    }

    /// <summary>
    /// Disable cursor and lock it to center of screen
    /// </summary>
    public void CursorOff()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        Debug.Log($"[NPCManager] Cursor disabled");
    }

    /// <summary>
    /// Toggle cursor visibility and lock state
    /// </summary>
    public void ToggleCursor()
    {
        if (Cursor.visible)
        {
            CursorOff();
        }
        else
        {
            CursorOn();
        }
    }

    // GETTERS

    public bool IsPlayerDetected() => playerInRange;
    public bool IsPlayerNear() => playerAtStopDistance;
    public bool IsFollowing() => isFollowModeActive;
    public Transform GetDetectedPlayer() => detectedPlayer;
    public float GetDistanceToPlayer() => currentDistanceToPlayer;
    public Vector3 GetHomePosition() => homePosition;

    // GIZMOS

    private void OnDrawGizmosSelected()
    {
        // Detection radius
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Vertical detection range (if 3D detection is enabled)
        if (use3DDetection)
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * (verticalDetectionRange / 2f),
                new Vector3(detectionRadius * 2, verticalDetectionRange, detectionRadius * 2));
        }

        // Stop distance
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stopDistance);

        // Home position
        if (Application.isPlaying)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(homePosition, Vector3.one * 0.5f);
            Gizmos.DrawLine(transform.position, homePosition);
        }

        // Field of view
        if (useFieldOfView)
        {
            Gizmos.color = Color.cyan;
            Vector3 forward = transform.forward;
            Vector3 leftBoundary = Quaternion.Euler(0, -fieldOfViewAngle / 2f, 0) * forward * detectionRadius;
            Vector3 rightBoundary = Quaternion.Euler(0, fieldOfViewAngle / 2f, 0) * forward * detectionRadius;

            Gizmos.DrawLine(transform.position, transform.position + leftBoundary);
            Gizmos.DrawLine(transform.position, transform.position + rightBoundary);
        }

        // Connection to player
        if (detectedPlayer != null)
        {
            Gizmos.color = playerAtStopDistance ? Color.green : Color.yellow;
            Gizmos.DrawLine(transform.position + Vector3.up, detectedPlayer.position + Vector3.up);
        }

        // State label
        if (Application.isPlaying && showDebugInfo)
        {
#if UNITY_EDITOR
            Vector3 labelPos = transform.position + Vector3.up * 3f;
            string info = $"State: {currentState}\n";
            info += $"Distance: {currentDistanceToPlayer:F1}m\n";
            info += $"Ignoring: {rememberToIgnorePlayer}\n";
            info += $"Cancel: {(isCancelAvailable ? "AVAILABLE" : "UNAVAILABLE")}";
            UnityEditor.Handles.Label(labelPos, info);
#endif
        }
    
}

    private void OnDrawGizmos()
    {
        if (!showDebugInfo || !Application.isPlaying)
            return;

        // Show current state with color
        Color stateColor = Color.white;
        switch (currentState)
        {
            case AIState.Idle:
            case AIState.Patrolling:
                stateColor = Color.white;
                break;
            case AIState.Detected:
            case AIState.Approaching:
                stateColor = Color.yellow;
                break;
            case AIState.NearPlayer:
                stateColor = Color.green;
                break;
            case AIState.Following:
                stateColor = Color.cyan;
                break;
            case AIState.Returning:
                stateColor = Color.blue;
                break;
            case AIState.Disabled:
                stateColor = Color.gray;
                break;
        }

        Gizmos.color = stateColor;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 2.5f, Vector3.one * 0.3f);
    }
}