using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class NPCController : MonoBehaviour
{
    [Header("Waypoints")]
    public Transform[] waypoints; // Array of waypoints for patrolling

    [Header("Movement Settings")]
    public float patrolSpeed = 2f; // Speed during patrol (matches walk in animator)
    public float chaseSpeed = 5f; // Speed during chase (matches run in animator)
    public float rotationSpeed = 10f; // Increased for smoother turning
    public float waypointReachDistance = 0.5f; // Distance to consider waypoint reached
    public float gravity = -9.81f; // Gravity force
    public float slopeLimit = 45f; // Maximum slope angle in degrees
    public float stepOffset = 0.3f; // How high the NPC can step up
    public float movementSmoothing = 0.1f; // For lerping movement direction

    [Header("Detection Settings")]
    public float detectionRadius = 10f; // Radius to detect player
    public LayerMask playerLayer; // Layer mask for the player
    public string playerTag = "Player"; // Tag of the player GameObject

    [Header("Follow/Chase Settings")]
    [SerializeField] private bool _shouldChase = false;
    public float followStopDistance = 2f; // Distance from player where NPC stops following
    public float followResumeDistance = 4f; // Distance from player where NPC resumes following
    public float personalSpaceRadius = 1f; // Minimum distance NPC keeps from player

    [Header("Obstacle Avoidance")]
    public LayerMask obstacleLayer = -1; // What layers to consider as obstacles
    public float obstacleDetectionDistance = 1.5f; // How far ahead to check for obstacles
    public float avoidanceRadius = 0.5f; // Radius for obstacle detection
    public int avoidanceRayCount = 3; // Number of rays for obstacle detection
    public float stuckThreshold = 0.1f; // Speed below which NPC is considered stuck
    public float stuckTime = 2f; // Time to wait before considering NPC stuck (randomized per instance)
    public float pathRecalculationCooldown = 1.5f; // Minimum time between path recalculations

    [Header("Slope Handling")]
    public float groundCheckDistance = 0.2f; // Distance to check for ground
    public float slopeCheckDistance = 1f; // Distance ahead to check for slopes
    public LayerMask groundLayer = -1; // What layers to consider as ground

    [Header("Waypoint Pause Settings")]
    public float randomPauseChance = 0.3f; // Chance (0-1) of a pause at waypoints
    public Vector2 randomPauseDuration = new Vector2(0.5f, 1.5f); // Range for pause duration at waypoints

    [Header("Animation Settings")]
    public float animationDampTime = 0.1f; // Damping for smooth speed changes

    [Header("Debug Info (Read Only)")]
    [SerializeField] private bool isChasing = false;
    [SerializeField] private bool isManuallyControlled = false;
    [SerializeField] private bool isMovementStopped = false;
    [SerializeField] private bool isReturningToPosition = false;
    [SerializeField] private bool isStuck = false;
    [SerializeField] private bool isAvoidingObstacle = false;
    [SerializeField] private Vector3 currentTargetPosition;

    private CharacterController characterController;
    private Animator animator;
    private NavMeshPath navMeshPath;
    private int currentWaypointIndex = 0;
    private int currentPathIndex = 0;
    private bool hasPath = false;
    private Transform playerTransform;
    private Vector3 lastPlayerPosition;
    private Vector3 targetReturnPosition;
    private float chasePathRecalcTimer = 0f;
    private const float chaseRecalcInterval = 0.5f;
    private Vector3 velocity;

    // Obstacle avoidance variables
    private float lastMoveTime;
    private Vector3 lastPosition;
    private float stuckTimer = 0f;
    private float lastPathRecalcTime = 0f;
    private Vector3 avoidanceDirection;
    private float avoidanceTimer = 0f;
    private const float avoidanceTime = 1f;

    // Slope detection variables
    private bool isOnSlope = false;
    private Vector3 slopeNormal = Vector3.up;
    private float currentSlopeAngle = 0f;

    // AI state variables
    private float currentAnimatorSpeed = 0f; // For lerping animation speed
    private Vector3 smoothedMoveDirection; // For fluid movement
    private float waypointPauseTimer = 0f; // For pausing at waypoints
    private float instanceStuckTime; // Instance-specific randomized stuck time
    private float instanceRandomPauseChance; // Instance-specific pause chance
    private Vector2 instanceRandomPauseDuration; // Instance-specific pause duration

    // Follow state variables
    private bool isFollowingPlayer = false;
    private Vector3 lastFollowPosition;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        navMeshPath = new NavMeshPath();
        lastPosition = transform.position;
        lastMoveTime = Time.time;

        characterController.slopeLimit = slopeLimit;
        characterController.stepOffset = stepOffset;

        // Randomize per-instance values to desynchronize NPCs
        instanceStuckTime = stuckTime + Random.Range(-0.5f, 0.5f);
        instanceRandomPauseChance = randomPauseChance + Random.Range(-0.1f, 0.1f);
        instanceRandomPauseDuration = new Vector2(
            randomPauseDuration.x + Random.Range(-0.2f, 0.2f),
            randomPauseDuration.y + Random.Range(-0.2f, 0.2f)
        );
        stuckTimer = Random.Range(0f, instanceStuckTime / 2f); // Initial offset

        if (waypoints == null || waypoints.Length == 0)
        {
            // Debug.LogWarning($"[NPCController] No waypoints assigned to {gameObject.name}.");
        }

        // Debug.Log($"[NPCController] {gameObject.name} initialized with fluid AI behavior");
    }

    void Update()
    {
        CheckSlope();
        ApplyGravityWithSlope();

        bool isGrounded = IsGrounded();
        animator.SetBool("Grounded", isGrounded);
        animator.SetBool("FreeFall", !isGrounded && velocity.y < -2f);

        CheckIfStuck();

        if (isMovementStopped || waypointPauseTimer > 0)
        {
            StopAllMovement();
            if (waypointPauseTimer > 0)
            {
                waypointPauseTimer -= Time.deltaTime;
                if (waypointPauseTimer <= 0)
                {
                    currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                }
            }
        }
        else if (isReturningToPosition)
        {
            ReturnToTargetPosition();
        }
        else if (isManuallyControlled && isChasing && playerTransform != null)
        {
            ChasePlayer();
        }
        else if (isFollowingPlayer && playerTransform != null)
        {
            FollowPlayerWithPersonalSpace();
        }
        else if (!isManuallyControlled)
        {
            DetectPlayer();
            if (isChasing && playerTransform != null)
            {
                ChasePlayer();
            }
            else
            {
                Patrol();
            }
        }
        else
        {
            Patrol();
        }

        animator.SetBool("Jump", false);
        UpdateDebugInfo();
    }

    // NEW METHOD: Toggle chase/follow mode
    public void ToggleFollowPlayer()
    {
        if (playerTransform == null)
        {
            // Try to find player if not already assigned
            GameObject player = GameObject.FindGameObjectWithTag(playerTag);
            if (player != null)
            {
                playerTransform = player.transform;
            }
            else
            {
                Debug.LogWarning($"[NPCController] No player found with tag: {playerTag}");
                return;
            }
        }

        isFollowingPlayer = !isFollowingPlayer;
        isManuallyControlled = isFollowingPlayer;

        if (isFollowingPlayer)
        {
            // Start following
            isChasing = true;
            hasPath = false;
            lastFollowPosition = playerTransform.position;
            Debug.Log($"[NPCController] {gameObject.name} started following player");
        }
        else
        {
            // Stop following and resume patrol
            isChasing = false;
            hasPath = false;
            ResumePatrol();
            Debug.Log($"[NPCController] {gameObject.name} stopped following player");
        }
    }

    // NEW METHOD: Follow player with personal space
    private void FollowPlayerWithPersonalSpace()
    {
        if (playerTransform == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        Vector3 playerPosition = playerTransform.position;

        // Check if player has moved enough to recalculate path
        float playerMoveDistance = Vector3.Distance(playerPosition, lastFollowPosition);
        bool shouldRecalculate = playerMoveDistance > 1f || !hasPath;

        // If player is too close, stop moving and maintain personal space
        if (distanceToPlayer <= personalSpaceRadius)
        {
            StopAllMovement();

            // Face the player when too close
            Vector3 directionToPlayer = (playerTransform.position - transform.position).normalized;
            FaceDirection(directionToPlayer);

            return;
        }

        // If player is within follow stop distance but beyond personal space, stop following
        if (distanceToPlayer <= followStopDistance)
        {
            StopAllMovement();
            lastFollowPosition = playerPosition;
            return;
        }

        // If player moved beyond resume distance or we need to recalculate, follow again
        if (distanceToPlayer > followResumeDistance || shouldRecalculate)
        {
            chasePathRecalcTimer += Time.deltaTime;
            if (chasePathRecalcTimer >= chaseRecalcInterval || !hasPath || shouldRecalculate)
            {
                chasePathRecalcTimer = 0f;

                // Calculate target position with personal space offset
                Vector3 directionToPlayer = (playerPosition - transform.position).normalized;
                Vector3 targetPosition = playerPosition - directionToPlayer * (followStopDistance - 0.2f);

                CalculatePath(targetPosition);
                lastFollowPosition = playerPosition;
            }

            if (hasPath)
            {
                FollowPathWithAvoidance(patrolSpeed);
            }
        }
        else
        {
            // Player is within acceptable distance but not too close - maintain position
            StopAllMovement();
        }
    }

    private bool IsGrounded()
    {
        Vector3 origin = transform.position + characterController.center;
        float checkDistance = (characterController.height / 2f) + groundCheckDistance;

        return Physics.CheckSphere(origin, characterController.radius, groundLayer) ||
               Physics.Raycast(origin, Vector3.down, checkDistance, groundLayer);
    }

    private void CheckSlope()
    {
        Vector3 origin = transform.position + characterController.center;
        Vector3 direction = Vector3.down;
        float checkDistance = (characterController.height / 2f) + groundCheckDistance;

        RaycastHit hit;
        if (Physics.Raycast(origin, direction, out hit, checkDistance, groundLayer))
        {
            slopeNormal = hit.normal;
            currentSlopeAngle = Vector3.Angle(Vector3.up, slopeNormal);
            isOnSlope = currentSlopeAngle > 1f && currentSlopeAngle <= slopeLimit;
        }
        else
        {
            slopeNormal = Vector3.up;
            currentSlopeAngle = 0f;
            isOnSlope = false;
        }
    }

    private void ApplyGravityWithSlope()
    {
        bool isGrounded = IsGrounded();

        if (isGrounded)
        {
            if (isOnSlope && currentSlopeAngle <= slopeLimit)
            {
                velocity.y = -2f;
            }
            else
            {
                if (velocity.y < 0)
                {
                    velocity.y = -2f;
                }
            }
        }
        else
        {
            velocity.y += gravity * Time.deltaTime;
        }

        Vector3 gravityMovement = new Vector3(0, velocity.y, 0) * Time.deltaTime;
        characterController.Move(gravityMovement);
    }

    private void CheckIfStuck()
    {
        float currentSpeed = characterController.velocity.magnitude;

        if (currentSpeed < stuckThreshold && hasPath && !isMovementStopped && waypointPauseTimer <= 0)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer >= instanceStuckTime)
            {
                isStuck = true;
                HandleStuckSituation();
                //Debug.Log($"[NPCController] {gameObject.name} is stuck, recalculating path");
            }
        }
        else
        {
            isStuck = false;
            stuckTimer = 0f;
        }
    }

    private void HandleStuckSituation()
    {
        //Debug.Log($"[NPCController] {gameObject.name} is stuck, recalculating path");

        Vector3 randomOffset = new Vector3(
            Random.Range(-0.5f, 0.5f),
            0,
            Random.Range(-0.5f, 0.5f)
        );

        Vector3 newTarget = currentTargetPosition + randomOffset;
        hasPath = false;
        lastPathRecalcTime = Time.time;

        CalculatePath(newTarget);

        if (!hasPath)
        {
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(newTarget, out navHit, 5f, NavMesh.AllAreas))
            {
                CalculatePath(navHit.position);
            }
        }

        isStuck = false;
    }

    private Vector3 GetObstacleAvoidanceDirection()
    {
        Vector3 forward = transform.forward;
        Vector3 avoidDirection = Vector3.zero;
        bool obstacleDetected = false;

        for (int i = 0; i < avoidanceRayCount; i++)
        {
            float angle = -30f + (60f / (avoidanceRayCount - 1)) * i;
            Vector3 rayDirection = Quaternion.AngleAxis(angle, Vector3.up) * forward;
            Vector3 rayOrigin = transform.position + Vector3.up * (characterController.height / 2f);

            if (Physics.Raycast(rayOrigin, rayDirection, out RaycastHit hit, obstacleDetectionDistance, obstacleLayer))
            {
                float obstacleHeight = hit.point.y - transform.position.y;
                if (obstacleHeight > stepOffset)
                {
                    obstacleDetected = true;
                    avoidDirection -= rayDirection * (1f - (float)i / (avoidanceRayCount - 1));
                }
            }
            else
            {
                avoidDirection += rayDirection * 0.3f;
            }
        }

        Vector3 sphereOrigin = transform.position + Vector3.up * (characterController.height / 2f);
        if (Physics.SphereCast(sphereOrigin, avoidanceRadius, forward, out RaycastHit sphereHit, obstacleDetectionDistance, obstacleLayer))
        {
            float obstacleHeight = sphereHit.point.y - transform.position.y;
            if (obstacleHeight > stepOffset)
            {
                obstacleDetected = true;
                Vector3 hitDirection = (sphereHit.point - transform.position).normalized;
                avoidDirection -= hitDirection;
            }
        }

        isAvoidingObstacle = obstacleDetected;

        if (obstacleDetected && avoidDirection.magnitude > 1.5f)
        {
            HandleStuckSituation();
            // Debug.Log($"[NPCController] {gameObject.name} detected significant obstacle, recalculating path");
        }

        return obstacleDetected ? avoidDirection.normalized : Vector3.zero;
    }

    private void DetectPlayer()
    {
        if (isManuallyControlled) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius, playerLayer);
        isChasing = false;
        playerTransform = null;

        foreach (Collider hit in hits)
        {
            if (hit.CompareTag(playerTag))
            {
                Vector3 directionToPlayer = (hit.transform.position - transform.position).normalized;
                Ray ray = new Ray(transform.position + Vector3.up * 1f, directionToPlayer);
                RaycastHit rayHit;

                if (Physics.Raycast(ray, out rayHit, detectionRadius))
                {
                    if (rayHit.collider.CompareTag(playerTag))
                    {
                        isChasing = true;
                        playerTransform = hit.transform;
                        lastPlayerPosition = playerTransform.position;
                        break;
                    }
                }
            }
        }
    }

    private void Patrol()
    {
        if (waypoints.Length == 0)
        {
            SetAnimatorSpeed(0f);
            if (Random.value < 0.01f)
            {
                float randomYRotation = Random.Range(-15f, 15f);
                transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + randomYRotation, 0f);
            }
            return;
        }

        if (!hasPath)
        {
            CalculatePath(waypoints[currentWaypointIndex].position);
        }

        if (hasPath)
        {
            FollowPathWithAvoidance(patrolSpeed);
        }
    }

    private void ChasePlayer()
    {
        if (_shouldChase)
        {
            chasePathRecalcTimer += Time.deltaTime;
            if (chasePathRecalcTimer >= chaseRecalcInterval || !hasPath)
            {
                chasePathRecalcTimer = 0f;
                Vector3 targetPos = isManuallyControlled ? lastPlayerPosition :
                                   (playerTransform != null ? playerTransform.position : lastPlayerPosition);

                lastPlayerPosition = targetPos;
                CalculatePath(lastPlayerPosition);
            }

            if (hasPath)
            {
                FollowPathWithAvoidance(chaseSpeed);
            }
        }
    }

    private void ReturnToTargetPosition()
    {
        if (!hasPath)
        {
            CalculatePath(targetReturnPosition);
        }

        if (hasPath)
        {
            FollowPathWithAvoidance(patrolSpeed);

            float distanceToTarget = Vector3.Distance(transform.position, targetReturnPosition);
            if (distanceToTarget < waypointReachDistance)
            {
                isReturningToPosition = false;
                hasPath = false;
                SetAnimatorSpeed(0f);
                //  Debug.Log($"[NPCController] {gameObject.name} reached target return position");
            }
        }
    }

    private void CalculatePath(Vector3 targetPosition)
    {
        if (Time.time - lastPathRecalcTime < pathRecalculationCooldown)
        {
            return;
        }

        currentTargetPosition = targetPosition;
        lastPathRecalcTime = Time.time;

        hasPath = NavMesh.CalculatePath(transform.position, targetPosition, NavMesh.AllAreas, navMeshPath);

        if (hasPath && navMeshPath.corners.Length > 1)
        {
            currentPathIndex = 1;
            // Debug.Log($"[NPCController] {gameObject.name} calculated path with {navMeshPath.corners.Length} corners");
        }
        else
        {
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(targetPosition, out navHit, 5f, NavMesh.AllAreas))
            {
                hasPath = NavMesh.CalculatePath(transform.position, navHit.position, NavMesh.AllAreas, navMeshPath);
                if (hasPath && navMeshPath.corners.Length > 1)
                {
                    currentPathIndex = 1;
                    // Debug.Log($"[NPCController] {gameObject.name} found alternative path to {navHit.position}");
                }
            }

            if (!hasPath)
            {
                SetAnimatorSpeed(0f);
                // Debug.LogWarning($"[NPCController] {gameObject.name} could not calculate path to {targetPosition}");
            }
        }
    }

    private void FollowPathWithAvoidance(float targetSpeed)
    {
        if (!hasPath || currentPathIndex >= navMeshPath.corners.Length)
        {
            hasPath = false;
            SetAnimatorSpeed(0f);

            if (!isChasing && !isReturningToPosition && waypoints.Length > 0)
            {
                if (Random.value < instanceRandomPauseChance)
                {
                    waypointPauseTimer = Random.Range(instanceRandomPauseDuration.x, instanceRandomPauseDuration.y);
                }
                else
                {
                    currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                }
            }
            return;
        }

        Vector3 targetPosition = navMeshPath.corners[currentPathIndex];
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0;

        Vector3 moveDirection = direction.normalized;

        Vector3 randomDeviation = new Vector3(Random.Range(-0.1f, 0.1f), 0f, Random.Range(-0.1f, 0.1f));
        moveDirection += randomDeviation;
        moveDirection.Normalize();

        smoothedMoveDirection = Vector3.Lerp(smoothedMoveDirection, moveDirection, movementSmoothing);

        Vector3 avoidanceDir = GetObstacleAvoidanceDirection();
        if (avoidanceDir != Vector3.zero)
        {
            smoothedMoveDirection = Vector3.Lerp(smoothedMoveDirection, avoidanceDir, 0.4f).normalized;
            avoidanceTimer = avoidanceTime;
        }
        else if (avoidanceTimer > 0)
        {
            avoidanceTimer -= Time.deltaTime;
            if (avoidanceDirection != Vector3.zero)
            {
                smoothedMoveDirection = Vector3.Lerp(smoothedMoveDirection, avoidanceDirection, 0.2f).normalized;
            }
        }

        if (avoidanceDir != Vector3.zero)
        {
            avoidanceDirection = avoidanceDir;
        }

        if (smoothedMoveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(smoothedMoveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        Vector3 movement;
        if (isOnSlope && currentSlopeAngle <= slopeLimit)
        {
            movement = Vector3.ProjectOnPlane(smoothedMoveDirection, slopeNormal).normalized * targetSpeed * Time.deltaTime;
        }
        else
        {
            movement = smoothedMoveDirection * targetSpeed * Time.deltaTime;
        }

        characterController.Move(movement);

        SetAnimatorSpeed(targetSpeed);

        float distanceToTarget = Vector3.Distance(
            new Vector3(transform.position.x, 0, transform.position.z),
            new Vector3(targetPosition.x, 0, targetPosition.z)
        );

        if (distanceToTarget < waypointReachDistance)
        {
            currentPathIndex++;
        }

        lastPosition = transform.position;
        lastMoveTime = Time.time;
    }

    private void StopAllMovement()
    {
        hasPath = false;
        isAvoidingObstacle = false;
        avoidanceTimer = 0f;
        SetAnimatorSpeed(0f);
    }

    private void SetAnimatorSpeed(float targetSpeed)
    {
        float desiredSpeed = (targetSpeed <= 0.1f || waypointPauseTimer > 0) ? 0f : (targetSpeed <= 3.5f ? 2f : 6f);

        currentAnimatorSpeed = Mathf.Lerp(currentAnimatorSpeed, desiredSpeed, Time.deltaTime / animationDampTime);

        animator.SetFloat("Speed", currentAnimatorSpeed, animationDampTime, Time.deltaTime);
        animator.SetFloat("MotionSpeed", 1f);
    }

    private void UpdateDebugInfo()
    {
        if (playerTransform != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        }
    }

    public void SetChaseMode(bool enabled)
    {
        isManuallyControlled = true;
        isChasing = enabled;
        isMovementStopped = false;
        isReturningToPosition = false;

        if (!enabled)
        {
            playerTransform = null;
            hasPath = false;
        }

        //Debug.Log($"[NPCController] {gameObject.name} chase mode: {enabled}");
    }

    public void SetChaseTarget(Vector3 targetPosition)
    {
        if (isChasing && isManuallyControlled)
        {
            lastPlayerPosition = targetPosition;
            hasPath = false;
            chasePathRecalcTimer = chaseRecalcInterval;
        }
    }

    public void SetChaseTarget(Transform target)
    {
        if (isManuallyControlled)
        {
            playerTransform = target;
            if (target != null)
            {
                lastPlayerPosition = target.position;
                isChasing = true;
                hasPath = false;
            }
        }
    }

    public void StopMovement()
    {
        isMovementStopped = true;
        isChasing = false;
        isReturningToPosition = false;
        hasPath = false;

        // Debug.Log($"[NPCController] {gameObject.name} movement stopped");
    }

    public void SetReturnToPosition(Vector3 position)
    {
        targetReturnPosition = position;
        isReturningToPosition = true;
        isMovementStopped = false;
        isChasing = false;
        isManuallyControlled = true;
        hasPath = false;

        // Debug.Log($"[NPCController] {gameObject.name} returning to position: {position}");
    }

    public void ResumePatrol()
    {
        isManuallyControlled = false;
        isChasing = false;
        isMovementStopped = false;
        isReturningToPosition = false;
        isStuck = false;
        isAvoidingObstacle = false;
        isFollowingPlayer = false;
        hasPath = false;
        playerTransform = null;
        avoidanceTimer = 0f;

        //Debug.Log($"[NPCController] {gameObject.name} resumed patrol");
    }

    public void FaceDirection(Vector3 direction)
    {
        if (direction != Vector3.zero)
        {
            Vector3 lookDirection = new Vector3(direction.x, 0, direction.z).normalized;
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    public void FacePlayer()
    {
        if (playerTransform != null)
        {
            Vector3 directionToPlayer = (playerTransform.position - transform.position).normalized;
            FaceDirection(directionToPlayer);
        }
    }

    public void FaceTarget(Vector3 targetPosition)
    {
        Vector3 direction = (targetPosition - transform.position).normalized;
        FaceDirection(direction);
    }

    public void SetMovementSpeeds(float newPatrolSpeed, float newChaseSpeed)
    {
        patrolSpeed = newPatrolSpeed;
        chaseSpeed = newChaseSpeed;
    }

    public void RecalculatePath()
    {
        hasPath = false;
        currentPathIndex = 0;
        lastPathRecalcTime = 0f;
    }

    // NEW: Public method to check if NPC is following player
    public bool IsFollowingPlayer() => isFollowingPlayer;

    public bool IsMoving() => hasPath && !isMovementStopped && waypointPauseTimer <= 0 && characterController.velocity.magnitude > 0.1f;
    public bool IsChasing() => isChasing;
    public bool IsStopped() => isMovementStopped;
    public bool IsReturning() => isReturningToPosition;
    public bool IsManuallyControlled() => isManuallyControlled;
    public bool IsStuck() => isStuck;
    public bool IsAvoidingObstacles() => isAvoidingObstacle;
    public Vector3 GetCurrentTarget() => currentTargetPosition;
    public Transform GetPlayerTransform() => playerTransform;
    public float GetDistanceToTarget()
    {
        if (hasPath && currentPathIndex < navMeshPath.corners.Length)
        {
            return Vector3.Distance(transform.position, navMeshPath.corners[currentPathIndex]);
        }
        return float.MaxValue;
    }
    public bool HasReachedDestination() => !hasPath || currentPathIndex >= navMeshPath.corners.Length;
    public float GetSlopeAngle() => currentSlopeAngle;
    public bool IsOnSlope() => isOnSlope;

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // NEW: Green gizmos for follow distances
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, followResumeDistance);
        Gizmos.DrawWireSphere(transform.position, followStopDistance);

        // NEW: Personal space radius (darker green)
        Gizmos.color = new Color(0f, 0.7f, 0f, 1f);
        Gizmos.DrawWireSphere(transform.position, personalSpaceRadius);

        if (Application.isPlaying)
        {
            Vector3 forward = transform.forward;
            Vector3 rayOrigin = transform.position + Vector3.up * (characterController.height / 2f);

            Gizmos.color = isAvoidingObstacle ? Color.red : Color.cyan;
            Gizmos.DrawRay(rayOrigin, forward * obstacleDetectionDistance);

            for (int i = 0; i < avoidanceRayCount; i++)
            {
                float angle = -30f + (60f / (avoidanceRayCount - 1)) * i;
                Vector3 rayDirection = Quaternion.AngleAxis(angle, Vector3.up) * forward;

                if (Physics.Raycast(rayOrigin, rayDirection, obstacleDetectionDistance, obstacleLayer))
                {
                    Gizmos.color = Color.red;
                }
                else
                {
                    Gizmos.color = Color.green;
                }
                Gizmos.DrawRay(rayOrigin, rayDirection * obstacleDetectionDistance);
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(rayOrigin + forward * obstacleDetectionDistance, avoidanceRadius);
        }

        if (waypoints != null)
        {
            Gizmos.color = Color.blue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null)
                {
                    Gizmos.DrawWireSphere(waypoints[i].position, 0.3f);
                    if (i == currentWaypointIndex)
                    {
                        Gizmos.color = Color.red;
                        Gizmos.DrawWireSphere(waypoints[i].position, 0.5f);
                        Gizmos.color = Color.blue;
                    }
                }
            }
        }

        if (hasPath && navMeshPath.corners.Length > 1)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < navMeshPath.corners.Length - 1; i++)
            {
                Gizmos.DrawLine(navMeshPath.corners[i], navMeshPath.corners[i + 1]);
            }

            if (currentPathIndex < navMeshPath.corners.Length)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(navMeshPath.corners[currentPathIndex], 0.2f);
            }
        }

        if (isReturningToPosition)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(targetReturnPosition, Vector3.one * 0.5f);
            Gizmos.DrawLine(transform.position, targetReturnPosition);
        }

        if (isChasing && playerTransform != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position + Vector3.up, playerTransform.position + Vector3.up);
        }

        if (Application.isPlaying)
        {
            Vector3 origin = transform.position + characterController.center;
            float checkDistance = (characterController.height / 2f) + groundCheckDistance;

            Gizmos.color = IsGrounded() ? Color.green : Color.red;
            Gizmos.DrawWireSphere(origin, characterController.radius);
            Gizmos.DrawRay(origin, Vector3.down * checkDistance);
        }

        if (Application.isPlaying && isOnSlope)
        {
            Gizmos.color = Color.yellow;
            Vector3 slopeStart = transform.position + Vector3.up * 0.1f;
            Gizmos.DrawRay(slopeStart, slopeNormal * 2f);

#if UNITY_EDITOR
            Vector3 labelPos = slopeStart + slopeNormal * 2.5f;
            UnityEditor.Handles.Label(labelPos, $"Slope: {currentSlopeAngle:F1}°");
#endif
        }

        if (Application.isPlaying)
        {
            Vector3 labelPos = transform.position + Vector3.up * 2f;
            string state = isMovementStopped ? "STOPPED" :
                          waypointPauseTimer > 0 ? "PAUSED" :
                          isReturningToPosition ? "RETURNING" :
                          isFollowingPlayer ? "FOLLOWING" :
                          isChasing ? "CHASING" : "PATROLLING";

            string additionalInfo = "";
            if (isStuck) additionalInfo += " [STUCK]";
            if (isAvoidingObstacle) additionalInfo += " [AVOIDING]";
            if (isOnSlope) additionalInfo += $" [SLOPE:{currentSlopeAngle:F0}°]";
            if (waypointPauseTimer > 0) additionalInfo += $" [PAUSE:{waypointPauseTimer:F1}s]";

#if UNITY_EDITOR
            UnityEditor.Handles.Label(labelPos, $"{gameObject.name}\n{state}{additionalInfo}");
#endif
        }
    }
}