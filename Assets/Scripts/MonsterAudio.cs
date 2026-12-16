using UnityEngine;

public class MonsterAudio : MonoBehaviour
{
    [Header("Audio Sources")]
    public AudioSource footstepSource;
    public AudioSource breathingSource;
    public AudioSource growlSource;

    [Header("Clips")]
    public AudioClip[] footstepClips;
    public AudioClip[] growlClips;

    [Header("Audio Settings")]
    public float audioRange = 15f;
    public float maxBreathingVolume = 0.6f;
    public float growlMinDelay = 3f;
    public float growlMaxDelay = 7f;

    private MonsterFollow monster;
    private Transform player;
    private float growlTimer;

    void Start()
    {
        monster = GetComponentInParent<MonsterFollow>();

        GameObject playerObject =
            GameObject.FindWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;

        growlTimer = Random.Range(
            growlMinDelay,
            growlMaxDelay
        );

        if (breathingSource != null)
        {
            breathingSource.loop = true;
            breathingSource.Play();
        }
    }

    void Update()
    {
        if (player == null || monster == null)
            return;

        float closeness = MonsterCloseness.Get(
            player.position,
            monster,
            audioRange
        );

        if (breathingSource != null)
        {
            breathingSource.volume =
                closeness * maxBreathingVolume;
        }

        growlTimer -= Time.deltaTime;

        if (closeness > 0.25f && growlTimer <= 0f)
        {
            PlayGrowl();

            growlTimer = Random.Range(
                growlMinDelay,
                growlMaxDelay
            );
        }
    }

    // Call this from a walking animation event.
    public void Footstep()
    {
        if (footstepSource == null ||
            footstepClips.Length == 0)
            return;

        AudioClip clip = footstepClips[
            Random.Range(0, footstepClips.Length)
        ];

        footstepSource.PlayOneShot(clip);
    }

    void PlayGrowl()
    {
        if (growlSource == null ||
            growlClips.Length == 0)
            return;

        AudioClip clip = growlClips[
            Random.Range(0, growlClips.Length)
        ];

        growlSource.PlayOneShot(clip);
    }
}