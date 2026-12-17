using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;

// All the game's sounds in one place. Put one in the scene (the "Game Audio" object).
// Other scripts call one line, e.g. GameAudio.KeypadBeep(), and this does the rest.
// It also runs the looping sounds: the building hum, the outside drone,
// the emergency light buzz, and the monster's footsteps and growls.
public class GameAudio : MonoBehaviour
{
    public AudioMixerGroup output;   // the SFX group in MainMixer, so the volume slider works

    [Header("One-shots")]
    public AudioClip keypadBeep;
    public AudioClip keypadWrong;
    public AudioClip keypadCorrect;
    public AudioClip keyPickup;
    public AudioClip elevatorDing;
    public AudioClip paperRustle;
    public AudioClip flashlightClick;
    public AudioClip powerOff;
    public AudioClip doorOpen;

    [Header("Ambience")]
    public AudioClip buildingHum;          // fades out when the power cuts
    [Range(0f, 1f)] public float humVolume = 0.12f;
    public AudioClip outsideDrone;         // gets louder after the power cuts
    [Range(0f, 1f)] public float droneVolumeBefore = 0.03f;
    [Range(0f, 1f)] public float droneVolumeAfter = 0.12f;

    [Header("Emergency lights")]
    public AudioClip emergencyBuzz;
    [Range(0f, 1f)] public float buzzVolume = 0.2f;
    public string emergencyLightPrefix = "Emergency";

    [Header("Monster")]
    public bool playMonsterSteps = false;   // the old looping recording, replaced by the single steps below
    public AudioClip[] monsterStepClips;      // one heavy step each, played once per stride
    [Range(0f, 1f)] public float monsterStepVolume = 0.55f;
    public float walkStride = 1.2f;           // meters between steps when it walks
    public float runStride = 1.9f;            // longer strides when it runs
    public Vector2 monsterStepPitch = new Vector2(0.78f, 0.9f);   // a bit lower than recorded so it sounds heavy
    // where in each animation loop the feet touch down (measured from the foot bones)
    public Vector2 walkFootLands = new Vector2(0.025f, 0.51f);
    public Vector2 runFootLands = new Vector2(0.1f, 0.59f);
    public AudioClip monsterSteps;
    [Range(0f, 1f)] public float stepsVolume = 0.9f;
    public float stepsNormalSpeed = 2f;    // the speed the footstep loop was recorded at
    public AudioClip monsterGrowl;
    public AudioClip jumpscareSting;   // plays when the monster catches you
    public AudioClip monsterRoar;
    [Range(0f, 1f)] public float growlVolume = 0.55f;
    public Vector2 growlEvery = new Vector2(15f, 30f);
    [Range(0f, 1f)] public float spottedRoarVolume = 0.9f;   // roars when it spots you and starts chasing
    public float spottedRoarCooldown = 12f;
    public float monsterHearingDistance = 22f;

    [Header("3D sound")]
    [Range(0f, 1f)] public float throughWallVolume = 0.45f;   // monster sounds through a wall are quieter...
    public float throughWallMuffle = 900f;                     // ...and muffled (low-pass cutoff in Hz)
    public float behindYouMuffle = 7000f;                      // slightly duller when it's behind you, so front and back sound different

    static GameAudio instance;

    // two footsteps per loop of its walk or run animation, so the sound lands with its feet at any speed
    void MonsterStride()
    {
        if (stepOne == null || monsterAgent == null || monsterStepClips == null || monsterStepClips.Length == 0) return;
        if (monsterAnimator == null) monsterAnimator = monsterAI.GetComponentInChildren<Animator>();
        if (!MonsterFollow.HasAppeared || !monsterAgent.enabled || Time.timeScale <= 0f || monsterAnimator == null) { lastStepPhase = -1; return; }

        var state = monsterAnimator.GetCurrentAnimatorStateInfo(0);
        bool walk = state.IsName("walk"), run = state.IsName("metarig|run");
        float speed = new Vector2(monsterAgent.velocity.x, monsterAgent.velocity.z).magnitude;
        if (!(walk || run) || speed < 0.3f) { lastStepPhase = -1; return; }

        // count foot landings passed so far; when the count goes up, a foot just came down
        Vector2 lands = run ? runFootLands : walkFootLands;
        float t = state.normalizedTime;
        float loop = Mathf.Floor(t), inLoop = t - loop;
        int phase = (int)loop * 2 + (inLoop >= lands.x ? 1 : 0) + (inLoop >= lands.y ? 1 : 0);
        if (run != lastWasRun) lastStepPhase = -1;   // switched animation, start counting fresh
        lastWasRun = run;
        if (lastStepPhase >= 0 && phase > lastStepPhase)
            PlayMonsterStep(Mathf.InverseLerp(monsterAI.wanderSpeed, monsterAI.speed, speed));
        lastStepPhase = phase;
    }

