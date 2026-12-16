using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class MonsterFollow : MonoBehaviour
{
    [Header("Monster Stats")]
    public float speed = 3f;
    public float catchDistance = 1.5f;
    public float updateRate = 0.1f;
    public float turnSpeed = 540f;      // degrees per second; low values make it slide sideways around corners
    public float acceleration = 14f;
    public float runAnimationSpeed = 2f;  // how fast it moves when the run animation plays at normal rate

    [Header("Vision")]
    public float viewDistance = 15f;            // with your flashlight on
    public float darkViewDistance = 7f;         // with it off: you're harder to spot in the dark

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
    private Flashlight flashlight;
    private bool finishingChase;   // lost you: still walks to where you were before wandering off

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
        flashlight = FindAnyObjectByType<Flashlight>(FindObjectsInactive.Include);

        agent.speed = speed;
        agent.angularSpeed = turnSpeed;
        agent.acceleration = acceleration;
        agent.stoppingDistance = catchDistance;
    }

    void Update()
    {
        // Update still runs at timeScale zero; don't catch the player while reading.
        if (ClueReader.IsReading || Time.timeScale <= 0f) return;

        if (caughtPlayer || !agent.isOnNavMesh)
            return;

        // it stops walking about catchDistance away from you, so catch by distance too
        // instead of only when a trigger collider happens to touch you
        if (CloseEnoughToCatch())
        {
            CatchPlayer();
            return;
        }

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
            if (finishingChase)
            {
                bool arrived = !agent.pathPending &&
                    (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.5f);
                if (arrived) finishingChase = false;
            }

            if (!finishingChase)
                Wander();
        }

        float moving = agent.velocity.magnitude;
        animator.SetFloat("Speed", moving);

        // play the run faster when it moves faster, so the feet don't slide over the floor
        animator.speed = moving > 0.5f
            ? Mathf.Clamp(moving / runAnimationSpeed, 0.6f, 2.5f)
            : 1f;
    }

    void ChasePlayer()
    {
        agent.isStopped = false;
        hasWanderTarget = false;
        finishingChase = true;

        updateTimer -= Time.deltaTime;

        if (updateTimer <= 0f)
        {
            agent.SetDestination(player.position);
            updateTimer = updateRate;
        }
    }

    bool CloseEnoughToCatch()
    {
        Vector3 toPlayer = player.position - transform.position;
        if (Mathf.Abs(toPlayer.y) > 2f) return false;   // different floor height
        toPlayer.y = 0f;
        if (toPlayer.magnitude > catchDistance + 0.3f) return false;

        // not through a wall
        Vector3 from = transform.position + Vector3.up;
        Vector3 to = player.position + Vector3.up;
        return !Physics.Linecast(from, to, obstructionMask);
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
            agent.remainingDistance <= agent.stoppingDistance + 0.5f;   // it stops catchDistance short of every target

        // a spot it can't actually walk to (other side of a wall) used to leave it frozen
        bool cantGetThere =
            hasWanderTarget &&
            !agent.pathPending &&
            (agent.pathStatus != NavMeshPathStatus.PathComplete || !agent.hasPath);

        if (!hasWanderTarget || reachedTarget || cantGetThere)
        {
            // a few tries for a spot that's actually a walk away; one right next to it
            // counts as "arrived" straight away and it twitches in place
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector3 randomDirection =
                    Random.insideUnitSphere * wanderRadius;

                randomDirection.y = 0f;
                randomDirection += transform.position;

                if (NavMesh.SamplePosition(
                    randomDirection,
                    out NavMeshHit hit,
                    wanderRadius,
                    NavMesh.AllAreas) &&
                    Vector3.Distance(hit.position, transform.position) > 4f)
                {
                    agent.SetDestination(hit.position);
                    hasWanderTarget = true;
                    break;
                }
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

        bool lightOn = flashlight == null || flashlight.IsOn;
        if (distanceToPlayer > (lightOn ? viewDistance : darkViewDistance))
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
