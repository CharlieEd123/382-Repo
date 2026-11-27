using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// LAB 10 - Enum-based Finite State Machine (Patrol / Chase) with a vision cone.
///
/// Put this on the Chaser object (the one with the NavMeshAgent from Lab 9).
///
/// What it does:
///   1. Starts in Patrol: walks between the waypoints, over and over.
///   2. Every frame it asks CanSeePlayer(): close enough? inside the cone? nothing blocking?
///   3. If yes -> Chase (and swaps to the red material). If no -> Patrol (normal material).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class GuardAI : MonoBehaviour
{
    // The only two states the guard can ever be in.
    public enum AIState { Patrol, Chase }

    [Header("References")]
    [Tooltip("Drag the player character here.")]
    public Transform player;

    [Tooltip("Drag the empty GameObjects (patrol points) here, in the order to visit them.")]
    public Transform[] waypoints;

    [Header("Vision Cone")]
    [Tooltip("How far the guard can see (metres).")]
    public float visionRange = 10f;

    [Tooltip("The FULL width of the cone in degrees. 90 means 45 degrees to each side.")]
    public float fieldOfView = 90f;

    [Tooltip("How high the guard's 'eyes' are above its feet. The ray starts here.")]
    public float eyeHeight = 1f;

    [Tooltip("How high above the player's feet the ray aims (their chest).")]
    public float targetHeight = 1f;

    [Header("Movement")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;

    [Tooltip("How close to a waypoint counts as 'arrived' (metres).")]
    public float arriveDistance = 0.5f;

    [Tooltip("After losing sight of the player, keep chasing for this many seconds before giving up.")]
    public float loseSightDelay = 3f;

    [Header("Look (material swap)")]
    [Tooltip("The guard's mesh. Leave empty to find it automatically on this object or its children.")]
    public Renderer bodyRenderer;
    [Tooltip("The normal material (used while patrolling).")]
    public Material normalMaterial;
    [Tooltip("The red material (used while chasing).")]
    public Material alertMaterial;

    [Header("Debug")]
    public bool debugLogs = false;

    private AIState state = AIState.Patrol;
    private NavMeshAgent agent;
    private int waypointIndex;
    private float chaseRepathTimer;
    private float loseSightTimer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<Renderer>();
    }

    private void Start()
    {
        // Set up the starting state (speed, material, first waypoint).
        EnterState(AIState.Patrol);
    }

    private void Update()
    {
        // 1) Decide the state. This one line is the whole "transition logic".
        // If he sees the player, the "memory" timer refills. If not, it counts down,
        // and he only gives up (back to Patrol) once it reaches zero.
        if (CanSeePlayer())
            loseSightTimer = loseSightDelay;
        else
            loseSightTimer -= Time.deltaTime;

        AIState wanted = loseSightTimer > 0f ? AIState.Chase : AIState.Patrol;

        // 2) If it changed, run the "just switched" code once.
        if (wanted != state)
            EnterState(wanted);

        // 3) Run the code for whichever state we are in. Exactly one runs each frame.
        if (state == AIState.Chase)
            Chase();
        else
            Patrol();
    }

    // Runs ONCE each time the state changes.
    private void EnterState(AIState newState)
    {
        state = newState;

        if (debugLogs) Debug.Log(name + " -> " + state);

        if (state == AIState.Chase)
        {
            agent.speed = chaseSpeed;
            SetMaterial(alertMaterial);
            chaseRepathTimer = 0f; // re-aim immediately
        }
        else
        {
            agent.speed = patrolSpeed;
            SetMaterial(normalMaterial);
            GoToCurrentWaypoint(); // head back to patrolling right away
        }
    }

    // Same idea as Lab 9: aim at the player. (Only re-aimed a few times per second.)
    private void Chase()
    {
        if (player == null) return;

        chaseRepathTimer -= Time.deltaTime;
        if (chaseRepathTimer <= 0f)
        {
            agent.SetDestination(player.position);
            chaseRepathTimer = 0.1f;
        }
    }

    // Walk between the waypoints, advancing when we arrive.
    private void Patrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        // While the agent is still working out its route, remainingDistance isn't reliable.
        if (agent.pathPending) return;

        if (agent.remainingDistance <= arriveDistance)
        {
            // % wraps back to 0 after the last waypoint.
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
            GoToCurrentWaypoint();
        }
    }

    private void GoToCurrentWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        if (waypoints[waypointIndex] == null) return;

        agent.SetDestination(waypoints[waypointIndex].position);
    }

    // The vision cone: ALL three checks must pass.
    private bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 eyes = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * targetHeight;

        // CHECK 1 - close enough?
        float distance = Vector3.Distance(eyes, target);
        if (distance > visionRange) return false;

        // CHECK 2 - inside the cone?
        Vector3 directionToPlayer = (target - eyes).normalized;
        float angle = Vector3.Angle(transform.forward, directionToPlayer);
        if (angle > fieldOfView / 2f) return false;

        // CHECK 3 - is anything blocking the view?
        // The ray stops at the first thing it hits. It must be the player.
        if (Physics.Raycast(eyes, directionToPlayer, out RaycastHit hit, visionRange))
        {
            // hit.transform might be a child of the player (e.g. a mesh), so check the family too.
            bool hitPlayer = hit.transform == player || hit.transform.IsChildOf(player);
            if (!hitPlayer) return false; // a wall (or something else) is in the way
        }
        else
        {
            // The ray hit nothing. Because the player IS within range, that only happens when
            // the ray starts inside the player's collider, i.e. the guard is right on top of them.
            return true;
        }

        return true;
    }

    private void SetMaterial(Material m)
    {
        if (bodyRenderer != null && m != null)
            bodyRenderer.material = m;
    }

    // Draws the vision cone in the Scene view when the guard is selected, so you can see what it sees.
    private void OnDrawGizmosSelected()
    {
        Vector3 eyes = transform.position + Vector3.up * eyeHeight;

        Gizmos.color = Color.yellow;
        Vector3 left = Quaternion.Euler(0f, -fieldOfView / 2f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, fieldOfView / 2f, 0f) * transform.forward;
        Gizmos.DrawLine(eyes, eyes + left * visionRange);
        Gizmos.DrawLine(eyes, eyes + right * visionRange);
        Gizmos.DrawWireSphere(eyes, visionRange);
    }
}