    Animator monsterAnimator;
    int lastStepPhase = -1;
    bool lastWasRun;

    public static int MonsterStepCount { get; private set; }   // for testing

    void PlayMonsterStep(float runAmount)
    {
        MonsterStepCount++;
        int pick = Random.Range(0, monsterStepClips.Length);
        if (pick == lastStepClip && monsterStepClips.Length > 1) pick = (pick + 1) % monsterStepClips.Length;
        lastStepClip = pick;
        stepOne.pitch = Random.Range(monsterStepPitch.x, monsterStepPitch.y);
        stepOne.PlayOneShot(monsterStepClips[pick], monsterStepVolume * Mathf.Lerp(0.75f, 1f, runAmount));
    }


    AudioSource ui, hum, drone;
    AudioSource steps, growl, stepOne;
    float strideDistance;
    int lastStepClip = -1;
    NavMeshAgent monsterAgent;
    MonsterFollow monsterAI;
    bool wasChasing;
    float lastSpottedRoar = -999f;
    bool powerIsOff;
    float growlTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    void Awake()
    {
        instance = this;
        ui = Make2D(false);
        ui.ignoreListenerPause = true;   // keypad and paper still sound while a clue has the game paused
    }

    void Start()
    {
        hum = Make2D(true); hum.clip = buildingHum; hum.volume = humVolume; if (buildingHum) hum.Play();
        drone = Make2D(true); drone.clip = outsideDrone; drone.volume = droneVolumeBefore; if (outsideDrone) drone.Play();

        // a buzz on every emergency light; it only sounds while the light is on
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (emergencyBuzz == null || !l.name.StartsWith(emergencyLightPrefix)) continue;
            var s = Make3D(l.gameObject, true, 1f, 8f);
            s.clip = emergencyBuzz; s.volume = buzzVolume;
            s.time = Random.Range(0f, emergencyBuzz.length);   // so they don't all hum in sync
            s.playOnAwake = true;
            if (l.gameObject.activeInHierarchy) s.Play();
        }

