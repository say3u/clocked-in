using UnityEngine;
using UnityEngine.Rendering;

// The businessman body under the Player. Plays idle / walk / run from how fast you're actually moving,
// and speeds the animation up or down so the feet don't slide on the floor.
// Crouching (C) plays the crouched walk; standing still while crouched pauses it on a frame
// where the feet are together, so it works as a crouch idle too.
// The head is shrunk away so it doesn't block the first-person camera.
// The body casts no shadows: the flashlight sits right next to it, so the swinging arms
// would throw big flickering shadows over everything in front of you.
public class PlayerBody : MonoBehaviour
{
    public Animator animator;

    [Tooltip("How fast (m/s) the Walking clip looks right at. Measured from the clip.")]
    public float walkAnimSpeed = 1.87f;
    [Tooltip("How fast (m/s) the Running clip looks right at. Measured from the clip.")]
    public float runAnimSpeed = 4.96f;
    [Tooltip("How fast (m/s) the Crouched Walking clip looks right at. Measured from the clip.")]
    public float crouchAnimSpeed = 1.34f;

    [Header("Keep the camera out of the body")]
    public float standBack = 0.3f;    // how far behind the camera the body stands
    public float crouchBack = 0.6f;   // the crouched pose reaches forward (knees, hands), so it sits further back

    public bool hideHead = true;
    public string headBone = "mixamorig:Head";
    public bool hideRightArm;   // the separate first-person hand holds the flashlight

    CharacterController controller;
    PlayerMovement movement;
    Transform head;
    Transform rightArm;
    float smoothSpeed;
    float standHeight;
    bool paused;

    static readonly int BlendId = Animator.StringToHash("Blend");
    static readonly int CrouchedId = Animator.StringToHash("Crouched");

    void Start()
    {
        controller = GetComponentInParent<CharacterController>();
        movement = GetComponentInParent<PlayerMovement>();
        standHeight = controller.height;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        head = FindChild(animator.transform, headBone);
        rightArm = FindChild(animator.transform, "mixamorig:RightArm");
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    void Update()
    {
        Vector3 v = controller.velocity;
        float target = new Vector2(v.x, v.z).magnitude;
        smoothSpeed = Mathf.MoveTowards(smoothSpeed, target, Time.deltaTime * 12f);
        float s = smoothSpeed;
        bool crouched = movement.Crouching;
        animator.SetBool(CrouchedId, crouched);

        // slide the body back while crouching, following the camera as it goes down
        float crouch01 = Mathf.Clamp01(movement.CameraDrop / Mathf.Max(0.01f, standHeight - movement.crouchHeight));
        Vector3 p = transform.localPosition;
        p.z = -Mathf.Lerp(standBack, crouchBack, crouch01);
        transform.localPosition = p;

        if (crouched)
        {
            if (s > 0.05f)
            {
                paused = false;
                animator.speed = Mathf.Clamp(s / crouchAnimSpeed, 0.5f, 2f);
            }
            else
            {
                // keep stepping until the feet come together, then hold that pose
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (!paused && state.IsName("Crouch") && !animator.IsInTransition(0))
                {
                    float phase = Mathf.Repeat(state.normalizedTime * 2f, 1f);   // feet together twice per loop
                    if (phase < 0.06f || phase > 0.97f) paused = true;
                }
                animator.speed = paused ? 0f : 1.2f;
            }
            return;
        }
        paused = false;

        // Blend: 0 = idle, 1 = walk, 2 = run. Mixing walk and run by real speed means the
        // blended animation moves exactly as fast as the player (e.g. 3 m/s = a bit of each).
        float w = walkAnimSpeed, run = runAnimSpeed;
        float blend = s <= w ? s / w : 1f + Mathf.Clamp01((s - w) / (run - w));
        animator.SetFloat(BlendId, blend);

        // faster than the run clip (sprinting) = play it a bit faster so the feet keep up
        animator.speed = s > run ? Mathf.Min(s / run, 2f) : 1f;
    }

    void LateUpdate()
    {
        // after the animation has posed the body
        if (hideHead && head != null) head.localScale = Vector3.one * 0.001f;
        if (hideRightArm && rightArm != null) rightArm.localScale = Vector3.one * 0.001f;
    }

    static Transform FindChild(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform c in root)
        {
            var found = FindChild(c, name);
            if (found != null) return found;
        }
        return null;
    }
}
