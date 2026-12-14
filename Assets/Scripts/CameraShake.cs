using UnityEngine;

// Put on the Main Camera. The view shakes more the closer the monster gets.
public class CameraShake : MonoBehaviour
{
    public float shakeDistance = 8f;   // starts shaking inside this distance
    public float maxShake = 1.2f;      // degrees of shake when the monster is right on you
    public float shakeSpeed = 18f;     // how jittery it is

    MonsterFollow monster;
    float findTimer;
    float noiseTime;
    float closeness;   // smoothed so stepping around a corner doesn't snap the shake on
    Quaternion lastClean = Quaternion.identity;
    Quaternion lastApplied = Quaternion.identity;

    // LateUpdate runs after PlayerMovement has set the camera's look rotation
    void LateUpdate()
    {
        // look for the monster now and then (it may be switched on later)
        if (monster == null || !monster.isActiveAndEnabled)
        {
            findTimer -= Time.unscaledDeltaTime;
            if (findTimer <= 0f)
            {
                monster = FindAnyObjectByType<MonsterFollow>();
                findTimer = 1f;
            }
        }

        float target = 0f;
        if (monster != null && monster.isActiveAndEnabled && Time.timeScale > 0f)
            target = MonsterCloseness.Get(transform.position, monster, shakeDistance);
        closeness = Mathf.MoveTowards(closeness, target, Time.deltaTime * 2f);
        float amount = closeness * closeness * maxShake;   // gentle far away, strong up close

        noiseTime += Time.deltaTime * shakeSpeed;
        Quaternion offset = Quaternion.Euler(
            (Mathf.PerlinNoise(noiseTime, 0f) - 0.5f) * 2f * amount,
            (Mathf.PerlinNoise(0f, noiseTime) - 0.5f) * 2f * amount,
            (Mathf.PerlinNoise(noiseTime, noiseTime) - 0.5f) * amount);

        // if nothing reset the camera since last frame (game paused, reading, typing a code),
        // take off last frame's shake first so it doesn't pile up
        Quaternion current = transform.localRotation;
        Quaternion clean = current == lastApplied ? lastClean : current;

        lastClean = clean;
        lastApplied = clean * offset;
        transform.localRotation = lastApplied;
    }
}