        var monster = FindAnyObjectByType<MonsterFollow>();
        if (monster != null)
        {
            monsterAgent = monster.GetComponent<NavMeshAgent>();
            monsterAI = monster;
            // each monster sound on its own child so it can be muffled through walls
            steps = Make3D(MonsterVoice(monster, "Steps Loop", 0.2f), true, 2f, monsterHearingDistance);
            steps.clip = monsterSteps; steps.volume = 0f;
            if (monsterSteps && playMonsterSteps) steps.Play();
            growl = Make3D(MonsterVoice(monster, "Growl", 1.6f), false, 2f, monsterHearingDistance);
            stepOne = Make3D(MonsterVoice(monster, "Footsteps", 0.1f), false, 2f, monsterHearingDistance);
        }
        growlTimer = Random.Range(growlEvery.x, growlEvery.y);
    }

    void Update()
    {
        // ambience crossfade after the power cut
        float droneTarget = powerIsOff ? droneVolumeAfter : droneVolumeBefore;
        if (drone) drone.volume = Mathf.MoveTowards(drone.volume, droneTarget, Time.deltaTime * 0.2f);
        if (hum && powerIsOff) hum.volume = Mathf.MoveTowards(hum.volume, 0f, Time.deltaTime * 0.5f);

        // monster footsteps follow how fast it is actually moving
        if (steps != null && Time.timeScale <= 0f) steps.volume = 0f;   // caught or escaped: the game is frozen
        else if (steps != null && monsterAgent != null)
        {
            float speed = monsterAgent.velocity.magnitude;
            float target = speed > 0.2f ? stepsVolume : 0f;
            steps.volume = Mathf.MoveTowards(steps.volume, target, Time.deltaTime * 4f);
            steps.pitch = Mathf.Clamp(speed / stepsNormalSpeed, 0.8f, 1.6f);
        }

        MonsterStride();
        UpdateMonsterOcclusion();

        // it roars when it spots you; no idle growls while it's chasing
        bool chasing = monsterAI != null && monsterAI.isActiveAndEnabled && monsterAI.IsChasing;
        if (chasing && !wasChasing && growl != null && monsterRoar != null && Time.timeScale > 0f &&
            Time.time - lastSpottedRoar > spottedRoarCooldown)
        {
            growl.pitch = Random.Range(0.95f, 1.05f);
            growl.PlayOneShot(monsterRoar, spottedRoarVolume);
            lastSpottedRoar = Time.time;
        }
        wasChasing = chasing;

        // a growl every so often, so you hear it before you see it (not before it has appeared)
        if (growl != null && monsterGrowl != null && Time.timeScale > 0f && !chasing && MonsterFollow.HasAppeared)
        {
            growlTimer -= Time.deltaTime;
            if (growlTimer <= 0f)
            {
                growl.pitch = Random.Range(0.85f, 1.05f);
                growl.PlayOneShot(monsterGrowl, growlVolume);
                growlTimer = Random.Range(growlEvery.x, growlEvery.y);
            }
        }
    }

    AudioSource Make2D(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.outputAudioMixerGroup = output; s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f;
        return s;
    }

    AudioSource Make3D(GameObject on, bool loop, float minDist, float maxDist)
    {
        var s = on.GetComponent<AudioSource>();
        if (s == null) s = on.AddComponent<AudioSource>();
        s.outputAudioMixerGroup = output; s.loop = loop; s.playOnAwake = false;
        s.spatialBlend = 1f; s.minDistance = minDist; s.maxDistance = maxDist;
        s.dopplerLevel = 0f;
        s.rolloffMode = AudioRolloffMode.Custom;
        s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Falloff(minDist / maxDist));
        return s;
    }

    // like real sound: full volume up close, drops quickly at first then slowly,
    // and eases to silence at max distance instead of cutting off
    static AnimationCurve Falloff(float near)
    {
        near = Mathf.Clamp(near, 0.01f, 0.5f);
        var keys = new Keyframe[13];
        for (int i = 0; i < keys.Length; i++)
        {
            float x = Mathf.Lerp(near, 1f, i / (keys.Length - 1f));
            float gain = near / x;                                       // inverse distance
            float edge = Mathf.InverseLerp(1f, 0.7f, x);                 // fade the last 30% to zero
            keys[i] = new Keyframe(x, gain * Mathf.SmoothStep(0f, 1f, edge));
        }
        var curve = new AnimationCurve(keys);
        curve.AddKey(0f, 1f);
        for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
        return curve;
    }

    struct Voice { public AudioSource source; public AudioLowPassFilter filter; }
    readonly List<Voice> monsterVoices = new List<Voice>();
    float wallAmount, behindAmount;
    Transform listener;

    GameObject MonsterVoice(MonsterFollow monster, string name, float height)
    {
        var go = new GameObject("Monster " + name + " Audio");
        go.transform.SetParent(monster.transform, false);
        go.transform.position = monster.transform.position + Vector3.up * height;
        go.AddComponent<AudioSource>();   // the filter needs a source on the same object
        var filter = go.AddComponent<AudioLowPassFilter>();
        filter.cutoffFrequency = 22000f;
        monsterVoicesPending.Add(filter);
        return go;
    }
    readonly List<AudioLowPassFilter> monsterVoicesPending = new List<AudioLowPassFilter>();

    // muffles the monster when a wall is between you, and a little when it's behind you
    void UpdateMonsterOcclusion()
    {
        if (monsterAI == null) return;
        if (monsterVoices.Count == 0)
            foreach (var f in monsterVoicesPending)
                monsterVoices.Add(new Voice { filter = f, source = f.GetComponent<AudioSource>() });
        if (listener == null)
        {
            var l = FindAnyObjectByType<AudioListener>();
            if (l == null) return;
            listener = l.transform;
        }

        Vector3 ear = listener.position;
        bool wall = MonsterFollow.HasAppeared && MonsterCloseness.IsBehindWall(ear, monsterAI);
        Vector3 to = monsterAI.transform.position - ear; to.y = 0f;
        float behind = to.sqrMagnitude > 0.01f ? Mathf.Clamp01(-Vector3.Dot(listener.forward, to.normalized)) : 0f;

        wallAmount = Mathf.MoveTowards(wallAmount, wall ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        behindAmount = Mathf.MoveTowards(behindAmount, behind, Time.unscaledDeltaTime * 3f);

        float cutoff = Mathf.Lerp(22000f, behindYouMuffle, behindAmount);
        cutoff = Mathf.Lerp(cutoff, throughWallMuffle, wallAmount);
        float volume = Mathf.Lerp(1f, throughWallVolume, wallAmount);
        foreach (var v in monsterVoices)
        {
            if (v.filter != null) v.filter.cutoffFrequency = cutoff;
            if (v.source != null && v.source != steps) v.source.volume = volume;
        }
    }

    static void Play(AudioClip clip, float volume = 1f, float pitchJitter = 0f)
    {
        if (instance == null || clip == null) return;
        instance.ui.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        instance.ui.PlayOneShot(clip, volume);
    }

    // ---- called from other scripts ----
    public static void KeypadBeep() => Play(instance ? instance.keypadBeep : null, 0.6f, 0.04f);
    public static void KeypadWrong() => Play(instance ? instance.keypadWrong : null, 0.8f);
    public static void KeypadCorrect() => Play(instance ? instance.keypadCorrect : null, 0.8f);
    public static void PaperRustle() => Play(instance ? instance.paperRustle : null, 1f, 0.05f);
    public static void FlashlightClick() => Play(instance ? instance.flashlightClick : null, 1f, 0.05f);
    public static void CaughtRoar() => Play(instance ? (instance.jumpscareSting ? instance.jumpscareSting : instance.monsterRoar) : null, 1f);
    public static void ElevatorDing() => Play(instance ? instance.elevatorDing : null, 0.9f);

    public static void DoorOpen(Vector3 position)
    {
        if (instance == null || instance.doorOpen == null) return;
        var sound = new GameObject("Door Opening Sound");
        sound.transform.position = position;
        var source = instance.Make3D(sound, false, 1.5f, 14f);
        source.clip = instance.doorOpen;
        source.volume = .75f;
        source.Play();
        Destroy(sound, source.clip.length + .1f);
    }

    public static void ItemPickup() => Play(instance ? instance.keyPickup : null, 0.9f);   // just the pickup sound, no roar

    public static void KeyPickup()
    {
        Play(instance ? instance.keyPickup : null, 0.9f);
        // the monster knows: it roars from wherever it is
        if (instance != null && instance.growl != null && instance.monsterRoar != null)
        {
            instance.growl.pitch = 0.9f;
            instance.growl.PlayOneShot(instance.monsterRoar, 1f);
        }
    }

    public static void PowerOff()
    {
        if (instance == null) return;
        instance.powerIsOff = true;
        Play(instance.powerOff, 1f);
    }

    // Keep environmental loops audible during notes; the pause menu still silences them.
    void LateUpdate()
    {
        bool reading = ClueReader.IsReading && !PauseMenu.IsPaused &&
            !GameOverScreen.IsShown && !ElevatorExit.Escaped;
        if (hum != null) hum.ignoreListenerPause = reading;
        if (drone != null) drone.ignoreListenerPause = reading;

        if (emergencyBuzz == null) return;
        foreach (var s in buzzSources())
        {
            if (s == null) continue;
            s.ignoreListenerPause = reading;
            if (powerIsOff && (!AudioListener.pause || reading) &&
                s.gameObject.activeInHierarchy && !s.isPlaying) s.Play();
        }
    }

    AudioSource[] cachedBuzz;
    AudioSource[] buzzSources()
    {
        if (cachedBuzz == null)
        {
            var list = new System.Collections.Generic.List<AudioSource>();
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.name.StartsWith(emergencyLightPrefix))
                    foreach (var s in l.GetComponents<AudioSource>()) if (s.clip == emergencyBuzz) list.Add(s);
            cachedBuzz = list.ToArray();
        }
        return cachedBuzz;
    }
}
