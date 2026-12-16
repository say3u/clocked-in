using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class MonsterFollow : MonoBehaviour
{
    [Header("Monster Stats")]
    public float speed = 2f;
    public float catchDistance = 1.5f;
    public float updateRate = 0.1f;

    [Header("Vision")]
    public float viewDistance = 15f;

    [Range(0f, 360f)]
    public float viewAngle = 90f;

    public float eyeHeight = 1.6f;
    public LayerMask obstructionMask;

    [Header("Chase Memory")]
    public float lostSightGraceTime = 3f;

    private float lostSightTimer;

    [Header("Wandering")]
    public float wanderRadius = 10f;

    private Animator animator;
    private NavMeshAgent agent;
    private Transform player;

    private float updateTimer;
    private bool hasWanderTarget;
    private bool caughtPlayer;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();

        GameObject playerObject = GameObject.FindWithTag("Player");

        if (animator == null)
        {
            Debug.LogError("No Animator found on the monster.");
            enabled = false;
            return;
        }

        if (agent == null)
        {
            Debug.LogError("Monster needs a NavMeshAgent.");
            enabled = false;
            return;
        }

        if (playerObject == null)
        {
            Debug.LogError("No object with the Player tag was found.");
            enabled = false;
            return;
        }

        player = playerObject.transform;

        agent.speed = speed;
        agent.stoppingDistance = catchDistance;
    }

    void Update()
    {
        // Update still runs at timeScale zero; don't catch the player while reading.
        if (ClueReader.IsReading || Time.timeScale <= 0f) return;

        if (caughtPlayer || !agent.isOnNavMesh)
            return;

        bool canSeePlayer = CanSeePlayer();

        if (canSeePlayer)
        {
            lostSightTimer = lostSightGraceTime;
            ChasePlayer();
        }
        else if (lostSightTimer > 0f) 
        // Monster still chases for a second rather than immediately stopping the chase
        // if player leaves line of sight
        {
            lostSightTimer -= Time.deltaTime;
            ChasePlayer();
        }
        else
        {
            Wander();
        }

        animator.SetFloat("Speed", agent.velocity.magnitude);
    }

    void ChasePlayer()
    {
        agent.isStopped = false;
        hasWanderTarget = false;

        updateTimer -= Time.deltaTime;

        if (updateTimer <= 0f)
        {
            agent.SetDestination(player.position);
            updateTimer = updateRate;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") ||
            other.transform.root.CompareTag("Player"))
        {
            CatchPlayer();
        }
    }

    void CatchPlayer()
    {
        if (caughtPlayer)
            return;

        caughtPlayer = true;
        agent.isStopped = true;
        animator.SetFloat("Speed", 0f);

        if (FindAnyObjectByType<GameOverScreen>() != null)
        {
            CaughtJumpscare.Play(this);
        }
        else
        {
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().buildIndex
            );
        }
    }

    void Wander()
    {
        agent.isStopped = false;

        bool reachedTarget =
            hasWanderTarget &&
            !agent.pathPending &&
            agent.remainingDistance <= 0.5f;

        if (!hasWanderTarget || reachedTarget)
        {
            Vector3 randomDirection =
                Random.insideUnitSphere * wanderRadius;

            randomDirection.y = 0f;
            randomDirection += transform.position;

            if (NavMesh.SamplePosition(
                randomDirection,
                out NavMeshHit hit,
                wanderRadius,
                NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                hasWanderTarget = true;
            }
        }
    }

    bool CanSeePlayer()
    {
        Vector3 eyePosition =
            transform.position + Vector3.up * eyeHeight;

        Vector3 targetPosition =
            player.position + Vector3.up * 1f;

        Vector3 directionToPlayer =
            targetPosition - eyePosition;

        float distanceToPlayer = directionToPlayer.magnitude;

        if (distanceToPlayer > viewDistance)
            return false;

        float angle =
            Vector3.Angle(transform.forward, directionToPlayer);

        if (angle > viewAngle * 0.5f)
            return false;

        bool blocked = Physics.Raycast(
            eyePosition,
            directionToPlayer.normalized,
            distanceToPlayer,
            obstructionMask
        );

        return !blocked;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Vector3 eyePosition =
            transform.position + Vector3.up * eyeHeight;

        Gizmos.DrawRay(
            eyePosition,
            transform.forward * viewDistance
        );
    }
}
