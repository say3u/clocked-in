using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// Plays when the monster catches you: the camera snaps to it, it lunges from where it
// caught you until its screaming face is right in front of your eyes (same framing every
// time), lit from below, twitching, with a roar. Then the screen cuts to black and the
// Game Over screen shows. Nothing to set up in the scene, MonsterFollow starts it.
[DefaultExecutionOrder(1000)]   // runs after the camera scripts so the scare owns the camera
public class CaughtJumpscare : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    // timing (seconds)
    static float turnTime = 0.08f;     // camera snaps toward the monster
    static float lungeTime = 0.16f;    // face rushes in
    static float holdTime = 0.9f;      // face in your face, screen shaking
    static float blackTime = 0.5f;     // black before the Game Over screen

    // framing: where the head ends up, relative to the camera (same every time).
    // The head bone is at the back of the skull, so these put the FACE centered in view.
    static float faceDistance = 0.47f; // meters in front of the eyes
    static float faceHeight = 0.00f;   // meters above eye level
    static float faceTilt = -25f;       // + tips the face down (glaring from above), - tips it up toward the light
    static float cameraPitch = 0f;     // camera ends up level
    static float idlePoseTime = 0.35f; // which moment of the idle pose to freeze (0-1)

    // light on the face (comes from the camera)
    static float lightHeight = -0.15f; // below the eyes = creepy under-light, 0 = straight on
    static float lightTilt = -5f;      // aims it up (-) or down (+)
    static float lightIntensity = 1.3f;

    static float shakeDegrees = 2.2f;
    static float twitchDegrees = 9f;

    MonsterFollow monster;
    Transform cam, head;
    Quaternion camStart, camLook, monsterStart, monsterEnd;
    Vector3 headStart, headEnd;
    Quaternion twitch = Quaternion.identity, headRest;
    float t, nextTwitch;
    bool cutToBlack;

    void OnEnable() => IsPlaying = true;
    void OnDisable() => IsPlaying = false;

    public static void Play(MonsterFollow monster)
    {
        if (IsPlaying || GameOverScreen.IsShown) return;
        var cam = Camera.main;
        Transform head = null;
        foreach (var b in monster.GetComponentsInChildren<Transform>())
            if (b.name == "head") { head = b; break; }

        if (cam == null || head == null) { GameOverScreen.Show(); return; }   // can't stage it, just end

        var go = new GameObject("Caught Jumpscare");
        go.AddComponent<CaughtJumpscare>().Begin(monster, cam.transform, head);
    }

    void Begin(MonsterFollow m, Transform c, Transform h)
    {
        monster = m; cam = c; head = h;

        Time.timeScale = 0f;   // freeze everything else; this runs on real time
        var player = FindAnyObjectByType<PlayerMovement>();
        if (player != null) player.enabled = false;
        var agent = monster.GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;   // so we can move the monster by hand

        // same body pose every time
        var anim = monster.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.Play("metarig|idle", 0, idlePoseTime);
            anim.speed = 0f;
            anim.Update(0f);
        }

        headStart = head.position;
        headRest = head.localRotation;
        monsterStart = monster.transform.rotation;

        // the final shot is built around the direction the monster came from, so it always
        // looks the same: face centered, eye level, staring straight at you
        Vector3 toMonster = headStart - cam.position; toMonster.y = 0f;
        if (toMonster.sqrMagnitude < 0.001f) { toMonster = cam.forward; toMonster.y = 0f; }
        Quaternion yaw = Quaternion.LookRotation(toMonster.normalized);
        headEnd = cam.position + yaw * new Vector3(0f, faceHeight, faceDistance);
        // turn the whole body so the head's own front points straight at the eyes, upright.
        // the pose decides which way the head points, so measure it instead of assuming.
        Quaternion headInBody = Quaternion.Inverse(monster.transform.rotation) * head.rotation;
        Vector3 faceDir = (cam.position - headEnd).normalized;
        Quaternion headWanted = Quaternion.LookRotation(faceDir, Vector3.up) * Quaternion.Euler(-faceTilt, 0f, 0f);
        monsterEnd = headWanted * Quaternion.Inverse(headInBody);

        camStart = cam.rotation;
        camLook = yaw * Quaternion.Euler(cameraPitch, 0f, 0f);

        // flashlight off: at this distance it just blows the face out
        var flashlight = FindAnyObjectByType<Flashlight>();
        if (flashlight != null)
        {
            foreach (var fl in flashlight.GetComponentsInChildren<Light>()) fl.enabled = false;
            flashlight.enabled = false;
        }

        // lit from below, the old flashlight-under-the-chin trick
        var lightGo = new GameObject("Jumpscare Light");
        lightGo.transform.SetParent(cam, false);
        lightGo.transform.localPosition = new Vector3(0f, lightHeight, 0.05f);
        lightGo.transform.localRotation = Quaternion.Euler(lightTilt, 0f, 0f);
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Spot; l.range = 3f; l.spotAngle = 95f; l.intensity = lightIntensity;
        l.color = new Color(0.85f, 0.9f, 1f); l.shadows = LightShadows.None;

        GameAudio.CaughtRoar();
    }

    void LateUpdate()
    {
        if (monster == null || cam == null) { Destroy(gameObject); return; }
        t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // a hitch shouldn't skip the scare

        if (t < turnTime + lungeTime + holdTime)
        {
            // camera: snap toward the face, then shake
            float turn = Mathf.Clamp01(t / turnTime);
            Quaternion look = Quaternion.Slerp(camStart, camLook, 1f - (1f - turn) * (1f - turn));
            float shake = t > turnTime ? shakeDegrees : 0f;
            float n = t * 40f;
            cam.rotation = look * Quaternion.Euler(
                (Mathf.PerlinNoise(n, 0f) - 0.5f) * 2f * shake,
                (Mathf.PerlinNoise(0f, n) - 0.5f) * 2f * shake,
                (Mathf.PerlinNoise(n, n) - 0.5f) * shake);

            // head twitches in sharp jerks, not smooth wobble
            if (t > turnTime && t >= nextTwitch)
            {
                nextTwitch = t + Random.Range(0.05f, 0.13f);
                twitch = Quaternion.Euler(Random.Range(-1f, 1f) * twitchDegrees * 0.6f,
                                          Random.Range(-1f, 1f) * twitchDegrees * 0.5f,
                                          Random.Range(-1f, 1f) * twitchDegrees);
            }
            head.localRotation = headRest * twitch;

            // monster: rush in from where it caught you until the face is right in front of you
            float lunge = Mathf.Clamp01((t - turnTime) / lungeTime);
            lunge = lunge * lunge;   // speeds up as it comes in
            monster.transform.rotation = Quaternion.Slerp(monsterStart, monsterEnd, Mathf.Clamp01(lunge * 1.5f));
            Vector3 wantHead = Vector3.Lerp(headStart, headEnd, lunge);
            monster.transform.position += wantHead - head.position;
        }
        else if (!cutToBlack)
        {
            cutToBlack = true;
            ShowBlack();
        }
        else if (t >= turnTime + lungeTime + holdTime + blackTime)
        {
            enabled = false;   // clears IsPlaying
            GameOverScreen.Show();
        }
    }

    // full-screen black, just under the Game Over screen so that fades in on top of it
    void ShowBlack()
    {
        int order = 100;
        var gos = FindAnyObjectByType<GameOverScreen>(FindObjectsInactive.Include);
        if (gos != null)
        {
            var c = gos.GetComponentInParent<Canvas>();
            if (c != null) order = c.sortingOrder - 1;
        }
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var img = new GameObject("Black").AddComponent<Image>();
        img.transform.SetParent(transform, false);
        img.color = Color.black;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
