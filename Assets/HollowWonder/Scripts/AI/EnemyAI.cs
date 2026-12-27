using UnityEngine;

/// <summary>
/// Prototype enemy brain with three states: Patrol, Chase and Return.
///
/// Patrol follows an EnemyPatrolRoute. If the player is inside the detection
/// radius and a raycast confirms an unobstructed line of sight, the enemy
/// switches to Chase. It loses interest beyond the lose-target radius or after
/// briefly losing sight, then walks back to the patrol route.
///
/// Movement uses a CharacterController, so walls and furniture physically stop
/// it. A short sphere-cast "whisker" steers around obstacles instead of pushing
/// straight into them. There is no attack, damage or health in this milestone.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public class EnemyAI : MonoBehaviour
{
    public enum State
    {
        Patrol,
        Chase,
        Return
    }

    [Header("Target")]
    [Tooltip("Usually Alice. If empty, the object with the Player tag is found on start.")]
    public Transform target;
    public string targetTag = "Player";

    [Header("Detection")]
    public float detectionRadius = 7f;
    public float loseTargetRadius = 12f;
    [Tooltip("Height of the enemy's eye above its feet when checking line of sight.")]
    public float eyeHeight = 1.45f;
    [Tooltip("Height on the target that the enemy looks at.")]
    public float targetChestHeight = 1.1f;
    [Tooltip("How often the line-of-sight raycast is refreshed, in seconds.")]
    public float sightCheckInterval = 0.12f;
    [Tooltip("Chase continues toward the last seen position for this long after sight is lost.")]
    public float loseSightGrace = 3f;

    [Header("Movement")]
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 3.2f;
    public float acceleration = 10f;
    public float turnSpeed = 540f;
    public float gravity = -18f;
    public float waypointTolerance = 0.3f;
    public float waypointPause = 1.2f;
    public float chaseStopDistance = 1.15f;

    [Header("Patrol")]
    public EnemyPatrolRoute patrolRoute;
    public int startWaypoint;

    [Header("Obstacle Avoidance")]
    public float probeDistance = 1f;
    public float probeRadius = 0.3f;
    public float probeHeight = 0.9f;
    public float avoidanceAngle = 55f;

    [Header("Debug")]
    public bool logStateChanges;

    [Header("Animation (optional)")]
    [Tooltip("Optional Animator on the enemy visual. When assigned/available, Speed (current m/s) and Running (Chase state) are driven every Step.")]
    public Animator animator;
    public string animatorSpeedParameter = "Speed";
    public string animatorRunningParameter = "Running";

    public State CurrentState { get; private set; } = State.Patrol;
    public int CurrentWaypointIndex => waypointIndex;
    public int LapsCompleted { get; private set; }
    public Vector3 LastKnownTargetPosition { get; private set; }
    public bool HasLineOfSightToTarget => hasLineOfSight;
    public float CurrentSpeed => currentSpeed;

    CharacterController controller;
    int waypointIndex;
    float pauseTimer;
    float verticalVelocity;
    float currentSpeed;
    float simTime;
    float sightTimer;
    float lastSeenTime = float.NegativeInfinity;
    float stuckTimer;
    bool hasLineOfSight;
    bool initialised;
    bool returnPointChosen;
    int animatorSpeedHash;
    int animatorRunningHash;
    bool hasAnimatorSpeed;
    bool hasAnimatorRunning;

    void Awake()
    {
        EnsureInitialised();
    }

    void Start()
    {
        EnsureInitialised();
    }

    void Update()
    {
        Step(Time.deltaTime);
    }

    /// <summary>
    /// Advances the brain by one time step. Update calls this with Time.deltaTime;
    /// the batch-mode validation calls it directly so patrols can be simulated
    /// without entering Play mode.
    /// </summary>
    public void Step(float deltaTime)
    {
        EnsureInitialised();
        if (deltaTime <= 0f) return;

        // A long editor frame should not make the capsule tunnel through walls.
        deltaTime = Mathf.Min(deltaTime, 0.05f);
        simTime += deltaTime;

        UpdateSenses(deltaTime);

        Vector3 moveDirection = Vector3.zero;
        float desiredSpeed = 0f;

        switch (CurrentState)
        {
            case State.Patrol:
                PatrolTick(deltaTime, ref moveDirection, ref desiredSpeed);
                break;
            case State.Chase:
                ChaseTick(deltaTime, ref moveDirection, ref desiredSpeed);
                break;
            case State.Return:
                ReturnTick(deltaTime, ref moveDirection, ref desiredSpeed);
                break;
        }

        ApplyMovement(moveDirection, desiredSpeed, deltaTime);
        DriveAnimator();
    }

    void EnsureInitialised()
    {
        if (initialised) return;

        controller = GetComponent<CharacterController>();
        if (target == null && !string.IsNullOrEmpty(targetTag))
        {
            GameObject player = GameObject.FindGameObjectWithTag(targetTag);
            if (player != null) target = player.transform;
        }

        if (patrolRoute == null) patrolRoute = GetComponentInChildren<EnemyPatrolRoute>();
        if (patrolRoute != null && patrolRoute.Count > 0)
            waypointIndex = Mathf.Clamp(startWaypoint, 0, patrolRoute.Count - 1);

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animatorSpeedHash = Animator.StringToHash(animatorSpeedParameter);
            animatorRunningHash = Animator.StringToHash(animatorRunningParameter);
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == animatorSpeedHash && p.type == AnimatorControllerParameterType.Float) hasAnimatorSpeed = true;
                else if (p.nameHash == animatorRunningHash && p.type == AnimatorControllerParameterType.Bool) hasAnimatorRunning = true;
            }
        }

        LastKnownTargetPosition = transform.position;
        CurrentState = State.Patrol;
        initialised = true;
    }

    void DriveAnimator()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        // Edit-mode validation steps the FSM without a running Animator; only drive real instances.
        if (!animator.isInitialized) return;
        if (hasAnimatorSpeed) animator.SetFloat(animatorSpeedHash, currentSpeed);
        if (hasAnimatorRunning) animator.SetBool(animatorRunningHash, CurrentState == State.Chase);
    }

    void UpdateSenses(float deltaTime)
    {
        sightTimer -= deltaTime;
        if (sightTimer > 0f) return;

        sightTimer = Mathf.Max(0.02f, sightCheckInterval);
        hasLineOfSight = ComputeLineOfSight();

        if (hasLineOfSight)
        {
            lastSeenTime = simTime;
            LastKnownTargetPosition = target.position;
        }
    }

    bool ComputeLineOfSight()
    {
        if (target == null) return false;

        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 chest = target.position + Vector3.up * targetChestHeight;
        Vector3 delta = chest - eye;
        float distance = delta.magnitude;

        if (distance > detectionRadius) return false;
        if (distance < 0.01f) return true;

        RaycastHit[] hits = Physics.RaycastAll(eye, delta / distance, distance,
            ~0, QueryTriggerInteraction.Ignore);

        Transform nearest = null;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Transform hitTransform = hits[i].collider.transform;
            if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;
            if (hits[i].distance < nearestDistance)
            {
                nearestDistance = hits[i].distance;
                nearest = hitTransform;
            }
        }

        if (nearest == null) return true;
        return nearest == target || nearest.IsChildOf(target);
    }

    void PatrolTick(float deltaTime, ref Vector3 moveDirection, ref float desiredSpeed)
    {
        if (CanStartChase())
        {
            SetState(State.Chase);
            ChaseTick(deltaTime, ref moveDirection, ref desiredSpeed);
            return;
        }

        if (pauseTimer > 0f)
        {
            pauseTimer -= deltaTime;
            return;
        }

        if (patrolRoute == null || patrolRoute.Count == 0) return;

        Vector3 waypoint = patrolRoute.GetPoint(waypointIndex);
        Vector3 toWaypoint = waypoint - transform.position;
        toWaypoint.y = 0f;

        if (toWaypoint.magnitude <= waypointTolerance)
        {
            waypointIndex++;
            if (waypointIndex >= patrolRoute.Count)
            {
                waypointIndex = 0;
                LapsCompleted++;
            }

            pauseTimer = waypointPause;
            return;
        }

        moveDirection = toWaypoint.normalized;
        desiredSpeed = patrolSpeed;
    }

    void ChaseTick(float deltaTime, ref Vector3 moveDirection, ref float desiredSpeed)
    {
        if (target == null)
        {
            SetState(State.Return);
            ReturnTick(deltaTime, ref moveDirection, ref desiredSpeed);
            return;
        }

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance > loseTargetRadius)
        {
            SetState(State.Return);
            ReturnTick(deltaTime, ref moveDirection, ref desiredSpeed);
            return;
        }

        if (hasLineOfSight)
        {
            LastKnownTargetPosition = target.position;
            lastSeenTime = simTime;
        }
        else if (simTime - lastSeenTime > loseSightGrace)
        {
            SetState(State.Return);
            ReturnTick(deltaTime, ref moveDirection, ref desiredSpeed);
            return;
        }

        Vector3 goal = hasLineOfSight ? target.position : LastKnownTargetPosition;
        Vector3 toGoal = goal - transform.position;
        toGoal.y = 0f;

        // Stop just in front of the player: no combat is implemented yet.
        if (hasLineOfSight && distance <= chaseStopDistance)
        {
            desiredSpeed = 0f;
            return;
        }

        if (!hasLineOfSight && toGoal.magnitude <= 0.4f)
        {
            SetState(State.Return);
            ReturnTick(deltaTime, ref moveDirection, ref desiredSpeed);
            return;
        }

        if (toGoal.sqrMagnitude > 0.0001f)
        {
            moveDirection = toGoal.normalized;
            desiredSpeed = chaseSpeed;
        }
    }

    void ReturnTick(float deltaTime, ref Vector3 moveDirection, ref float desiredSpeed)
    {
        if (CanStartChase())
        {
            SetState(State.Chase);
            ChaseTick(deltaTime, ref moveDirection, ref desiredSpeed);
            return;
        }

        if (patrolRoute == null || patrolRoute.Count == 0)
        {
            SetState(State.Patrol);
            return;
        }

        if (!returnPointChosen)
        {
            waypointIndex = patrolRoute.ClosestIndex(transform.position);
            returnPointChosen = true;
        }

        Vector3 waypoint = patrolRoute.GetPoint(waypointIndex);
        Vector3 toWaypoint = waypoint - transform.position;
        toWaypoint.y = 0f;

        if (toWaypoint.magnitude <= waypointTolerance)
        {
            returnPointChosen = false;
            pauseTimer = 0.3f;
            SetState(State.Patrol);
            return;
        }

        moveDirection = toWaypoint.normalized;
        desiredSpeed = patrolSpeed;
    }

    bool CanStartChase()
    {
        if (target == null || !hasLineOfSight) return false;
        Vector3 delta = target.position - transform.position;
        delta.y = 0f;
        return delta.magnitude <= detectionRadius;
    }

    void SetState(State next)
    {
        if (CurrentState == next) return;

        if (logStateChanges)
            Debug.Log("ENEMYAI|" + name + "|" + CurrentState + "->" + next + "|t=" + simTime.ToString("F2"));

        CurrentState = next;
        if (next == State.Return) returnPointChosen = false;
    }

    void ApplyMovement(Vector3 direction, float desiredSpeed, float deltaTime)
    {
        direction.y = 0f;
        bool wantsToMove = direction.sqrMagnitude > 0.0001f && desiredSpeed > 0.01f;

        if (wantsToMove)
        {
            direction.Normalize();

            Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, look, turnSpeed * deltaTime);

            Vector3 steer = ChooseSteer(direction);
            if (steer.sqrMagnitude < 0.01f)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * deltaTime);
            }
            else
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, desiredSpeed, acceleration * deltaTime);

                Vector3 before = transform.position;
                controller.Move(steer * (currentSpeed * deltaTime));

                float expected = currentSpeed * deltaTime;
                float moved = Vector3.Distance(before, transform.position);
                if (expected > 0.001f && moved < expected * 0.25f)
                    stuckTimer += deltaTime;
                else
                    stuckTimer = Mathf.Max(0f, stuckTimer - deltaTime * 2f);

                if (stuckTimer > 1.2f) HandleStuck();
            }
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * deltaTime;
        controller.Move(Vector3.up * (verticalVelocity * deltaTime));
    }

    void HandleStuck()
    {
        stuckTimer = 0f;

        if (CurrentState == State.Patrol && patrolRoute != null && patrolRoute.Count > 0)
        {
            // Skip the waypoint we cannot reach and try the next one.
            waypointIndex = (waypointIndex + 1) % patrolRoute.Count;
            pauseTimer = 0.2f;
        }
        else if (CurrentState == State.Chase)
        {
            // The player may be behind furniture we cannot path around yet.
            SetState(State.Return);
        }
    }

    Vector3 ChooseSteer(Vector3 desired)
    {
        if (!IsBlocked(desired)) return desired;

        float[] angles =
        {
            avoidanceAngle, -avoidanceAngle,
            avoidanceAngle * 1.6f, -avoidanceAngle * 1.6f,
            110f, -110f
        };

        for (int i = 0; i < angles.Length; i++)
        {
            Vector3 candidate = Quaternion.AngleAxis(angles[i], Vector3.up) * desired;
            if (!IsBlocked(candidate)) return candidate;
        }

        return Vector3.zero;
    }

    bool IsBlocked(Vector3 direction)
    {
        Vector3 origin = transform.position + Vector3.up * probeHeight;
        RaycastHit[] hits = Physics.SphereCastAll(origin, probeRadius, direction,
            probeDistance, ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            Transform hitTransform = hits[i].collider.transform;
            if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;
            if (target != null &&
                (hitTransform == target || hitTransform.IsChildOf(target))) continue;
            return true;
        }

        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Gizmos.color = new Color(0.9f, 0.15f, 0.15f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, loseTargetRadius);

        if (target != null)
        {
            Gizmos.color = hasLineOfSight ? Color.green : new Color(0.5f, 0.5f, 0.5f, 0.8f);
            Gizmos.DrawLine(transform.position + Vector3.up * eyeHeight,
                target.position + Vector3.up * targetChestHeight);
        }
    }
}
