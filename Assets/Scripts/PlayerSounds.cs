using UnityEngine;
using UnityEngine.Audio;

// Put on the Player. Plays footsteps, heavy breathing when out of stamina,
// and a heartbeat that speeds up when the monster is close.
// Any empty sound slot is just skipped.
public class PlayerSounds : MonoBehaviour
{
    public AudioMixerGroup output;   // the SFX group in MainMixer, so the volume slider works

    [Header("Footsteps")]
    public AudioClip walkSteps;
    public AudioClip runSteps;
    [Range(0f, 1f)] public float walkVolume = 0.6f;
    [Range(0f, 1f)] public float runVolume = 0.8f;
    [Range(0f, 1f)] public float crouchVolume = 0.25f;

    [Header("Breathing (when stamina runs out)")]
    public AudioClip breathing;
    [Range(0f, 1f)] public float breathingVolume = 0.7f;

    [Header("Heartbeat (monster close)")]
    public AudioClip heartbeat;
    [Range(0f, 1f)] public float heartbeatVolume = 0.9f;
    public float heartbeatDistance = 10f;   // starts beating inside this distance
    public float maxHeartRate = 2f;         // 1 = 60 bpm, 2 = 120 bpm when the monster is on you

    PlayerMovement movement;
    CharacterController controller;
    AudioSource steps, breath, heart;
    MonsterFollow monster;
    float findTimer;

    void Start()
    {
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();
        steps = MakeSource("Footsteps");
        breath = MakeSource("Breathing");
        heart = MakeSource("Heartbeat");
    }

    AudioSource MakeSource(string name)
    {
        var go = new GameObject(name + " Audio");
        go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;   // 2D, it's your own body
        source.volume = 0f;
        source.outputAudioMixerGroup = output;
        return source;
    }

    void Update()
    {
        bool canMove = movement != null && movement.enabled && Time.timeScale > 0f;

        UpdateFootsteps(canMove);
        UpdateBreathing();
        UpdateHeartbeat();
    }

    void UpdateFootsteps(bool canMove)
    {
        Vector3 v = controller.velocity;
        bool moving = canMove && new Vector2(v.x, v.z).magnitude > 0.2f;

        AudioClip clip = movement.Sprinting ? runSteps : walkSteps;
        float volume = movement.Sprinting ? runVolume : movement.Crouching ? crouchVolume : walkVolume;

        if (!moving || clip == null)
        {
            // fade out quickly instead of cutting off mid-step
            steps.volume = Mathf.MoveTowards(steps.volume, 0f, Time.unscaledDeltaTime * 6f);
            if (steps.volume <= 0f) steps.Pause();
            return;
        }

        if (steps.clip != clip)
        {
            steps.clip = clip;
            steps.time = Random.Range(0f, clip.length * 0.9f);   // start at a random step so it doesn't repeat
        }
        steps.pitch = movement.Crouching ? 0.85f : 1f;
        if (!steps.isPlaying) steps.Play();
        steps.volume = Mathf.MoveTowards(steps.volume, volume, Time.unscaledDeltaTime * 6f);
    }

    void UpdateBreathing()
    {
        if (breathing == null) return;

        // loud right after running out, fading as stamina comes back
        float target = movement.Tired ? breathingVolume * (1f - movement.Stamina01 * 0.8f) : 0f;
        Fade(breath, breathing, target, 1.5f);
    }

    void UpdateHeartbeat()
    {
        if (heartbeat == null) return;

        if (monster == null || !monster.isActiveAndEnabled)
        {
            findTimer -= Time.unscaledDeltaTime;
            if (findTimer <= 0f)
            {
                monster = FindAnyObjectByType<MonsterFollow>();
                findTimer = 1f;
            }
        }

        float closeness = 0f;
        if (monster != null && monster.isActiveAndEnabled && Time.timeScale > 0f)
        {
            // measured from head height so the wall check matches what you'd see
            closeness = MonsterCloseness.Get(transform.position + Vector3.up * 0.6f, monster, heartbeatDistance);
        }

        heart.pitch = Mathf.Lerp(1f, maxHeartRate, closeness);   // faster the closer it gets
        Fade(heart, heartbeat, closeness * heartbeatVolume, 1f);
    }

    static void Fade(AudioSource source, AudioClip clip, float target, float speed)
    {
        if (source.clip != clip) source.clip = clip;
        if (target > 0f && !source.isPlaying) source.Play();
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * speed);
        if (source.volume <= 0f && source.isPlaying) source.Stop();
    }
}
