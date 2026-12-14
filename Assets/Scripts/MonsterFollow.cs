using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class MonsterFollow : MonoBehaviour
{
    // Monster stats
    public float speed = 2f;
    public float catchDistance = 1.5f;
    public float updateRate = 0.1f;

    // Monster field of vision
    [Header("Vision")]
    public float viewDistance = 15f;
    [Range(0f, 360f)]
    public float viewAngle = 90f;
    public float eyeHeight = 1.6f;
    public LayerMask obstructionMask;

    private Animator animator; // For animations
    private NavMeshAgent agent;
    private Transform player;

    private float updateTimer;
    private bool caughtPlayer;
    private bool hasSeenPlayer;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();

        GameObject playerObject = GameObject.FindWithTag("Player");

        if (animator == null || agent == null || playerObject == null)
        {
            Debug.LogError("Monster is missing required components or Player tag.");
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

        // The monster only begins chasing after seeing the player.
        if (!hasSeenPlayer)
        {
            if (CanSeePlayer())
            {
                hasSeenPlayer = true;
            }
            else
            {
                animator.SetFloat("Speed", 0f);
                return;
            }
        }

        updateTimer -= Time.deltaTime;

        if (updateTimer <= 0f)
        {
            agent.SetDestination(player.position);
            updateTimer = updateRate;
        }

        animator.SetFloat("Speed", agent.velocity.magnitude);

        if (Vector3.Distance(transform.position, player.position) <= catchDistance)
        {
            caughtPlayer = true;
            agent.isStopped = true;
            animator.SetFloat("Speed", 0f);

            // show the game over screen, or just restart if this scene doesn't have one
            if (FindAnyObjectByType<GameOverScreen>() != null)
                GameOverScreen.Show();
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
    
    bool CanSeePlayer()
    {
        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Vector3 targetPosition = player.position + Vector3.up * 1f;

        Vector3 directionToPlayer = targetPosition - eyePosition;
        float distanceToPlayer = directionToPlayer.magnitude;

        if (distanceToPlayer > viewDistance)
            return false;

        float angle = Vector3.Angle(transform.forward, directionToPlayer);

        if (angle > viewAngle * 0.5f)
            return false;

        // If something blocks the ray, the monster cannot see the player.
        if (Physics.Raycast(
            eyePosition,
            directionToPlayer.normalized,
            distanceToPlayer,
            obstructionMask))
        {
            return false;
        }

        return true;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Gizmos.DrawRay(eyePosition, transform.forward * viewDistance);
    }
}
