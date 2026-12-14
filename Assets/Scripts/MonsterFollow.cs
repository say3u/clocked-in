using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class MonsterFollow : MonoBehaviour
{
    public float speed = 2f;
    public float catchDistance = 1.5f;
    public float updateRate = 0.1f;

    private Animator animator; // For animations
    private NavMeshAgent agent;
    private Transform player;
    private float updateTimer;
    private bool caughtPlayer;

    void Start()
    {
        animator = GetComponentInChildren<Animator>(); // Bc animator is on FBX
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
        {
            Debug.LogError("No Animator found on the Monster.");
            enabled = false;
            return;
        }
    
        if (agent == null)
        {
            Debug.LogError("Monster needs a NavMeshAgent component.");
            enabled = false;
            return;
        }

        GameObject playerObject = GameObject.FindWithTag("Player");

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
}
