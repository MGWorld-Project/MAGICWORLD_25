using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class AIWaypointNavigator : MonoBehaviour
{
    [Header("Waypoint System")]
    [SerializeField] private List<NamedWaypoint> namedWaypoints = new List<NamedWaypoint>();

    [Header("Component References")]
    [SerializeField] private NavMeshAgent navAgent;
    [SerializeField] private NPCManager npcManager;
    [SerializeField] private Animator animator;
    [SerializeField] private CapsuleCollider agentCollider;

    [Header("Navigation Settings")]
    [SerializeField, Range(0.5f, 5f)] private float stoppingDistance = 1.5f;
    [SerializeField, Range(1f, 5f)] private float walkSpeed = 2f;
    [SerializeField, Range(3f, 10f)] private float runSpeed = 5f;
    [SerializeField] private bool runToDestinations = false;
    [SerializeField] private bool updateRotation = true;
    [SerializeField, Range(90f, 720f)] private float angularSpeed = 360f;

    [Header("Ground Adherence - CRITICAL")]
    [SerializeField] private bool useGroundSnapping = true;
    [SerializeField, Range(0.1f, 2f)] private float groundCheckDistance = 0.5f;
    [SerializeField, Range(0.1f, 5f)] private float slopeAlignmentSpeed = 3f;
    [SerializeField, Range(0f, 1f)] private float groundOffset = 0.05f;
    [SerializeField] private LayerMask groundLayer = -1;
    [SerializeField] private bool alignToSlope = true;
    [SerializeField, Range(0f, 90f)] private float maxSlopeAngle = 45f;

    [Header("Improved Obstacle Avoidance")]
    [SerializeField] private LayerMask obstacleLayer = -1;
    [SerializeField, Range(1f, 5f)] private float lookAheadDistance = 3f;
    [SerializeField, Range(0.5f, 3f)] private float sideCheckDistance = 1.5f;
    [SerializeField, Range(0.1f, 0.3f)] private float obstacleCheckInterval = 0.2f;
    [SerializeField, Range(1, 5)] private int raycastDensity = 3;
    [SerializeField, Range(0, 99)] private int avoidancePriority = 50;
    [SerializeField] private ObstacleAvoidanceType avoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

    [Header("Smart Pathfinding")]
    [SerializeField] private bool useSmartPathfinding = true;
    [SerializeField, Range(1, 10)] private int pathSmoothingIterations = 3;
    [SerializeField, Range(0.5f, 5f)] private float cornerSlowdownDistance = 2f;
    [SerializeField, Range(0.3f, 1f)] private float cornerSlowdownFactor = 0.5f;
    [SerializeField] private bool avoidEdges = true;
    [SerializeField, Range(0.5f, 3f)] private float edgeAvoidanceDistance = 1f;
    [SerializeField] private LayerMask areaMask = -1;

    [Header("Advanced Stuck Prevention")]
    [SerializeField, Range(0.05f, 0.3f)] private float stuckVelocityThreshold = 0.15f;
    [SerializeField, Range(1f, 3f)] private float stuckDetectionTime = 1.5f;
    [SerializeField, Range(0.2f, 1f)] private float unstuckRadius = 2f;
    [SerializeField, Range(1, 10)] private int maxUnstuckAttempts = 5;
    [SerializeField] private bool usePhysicsPush = true;
    [SerializeField, Range(1f, 10f)] private float physicsPushForce = 5f;

    [Header("Height Management")]
    [SerializeField] private bool useHeightCorrection = true;
    [SerializeField, Range(0.5f, 3f)] private float maxStepHeight = 0.3f;
    [SerializeField, Range(0.1f, 1f)] private float stepUpSpeed = 0.5f;
    [SerializeField] private bool detectLedges = true;
    [SerializeField, Range(0.5f, 2f)] private float ledgeDetectionDistance = 1f;

    [Header("Navigation Events")]
    public UnityEngine.Events.UnityEvent OnNavigationStarted;
    public UnityEngine.Events.UnityEvent OnDestinationReached;
    public UnityEngine.Events.UnityEvent OnNavigationFailed;
    public UnityEngine.Events.UnityEvent OnNavigationStopped;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private Color waypointGizmoColor = Color.cyan;
    [SerializeField] private bool showPathCorners = true;

    // Internal state
    private bool isNavigating = false;
    private Transform currentDestination;
    private Coroutine navigationCoroutine;
    private Transform playerTransform;
    private float stuckTimer = 0f;
    private Vector3 lastPosition;
    private float obstacleCheckTimer = 0f;
    private NavMeshPath cachedPath;
    private Rigidbody rb;
    private int unstuckAttempts = 0;
    private Vector3 lastValidPosition;
    private Quaternion targetGroundRotation;
    private bool isOnSlope = false;
    private List<Vector3> smoothedPath = new List<Vector3>();

    [System.Serializable]
    public class NamedWaypoint
    {
        public string locationName;
        public Transform waypoint;
        public string[] alternateNames;

        public bool MatchesName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string lowerName = name.ToLower().Trim();
            if (locationName.ToLower().Contains(lowerName) || lowerName.Contains(locationName.ToLower()))
                return true;
            if (alternateNames != null)
            {
                foreach (string altName in alternateNames)
                {
                    if (!string.IsNullOrEmpty(altName) &&
                        (altName.ToLower().Contains(lowerName) || lowerName.Contains(altName.ToLower())))
                        return true;
                }
            }
            return false;
        }
    }

    void Awake()
    {
        InitializeComponents();
        ConfigureNavMeshAgent();
        ValidateWaypoints();
    }

    private void InitializeComponents()
    {
        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            Debug.LogError($"[AIWaypointNavigator] NavMeshAgent not found on {gameObject.name}!");
            enabled = false;
            return;
        }

        if (agentCollider == null)
            agentCollider = GetComponent<CapsuleCollider>();

        if (npcManager == null)
            npcManager = GetComponent<NPCManager>();

        if (animator == null)
            animator = GetComponent<Animator>();

        rb = GetComponent<Rigidbody>();
        if (rb == null && usePhysicsPush)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        cachedPath = new NavMeshPath();
        lastPosition = transform.position;
        lastValidPosition = transform.position;
        targetGroundRotation = transform.rotation;
    }

    private void ConfigureNavMeshAgent()
    {
        // Core settings
        navAgent.stoppingDistance = stoppingDistance;
        navAgent.speed = walkSpeed;
        navAgent.acceleration = 12f; // Increased for better responsiveness
        navAgent.angularSpeed = angularSpeed;
        navAgent.updateRotation = updateRotation;

        // CRITICAL: Disable Y position updates to prevent floating
        navAgent.updatePosition = true; // We'll handle this manually if needed
        navAgent.updateUpAxis = false; // Prevent weird rotations on slopes

        // Obstacle avoidance
        navAgent.obstacleAvoidanceType = avoidanceType;
        navAgent.avoidancePriority = avoidancePriority;
        navAgent.radius = agentCollider != null ? agentCollider.radius : 0.5f;
        navAgent.height = agentCollider != null ? agentCollider.height : 2f;

        // Advanced settings
        navAgent.autoBraking = true;
        navAgent.autoRepath = true;
        navAgent.areaMask = areaMask;

        // Better path quality
        // NOTE: pathEndThreshold is not available in standard NavMeshAgent
        // Use stoppingDistance instead for destination precision
        navAgent.autoTraverseOffMeshLink = false; // Manual control for better animations
    }

    void Start()
    {
        if (!navAgent.isOnNavMesh)
        {
            TryWarpToNearestNavMesh();
        }

        if (showDebugLogs)
        {
            Debug.Log($"[AIWaypointNavigator] Initialized with {namedWaypoints.Count} waypoints");
        }
    }

    private void TryWarpToNearestNavMesh()
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 5f, areaMask))
        {
            navAgent.Warp(hit.position);
            Debug.Log("[AIWaypointNavigator] Warped to nearest NavMesh");
        }
        else
        {
            Debug.LogError("[AIWaypointNavigator] Could not find nearby NavMesh!");
        }
    }

    void ValidateWaypoints()
    {
        for (int i = namedWaypoints.Count - 1; i >= 0; i--)
        {
            if (namedWaypoints[i].waypoint == null || string.IsNullOrEmpty(namedWaypoints[i].locationName))
            {
                Debug.LogWarning($"[AIWaypointNavigator] Removing invalid waypoint at index {i}");
                namedWaypoints.RemoveAt(i);
            }
        }
    }

    public void NavigateToLocation(string locationName)
    {
        if (string.IsNullOrEmpty(locationName))
        {
            Debug.LogWarning("[AIWaypointNavigator] Location name is empty");
            return;
        }

        NamedWaypoint targetWaypoint = FindWaypointByName(locationName);

        if (targetWaypoint != null && targetWaypoint.waypoint != null)
        {
            StartNavigation(targetWaypoint.waypoint, targetWaypoint.locationName);
        }
        else
        {
            if (showDebugLogs)
                Debug.LogWarning($"[AIWaypointNavigator] Could not find location: {locationName}");
            OnNavigationFailed?.Invoke();
        }
    }

    public void EscortPlayerToLocation(string locationName, Transform player)
    {
        playerTransform = player;

        if (string.IsNullOrEmpty(locationName))
        {
            Debug.LogWarning("[AIWaypointNavigator] Location name is empty");
            return;
        }

        NamedWaypoint targetWaypoint = FindWaypointByName(locationName);

        if (targetWaypoint != null && targetWaypoint.waypoint != null)
        {
            StartEscort(targetWaypoint.waypoint, targetWaypoint.locationName, player);
        }
        else
        {
            if (showDebugLogs)
                Debug.LogWarning($"[AIWaypointNavigator] Could not find location for escort: {locationName}");
            OnNavigationFailed?.Invoke();
        }
    }

    public bool ParseNavigationCommand(string text, Transform player = null)
    {
        if (string.IsNullOrEmpty(text)) return false;

        string lowerText = text.ToLower();
        string[] navigationKeywords = {
            "take me to", "go to", "navigate to", "walk to", "run to",
            "show me", "guide me to", "escort me to", "lead me to",
            "where is", "find"
        };

        foreach (string keyword in navigationKeywords)
        {
            if (lowerText.Contains(keyword))
            {
                int keywordIndex = lowerText.IndexOf(keyword);
                string afterKeyword = lowerText.Substring(keywordIndex + keyword.Length).Trim();

                foreach (var waypoint in namedWaypoints)
                {
                    if (waypoint.MatchesName(afterKeyword))
                    {
                        if (keyword.Contains("take") || keyword.Contains("escort") ||
                            keyword.Contains("guide") || keyword.Contains("lead") ||
                            keyword.Contains("show"))
                        {
                            if (player != null)
                            {
                                EscortPlayerToLocation(waypoint.locationName, player);
                            }
                            else
                            {
                                NavigateToLocation(waypoint.locationName);
                            }
                        }
                        else
                        {
                            NavigateToLocation(waypoint.locationName);
                        }
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private NamedWaypoint FindWaypointByName(string name)
    {
        foreach (var waypoint in namedWaypoints)
        {
            if (waypoint.MatchesName(name))
            {
                return waypoint;
            }
        }
        return null;
    }

    private void StartNavigation(Transform destination, string locationName)
    {
        if (navigationCoroutine != null)
        {
            StopCoroutine(navigationCoroutine);
        }

        currentDestination = destination;
        isNavigating = true;
        stuckTimer = 0f;
        obstacleCheckTimer = 0f;
        unstuckAttempts = 0;
        lastPosition = transform.position;

        if (npcManager != null)
        {
            npcManager.ForceDisableDuringNavigation();
        }

        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.speed = runToDestinations ? runSpeed : walkSpeed;
            navAgent.isStopped = false;

            if (useSmartPathfinding)
            {
                CalculateAndSetSmartPath(destination.position);
            }
            else
            {
                navAgent.SetDestination(destination.position);
            }

            if (showDebugLogs)
                Debug.Log($"[AIWaypointNavigator] Navigation started to: {locationName}");
        }
        else
        {
            Debug.LogError("[AIWaypointNavigator] NavMeshAgent not available or not on NavMesh!");
            OnNavigationFailed?.Invoke();
            return;
        }

        navigationCoroutine = StartCoroutine(NavigateToDestination(destination, locationName, false));
        OnNavigationStarted?.Invoke();
    }

    private void StartEscort(Transform destination, string locationName, Transform player)
    {
        if (navigationCoroutine != null)
        {
            StopCoroutine(navigationCoroutine);
        }

        currentDestination = destination;
        isNavigating = true;
        playerTransform = player;
        stuckTimer = 0f;
        obstacleCheckTimer = 0f;
        unstuckAttempts = 0;
        lastPosition = transform.position;

        if (npcManager != null)
        {
            npcManager.ForceDisableDuringNavigation();
        }

        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.speed = runToDestinations ? runSpeed : walkSpeed;
            navAgent.isStopped = false;

            if (useSmartPathfinding)
            {
                CalculateAndSetSmartPath(destination.position);
            }
            else
            {
                navAgent.SetDestination(destination.position);
            }
        }

        navigationCoroutine = StartCoroutine(NavigateToDestination(destination, locationName, true));
        OnNavigationStarted?.Invoke();
    }

    private void CalculateAndSetSmartPath(Vector3 targetPosition)
    {
        // Find the best path avoiding edges and optimizing corners
        if (navAgent.CalculatePath(targetPosition, cachedPath))
        {
            if (cachedPath.status == NavMeshPathStatus.PathComplete)
            {
                Vector3[] corners = cachedPath.corners;

                if (useSmartPathfinding && corners.Length > 2)
                {
                    smoothedPath = SmoothPath(corners);
                }

                navAgent.SetPath(cachedPath);
            }
            else
            {
                Debug.LogWarning($"[AIWaypointNavigator] Path incomplete. Status: {cachedPath.status}");
                navAgent.SetDestination(targetPosition);
            }
        }
        else
        {
            navAgent.SetDestination(targetPosition);
        }
    }

    private List<Vector3> SmoothPath(Vector3[] corners)
    {
        List<Vector3> smoothed = new List<Vector3>();

        if (corners.Length <= 2)
        {
            smoothed.AddRange(corners);
            return smoothed;
        }

        smoothed.Add(corners[0]);

        for (int iteration = 0; iteration < pathSmoothingIterations; iteration++)
        {
            for (int i = 1; i < corners.Length - 1; i++)
            {
                Vector3 prev = i > 0 ? corners[i - 1] : corners[i];
                Vector3 current = corners[i];
                Vector3 next = i < corners.Length - 1 ? corners[i + 1] : corners[i];

                Vector3 smoothedPos = (prev + current * 2f + next) * 0.25f;

                // Validate smoothed position is on NavMesh
                NavMeshHit hit;
                if (NavMesh.SamplePosition(smoothedPos, out hit, 1f, areaMask))
                {
                    smoothed.Add(hit.position);
                }
                else
                {
                    smoothed.Add(current);
                }
            }
        }

        smoothed.Add(corners[corners.Length - 1]);
        return smoothed;
    }

    private IEnumerator NavigateToDestination(Transform destination, string locationName, bool isEscorting)
    {
        if (showDebugLogs)
        {
            string action = isEscorting ? "Escorting to" : "Navigating to";
            Debug.Log($"[AIWaypointNavigator] {action} {locationName}");
        }

        UpdateAnimator(runToDestinations ? runSpeed : walkSpeed);
        OnNavigationStarted?.Invoke();

        yield return new WaitUntil(() => !navAgent.pathPending);

        if (navAgent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            Debug.LogError($"[AIWaypointNavigator] Invalid path to {locationName}");
            OnNavigationFailed?.Invoke();
            yield break;
        }

        while (isNavigating && navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
        {
            // Update movement animation
            float currentSpeed = navAgent.velocity.magnitude;
            UpdateAnimator(currentSpeed);

            // Ground snapping and slope alignment
            if (useGroundSnapping)
            {
                HandleGroundAdherence();
            }

            // Check if reached destination
            if (!navAgent.pathPending && navAgent.remainingDistance <= navAgent.stoppingDistance)
            {
                if (!navAgent.hasPath || navAgent.velocity.sqrMagnitude < 0.01f)
                {
                    break;
                }
            }

            // Advanced obstacle detection
            obstacleCheckTimer += Time.deltaTime;
            if (obstacleCheckTimer >= obstacleCheckInterval)
            {
                obstacleCheckTimer = 0f;
                if (DetectAdvancedObstacles())
                {
                    HandleObstacleAvoidance(destination.position);
                }
            }

            // Improved stuck detection
            float distanceMoved = Vector3.Distance(transform.position, lastPosition);
            if (distanceMoved < stuckVelocityThreshold && navAgent.velocity.magnitude < stuckVelocityThreshold)
            {
                stuckTimer += Time.deltaTime;
                if (stuckTimer >= stuckDetectionTime)
                {
                    stuckTimer = 0f;
                    HandleStuckSituation(destination.position);
                }
            }
            else
            {
                stuckTimer = 0f;
                lastValidPosition = transform.position;
                unstuckAttempts = 0;
            }

            lastPosition = transform.position;

            // Dynamic speed adjustment for corners
            AdjustSpeedForCorners();

            // Ledge detection
            if (detectLedges && DetectLedgeAhead())
            {
                HandleLedge(destination.position);
            }

            // Escort behavior
            if (isEscorting && playerTransform != null)
            {
                float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
                if (distanceToPlayer > 10f)
                {
                    navAgent.isStopped = true;
                    UpdateAnimator(0f);
                    FaceTarget(playerTransform.position);

                    while (distanceToPlayer > 5f && isNavigating)
                    {
                        distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
                        FaceTarget(playerTransform.position);
                        yield return null;
                    }

                    if (isNavigating)
                    {
                        navAgent.isStopped = false;
                        CalculateAndSetSmartPath(destination.position);
                        UpdateAnimator(runToDestinations ? runSpeed : walkSpeed);
                    }
                }
            }

            // Handle off-mesh links
            if (navAgent.isOnOffMeshLink)
            {
                yield return StartCoroutine(HandleOffMeshLink());
            }

            yield return null;
        }

        // Reached destination
        isNavigating = false;

        if (showDebugLogs)
            Debug.Log($"[AIWaypointNavigator] Reached {locationName}");

        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
        }

        UpdateAnimator(0f);
        OnDestinationReached?.Invoke();

        if (isEscorting && playerTransform != null)
        {
            yield return new WaitForSeconds(0.5f);
            FaceTarget(playerTransform.position);
        }

        yield return new WaitForSeconds(1f);
        ResumeNormalBehavior();

        navigationCoroutine = null;
    }

    private void HandleGroundAdherence()
    {
        RaycastHit hit;
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out hit, groundCheckDistance, groundLayer))
        {
            // Snap to ground with offset
            Vector3 targetPos = hit.point + Vector3.up * groundOffset;
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 10f);

            // Align to slope
            if (alignToSlope)
            {
                float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
                isOnSlope = slopeAngle > 1f && slopeAngle <= maxSlopeAngle;

                if (isOnSlope)
                {
                    Vector3 forward = Vector3.Cross(transform.right, hit.normal);
                    targetGroundRotation = Quaternion.LookRotation(forward, hit.normal);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetGroundRotation,
                        Time.deltaTime * slopeAlignmentSpeed);
                }
                else
                {
                    // Gradually return to upright
                    Quaternion upright = Quaternion.Euler(0, transform.rotation.eulerAngles.y, 0);
                    transform.rotation = Quaternion.Slerp(transform.rotation, upright,
                        Time.deltaTime * slopeAlignmentSpeed * 0.5f);
                }
            }

            Debug.DrawRay(rayOrigin, Vector3.down * groundCheckDistance, Color.green);
        }
        else
        {
            Debug.DrawRay(rayOrigin, Vector3.down * groundCheckDistance, Color.red);
        }
    }

    private bool DetectAdvancedObstacles()
    {
        Vector3 forward = navAgent.desiredVelocity.normalized;
        if (forward == Vector3.zero) forward = transform.forward;

        Vector3 origin = transform.position + Vector3.up * (agentCollider != null ? agentCollider.height * 0.5f : 1f);

        // Forward detection with multiple rays
        for (int i = 0; i < raycastDensity; i++)
        {
            float angle = Mathf.Lerp(-45f, 45f, i / (float)(raycastDensity - 1));
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * forward;

            if (Physics.Raycast(origin, dir, lookAheadDistance, obstacleLayer))
            {
                Debug.DrawRay(origin, dir * lookAheadDistance, Color.red, 0.2f);
                return true;
            }
            Debug.DrawRay(origin, dir * lookAheadDistance, Color.green, 0.2f);
        }

        // Side detection
        Vector3 right = transform.right;
        if (Physics.Raycast(origin, right, sideCheckDistance, obstacleLayer) ||
            Physics.Raycast(origin, -right, sideCheckDistance, obstacleLayer))
        {
            return true;
        }

        // Overhead detection
        if (Physics.Raycast(origin, Vector3.up, agentCollider != null ? agentCollider.height * 0.5f : 1f, obstacleLayer))
        {
            return true;
        }

        return false;
    }

    private void HandleObstacleAvoidance(Vector3 targetPosition)
    {
        // Temporarily increase avoidance priority
        int originalPriority = navAgent.avoidancePriority;
        navAgent.avoidancePriority = Mathf.Max(0, originalPriority - 10);

        StartCoroutine(ResetAvoidancePriority(originalPriority, 1f));

        // Recalculate path
        CalculateAndSetSmartPath(targetPosition);
    }

    private IEnumerator ResetAvoidancePriority(int originalPriority, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (navAgent != null)
        {
            navAgent.avoidancePriority = originalPriority;
        }
    }

    private bool DetectLedgeAhead()
    {
        if (!avoidEdges) return false;

        Vector3 forward = transform.forward;
        Vector3 checkPos = transform.position + forward * ledgeDetectionDistance;
        Vector3 rayOrigin = checkPos + Vector3.up * 0.5f;

        RaycastHit hit;
        if (!Physics.Raycast(rayOrigin, Vector3.down, out hit, 2f, groundLayer))
        {
            // No ground ahead - potential ledge
            Debug.DrawRay(rayOrigin, Vector3.down * 2f, Color.yellow, 0.2f);
            return true;
        }

        Debug.DrawRay(rayOrigin, Vector3.down * 2f, Color.blue, 0.2f);
        return false;
    }

    private void HandleLedge(Vector3 targetPosition)
    {
        if (showDebugLogs)
            Debug.Log("[AIWaypointNavigator] Ledge detected, recalculating path");

        // Try to find alternative path around ledge
        Vector3[] directions = {
            Quaternion.Euler(0, 30, 0) * transform.forward,
            Quaternion.Euler(0, -30, 0) * transform.forward,
            transform.right,
            -transform.right
        };

        foreach (Vector3 dir in directions)
        {
            Vector3 sideStep = transform.position + dir * 1.5f;
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(sideStep, out navHit, 2f, areaMask))
            {
                NavMeshPath testPath = new NavMeshPath();
                if (navAgent.CalculatePath(navHit.position, testPath) &&
                    testPath.status == NavMeshPathStatus.PathComplete)
                {
                    navAgent.SetPath(testPath);
                    return;
                }
            }
        }
    }

    private void AdjustSpeedForCorners()
    {
        if (!navAgent.hasPath || navAgent.path.corners.Length < 2) return;

        Vector3 nextCorner = navAgent.path.corners[1];
        float distanceToCorner = Vector3.Distance(transform.position, nextCorner);

        if (distanceToCorner < cornerSlowdownDistance)
        {
            float t = distanceToCorner / cornerSlowdownDistance;
            float targetSpeed = Mathf.Lerp(
                (runToDestinations ? runSpeed : walkSpeed) * cornerSlowdownFactor,
                runToDestinations ? runSpeed : walkSpeed,
                t
            );
            navAgent.speed = targetSpeed;
        }
        else
        {
            navAgent.speed = runToDestinations ? runSpeed : walkSpeed;
        }
    }

    private void HandleStuckSituation(Vector3 targetPosition)
    {
        unstuckAttempts++;

        if (showDebugLogs)
            Debug.LogWarning($"[AIWaypointNavigator] Stuck detected! Attempt {unstuckAttempts}/{maxUnstuckAttempts}");

        if (unstuckAttempts >= maxUnstuckAttempts)
        {
            Debug.LogError("[AIWaypointNavigator] Max unstuck attempts reached. Navigation failed.");
            StopNavigation();
            OnNavigationFailed?.Invoke();
            return;
        }

        // Try multiple unstuck strategies in order
        if (TryWarpToLastValidPosition()) return;
        if (TryPhysicsPush()) return;
        if (TryRadialEscape(targetPosition)) return;
        if (TryJumpToNearbyNavMesh(targetPosition)) return;

        // Last resort: complete path recalculation
        StartCoroutine(ForcePathRecalculation(targetPosition));
    }

    private bool TryWarpToLastValidPosition()
    {
        if (Vector3.Distance(lastValidPosition, transform.position) > 1f)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(lastValidPosition, out hit, 2f, areaMask))
            {
                navAgent.Warp(hit.position);
                if (showDebugLogs)
                    Debug.Log("[AIWaypointNavigator] Warped to last valid position");
                return true;
            }
        }
        return false;
    }

    private bool TryPhysicsPush()
    {
        if (!usePhysicsPush || rb == null) return false;

        Vector3 pushDirection = (currentDestination.position - transform.position).normalized;
        pushDirection.y = 0;

        rb.isKinematic = false;
        rb.AddForce(pushDirection * physicsPushForce, ForceMode.Impulse);

        StartCoroutine(ResetPhysicsAfterPush());

        if (showDebugLogs)
            Debug.Log("[AIWaypointNavigator] Applied physics push");

        return true;
    }

    private IEnumerator ResetPhysicsAfterPush()
    {
        yield return new WaitForSeconds(0.3f);
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }

    private bool TryRadialEscape(Vector3 targetPosition)
    {
        float[] distances = { 0.5f, 1f, 1.5f, 2f };
        int[] angles = { 0, 45, 90, 135, 180, 225, 270, 315 };

        foreach (float distance in distances)
        {
            foreach (int angle in angles)
            {
                Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                Vector3 escapePos = transform.position + direction * distance;

                NavMeshHit hit;
                if (NavMesh.SamplePosition(escapePos, out hit, unstuckRadius, areaMask))
                {
                    NavMeshPath testPath = new NavMeshPath();
                    if (navAgent.CalculatePath(hit.position, testPath) &&
                        testPath.status == NavMeshPathStatus.PathComplete)
                    {
                        navAgent.Warp(hit.position);
                        navAgent.SetPath(testPath);

                        if (showDebugLogs)
                            Debug.Log($"[AIWaypointNavigator] Escaped to position at distance {distance}");

                        return true;
                    }
                }
            }
        }
        return false;
    }

    private bool TryJumpToNearbyNavMesh(Vector3 targetPosition)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 5f, areaMask))
        {
            navAgent.Warp(hit.position);

            if (showDebugLogs)
                Debug.Log("[AIWaypointNavigator] Jumped to nearby NavMesh");

            return true;
        }
        return false;
    }

    private IEnumerator ForcePathRecalculation(Vector3 targetPosition)
    {
        if (showDebugLogs)
            Debug.Log("[AIWaypointNavigator] Force recalculating path");

        navAgent.ResetPath();
        yield return new WaitForSeconds(0.5f);

        if (navAgent.isOnNavMesh)
        {
            CalculateAndSetSmartPath(targetPosition);
        }
        else
        {
            TryWarpToNearestNavMesh();
            if (navAgent.isOnNavMesh)
            {
                CalculateAndSetSmartPath(targetPosition);
            }
        }
    }

    private IEnumerator HandleOffMeshLink()
    {
        OffMeshLinkData link = navAgent.currentOffMeshLinkData;
        if (!link.valid) yield break;

        navAgent.isStopped = true;

        if (animator != null)
        {
            animator.SetTrigger("Jump");
        }

        Vector3 startPos = navAgent.transform.position;
        Vector3 endPos = link.endPos + Vector3.up * navAgent.baseOffset;
        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // Parabolic arc
            float height = 4f * (t - t * t);
            Vector3 currentPos = Vector3.Lerp(startPos, endPos, t);
            currentPos.y += height;

            navAgent.transform.position = currentPos;

            yield return null;
        }

        navAgent.transform.position = endPos;
        navAgent.CompleteOffMeshLink();
        navAgent.isStopped = false;

        if (showDebugLogs)
            Debug.Log("[AIWaypointNavigator] Completed off-mesh link");
    }

    private void UpdateAnimator(float speed)
    {
        if (animator == null) return;

        float normalizedSpeed = speed / (runToDestinations ? runSpeed : walkSpeed);
        animator.SetFloat("Speed", normalizedSpeed * (runToDestinations ? 6f : 2f));
        animator.SetFloat("MotionSpeed", 1f);
    }

    private void FaceTarget(Vector3 targetPosition)
    {
        Vector3 direction = (targetPosition - transform.position).normalized;
        direction.y = 0;

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * angularSpeed / 60f);
        }
    }

    private void ResumeNormalBehavior()
    {
        isNavigating = false;
        currentDestination = null;
        unstuckAttempts = 0;

        if (npcManager != null)
        {
            npcManager.EnableNPC();
            npcManager.ResetBehavior();
        }

        if (showDebugLogs)
            Debug.Log("[AIWaypointNavigator] Resumed normal behavior");
    }

    public void StopNavigation()
    {
        if (navigationCoroutine != null)
        {
            StopCoroutine(navigationCoroutine);
            navigationCoroutine = null;
        }

        isNavigating = false;
        currentDestination = null;

        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
            navAgent.ResetPath();
        }

        UpdateAnimator(0f);
        OnNavigationStopped?.Invoke();
        ResumeNormalBehavior();
    }

    public bool IsNavigating()
    {
        return isNavigating;
    }

    public List<string> GetAllLocationNames()
    {
        List<string> names = new List<string>();
        foreach (var waypoint in namedWaypoints)
        {
            names.Add(waypoint.locationName);
        }
        return names;
    }

    public void AddWaypoint(string name, Transform waypoint, string[] alternateNames = null)
    {
        NamedWaypoint newWaypoint = new NamedWaypoint
        {
            locationName = name,
            waypoint = waypoint,
            alternateNames = alternateNames
        };

        namedWaypoints.Add(newWaypoint);

        if (showDebugLogs)
            Debug.Log($"[AIWaypointNavigator] Added waypoint: {name}");
    }

    void Update()
    {
        if (isNavigating && showDebugLogs && Time.frameCount % 60 == 0)
        {
            if (navAgent != null)
            {
                Debug.Log($"[Navigation Update] Velocity: {navAgent.velocity.magnitude:F2}, " +
                         $"Remaining: {navAgent.remainingDistance:F2}, " +
                         $"Has Path: {navAgent.hasPath}, " +
                         $"On Slope: {isOnSlope}");
            }
        }
    }

    [ContextMenu("Debug NavMeshAgent Status")]
    public void DebugNavMeshAgentStatus()
    {
        if (navAgent == null)
        {
            Debug.LogError("[AIWaypointNavigator] NavMeshAgent is NULL!");
            return;
        }

        Debug.Log("=== NavMeshAgent Status ===");
        Debug.Log($"Enabled: {navAgent.enabled}");
        Debug.Log($"Is On NavMesh: {navAgent.isOnNavMesh}");
        Debug.Log($"Has Path: {navAgent.hasPath}");
        Debug.Log($"Path Pending: {navAgent.pathPending}");
        Debug.Log($"Path Status: {navAgent.pathStatus}");
        Debug.Log($"Is Path Stale: {navAgent.isPathStale}");
        Debug.Log($"Remaining Distance: {navAgent.remainingDistance:F2}");
        Debug.Log($"Stopping Distance: {navAgent.stoppingDistance}");
        Debug.Log($"Speed: {navAgent.speed}");
        Debug.Log($"Velocity: {navAgent.velocity.magnitude:F2}");
        Debug.Log($"Update Position: {navAgent.updatePosition}");
        Debug.Log($"Update Rotation: {navAgent.updateRotation}");
        Debug.Log($"Avoidance Priority: {navAgent.avoidancePriority}");
        Debug.Log($"Obstacle Avoidance Type: {navAgent.obstacleAvoidanceType}");

        if (currentDestination != null)
        {
            Debug.Log($"Current Destination: {currentDestination.name} at {currentDestination.position}");
            float directDistance = Vector3.Distance(transform.position, currentDestination.position);
            Debug.Log($"Direct Distance: {directDistance:F2}");
        }

        Debug.Log($"Is Navigating: {isNavigating}");
        Debug.Log($"Stuck Attempts: {unstuckAttempts}");
        Debug.Log($"On Slope: {isOnSlope}");
    }

    [ContextMenu("Force Unstuck")]
    public void ForceUnstuck()
    {
        if (currentDestination != null)
        {
            HandleStuckSituation(currentDestination.position);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;

        // Draw waypoints
        Gizmos.color = waypointGizmoColor;
        foreach (var waypoint in namedWaypoints)
        {
            if (waypoint.waypoint != null)
            {
                Gizmos.DrawWireSphere(waypoint.waypoint.position, 0.5f);
                Gizmos.color = new Color(waypointGizmoColor.r, waypointGizmoColor.g, waypointGizmoColor.b, 0.3f);
                Gizmos.DrawLine(transform.position, waypoint.waypoint.position);

#if UNITY_EDITOR
                UnityEditor.Handles.Label(waypoint.waypoint.position + Vector3.up * 1f, waypoint.locationName);
#endif
            }
        }

        // Draw current destination
        if (currentDestination != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(currentDestination.position, 0.7f);
            Gizmos.DrawLine(transform.position, currentDestination.position);
        }

        // Draw NavMesh path
        if (showPathCorners && isNavigating && navAgent != null && navAgent.hasPath)
        {
            Gizmos.color = Color.blue;
            Vector3[] corners = navAgent.path.corners;
            for (int i = 0; i < corners.Length - 1; i++)
            {
                Gizmos.DrawLine(corners[i], corners[i + 1]);
                Gizmos.DrawWireSphere(corners[i], 0.2f);
            }
            if (corners.Length > 0)
            {
                Gizmos.DrawWireSphere(corners[corners.Length - 1], 0.2f);
            }
        }

        // Draw smoothed path
        if (useSmartPathfinding && smoothedPath.Count > 1)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < smoothedPath.Count - 1; i++)
            {
                Gizmos.DrawLine(smoothedPath[i], smoothedPath[i + 1]);
            }
        }

        // Draw agent detection sphere
        Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, unstuckRadius);

        // Draw look ahead direction
        if (isNavigating)
        {
            Gizmos.color = Color.yellow;
            Vector3 forward = navAgent != null ? navAgent.desiredVelocity.normalized : transform.forward;
            Gizmos.DrawRay(transform.position + Vector3.up, forward * lookAheadDistance);
        }

        // Draw last valid position
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(lastValidPosition, Vector3.one * 0.3f);
    }
}