using UnityEngine;
using UnityEngine.Rendering;

// The businessman body under the Player. Plays idle / walk / run from how fast you're actually moving,
// and speeds the animation up or down so the feet don't slide on the floor.
// The head is shrunk away so it doesn't block the first-person camera.
// The body casts no shadows: the flashlight sits right next to it, so the swinging arms
// would throw big flickering shadows over everything in front of you.
public class PlayerBody : MonoBehaviour
{
    public Animator animator;

    [Tooltip("How fast (m/s) the Walking clip looks right at. Measured from the clip.")]
    public float walkAnimSpeed = 1.5f;
    [Tooltip("How fast (m/s) the Running clip looks right at. Measured from the clip.")]
    public float runAnimSpeed = 4.5f;

    public bool hideHead = true;
    public string headBone = "mixamorig:Head";

    CharacterController controller;
    PlayerMovement movement;
    Transform head;
    Renderer[] renderers;
    float smoothSpeed;
    bool hidden;

    static readonly int BlendId = Animator.StringToHash("Blend");

    void Start()
    {
        controller = GetComponentInParent<CharacterController>();
        movement = GetComponentInParent<PlayerMovement>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        renderers = GetComponentsInChildren<Renderer>();
        head = FindChild(animator.transform, headBone);
        foreach (var r in renderers)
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

        // Blend: 0 = idle, 1 = walk, 2 = run. Mixing walk and run by real speed means the
        // blended animation moves exactly as fast as the player (e.g. 3 m/s = a bit of each).
        float w = walkAnimSpeed, run = runAnimSpeed;
        float blend = s <= w ? s / w : 1f + Mathf.Clamp01((s - w) / (run - w));
        animator.SetFloat(BlendId, blend);

        // faster than the run clip (sprinting) = play it a bit faster so the feet keep up
        animator.speed = s > run ? Mathf.Min(s / run, 2f) : 1f;

        // no crouch animation, so hide the body while crouching (the camera would be inside the chest)
        bool hide = movement.Crouching;
        if (hide != hidden)
        {
            hidden = hide;
            foreach (var r in renderers)
                r.enabled = !hide;
        }
    }

    void LateUpdate()
    {
        // after the animation has posed the body
        if (hideHead && head != null) head.localScale = Vector3.one * 0.001f;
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
