using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class MonsterFollow : MonoBehaviour
{
    [Header("Monster Stats")]
    public float speed = 3.75f;           // chase speed (clues and the elevator key raise this)
    public float wanderSpeed = 1.9f;    // slow, unaware: slower than you walk so you can sneak around it
    public float searchSpeed = 2.75f;    // lost you: heading to where it last saw you
    public float alertTime = 1f;        // when it spots you it stops, screeches and roars before running (your head start)
    public float searchLookTime = 3.9f; // looks around where it lost you (the search animation) before wandering again
    public float catchDistance = 1.5f;
    public float updateRate = 0.1f;
    public float turnSpeed = 1080f;      // degrees per second; low values make it slide sideways around corners
    public float acceleration = 40f;    // high = it changes direction sharply instead of drifting wide around corners
    public float runAnimationSpeed = 5.85f;    // how fast it moves when the run animation plays at normal rate (higher = slower legs)
    public float walkAnimationSpeed = 3.35f; // same for the walk (used while wandering and searching)

    [Header("Gets faster with every clue you pick up")]
    [Header("Appears when the power cuts at midnight")]
    public bool waitForMidnight = true;
    public float appearDelay = 12f;        // seconds after the blackout before it shows up
    public float spawnMinDistance = 14f;   // appears at least this far from you, somewhere you can't see
    public float spawnPreferredDistance = 22f;   // and ideally about this far, out in the building, so you hear it coming
    public static bool HasAppeared { get; private set; }
    private bool hidden;
    private Vector3 placedAt;

    public float speedPerClue = 0.1f;
    public float maxClueSpeed = 4.4f;   // stays under your sprint; the elevator key pushes it past this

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
    public bool IsChasing { get; private set; }   // GameAudio roars when this turns on
    private Flashlight flashlight;
    private bool finishingChase;
    private float alertTimer;
    private float searchTimer;
    private string currentAnim;
    private float screechLength = 2.93f;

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

        if (animator.runtimeAnimatorController != null)
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == "metarig|screech") screechLength = clip.length;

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
        agent.updateRotation = false;   // the agent eases its turns in very slowly, so FaceMovement() turns it instead
        agent.acceleration = acceleration;
        agent.stoppingDistance = catchDistance;

        HasAppeared = !waitForMidnight;
        if (waitForMidnight) Hide();
    }

    // not there at all before midnight: invisible and not moving
    // (MonsterCloseness ignores it too, so no heartbeat or camera shake)
    void Hide()
    {
        hidden = true;
        placedAt = transform.position;
        agent.enabled = false;
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
    }

    // PowerOutage calls this when the lights go out
    public static void Appear()
    {
        var monster = FindAnyObjectByType<MonsterFollow>();
        if (monster == null || !monster.hidden) return;
        monster.StartCoroutine(monster.AppearAfterDelay());
    }

    System.Collections.IEnumerator AppearAfterDelay()
    {
        yield return new WaitForSeconds(appearDelay);
        if (hidden) AppearOutOfSight();
    }

    void AppearOutOfSight()
    {
        Vector3 spot = placedAt;   // where it was placed in the scene, as a fallback
        float best = float.NegativeInfinity;
        var map = NavMesh.CalculateTriangulation();
        Vector3 eye = player.position + Vector3.up * 1.6f;
        for (int i = 0; i < 120 && map.vertices.Length > 0; i++)
        {
            Vector3 p = map.vertices[Random.Range(0, map.vertices.Length)];
            if (!NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas)) continue;
            p = hit.position;
            Vector3 toSpot = p - player.position; toSpot.y = 0f;
            if (toSpot.magnitude < spawnMinDistance) continue;
            if (!Physics.Linecast(eye, p + Vector3.up * 1f, obstructionMask, QueryTriggerInteraction.Ignore)) continue;   // you could see it pop in
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(p, player.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;

            // prefer about spawnPreferredDistance away, and a bit more behind you than in front
            float score = -Mathf.Abs(toSpot.magnitude - spawnPreferredDistance) - Vector3.Dot(player.forward, toSpot.normalized) * 3f;
            if (score > best) { best = score; spot = p; }
        }

        transform.position = spot;
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
        agent.enabled = true;
        agent.Warp(spot);
        agent.speed = speed;
        hidden = false;
        HasAppeared = true;
    }

    void Update()
    {
        // Update still runs at timeScale zero; don't catch the player while reading.
        if (hidden || ClueReader.IsReading || Time.timeScale <= 0f) return;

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
        bool wasChasing = IsChasing;
        IsChasing = canSeePlayer || lostSightTimer > 0f;

        // just spotted you: freeze for a moment, face you (GameAudio roars), then run
        if (IsChasing && !wasChasing)
        {
            alertTimer = alertTime;
            searchTimer = 0f;
        }

        if (alertTimer > 0f)
        {
            alertTimer -= Time.deltaTime;
            agent.isStopped = true;
            lostSightTimer = lostSightGraceTime;
            finishingChase = true;
        }
        else if (canSeePlayer)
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
                if (arrived)
                {
                    finishingChase = false;
                    searchTimer = searchLookTime;   // stop and look around
                }
            }

            if (finishingChase)
            {
                agent.isStopped = false;
                agent.speed = searchSpeed;
            }
            else if (searchTimer > 0f)
            {
                searchTimer -= Time.deltaTime;
                agent.isStopped = true;
            }
            else
                Wander();
        }

        float moving = agent.velocity.magnitude;
        animator.SetFloat("Speed", moving);
        FaceMovement(canSeePlayer || lostSightTimer > 0f);

        UpdateAnimation(moving);
    }

    // screech when it spots you, run while chasing, walk while wandering or searching,
    // look around where it lost you; walk and run play at a rate that matches its speed
    void UpdateAnimation(float moving)
    {
        string state = "metarig|idle";
        float rate = 1f;
        if (alertTimer > 0f)
        {
            state = "screech";
            rate = screechLength / alertTime;
        }
        else if (searchTimer > 0f)
            state = "search";
        else if (moving > 0.3f && IsChasing)
        {
            state = "metarig|run";
            rate = Mathf.Clamp(moving / runAnimationSpeed, 0.3f, 2.5f);
        }
        else if (moving > 0.3f)
        {
            state = "walk";
            rate = Mathf.Clamp(moving / walkAnimationSpeed, 0.3f, 2.5f);
        }

        if (state != currentAnim)
        {
            animator.CrossFadeInFixedTime(state, 0.25f);
            currentAnim = state;
        }
        animator.speed = rate;
    }

    // turn the body toward where it's walking (or toward you when it has stopped right in
    // front of you), at turnSpeed degrees per second
    void FaceMovement(bool chasing)
    {
        Vector3 look = agent.velocity;
        if (look.sqrMagnitude < 0.04f && chasing)
            look = player.position - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude < 0.0001f) return;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.LookRotation(look),
            turnSpeed * Time.deltaTime);
    }

    // Clue.cs calls this once per clue picked up
    public static void ClueFound()
    {
        var monster = FindAnyObjectByType<MonsterFollow>();
        if (monster == null) return;
        monster.speed = Mathf.Min(monster.speed + monster.speedPerClue, Mathf.Max(monster.speed, monster.maxClueSpeed));
        if (monster.agent != null) monster.agent.speed = monster.speed;
    }

    void ChasePlayer()
    {
        agent.isStopped = false;
        agent.speed = speed;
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

        return !WallBetween();
    }

    // anything solid between its chest and yours (walls, doors, any layer), so it can't kill
    // you through a wall even when its claws poke through
    bool WallBetween()
    {
        Vector3 from = transform.position + Vector3.up * 1.4f;
        Vector3 to = player.position + Vector3.up * 0.4f;
        Vector3 dir = to - from;
        foreach (var hit in Physics.RaycastAll(from, dir.normalized, dir.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(player)) continue;
            return true;
        }
        return false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (hidden || player == null) return;
        if ((other.CompareTag("Player") || other.transform.root.CompareTag("Player")) && !WallBetween())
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
        agent.speed = wanderSpeed;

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
