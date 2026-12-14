using UnityEngine;

// Put on the Spot Light (child of Main Camera). The light trails a little behind
// where you look and wobbles while you walk, like it's held in a hand.
// Put a hand/flashlight model inside the Spot Light and it sways along with it.
public class FlashlightSway : MonoBehaviour
{
    public float followSpeed = 12f;   // lower = more lag behind the camera
    public float maxLag = 8f;         // most degrees it can trail behind
    public float walkWobble = 1.2f;   // degrees of wobble while walking
    public float wobbleSpeed = 7f;

    CharacterController controller;
    Quaternion startLocalRotation;
    float wobbleTimer;

    void Start()
    {
        controller = GetComponentInParent<CharacterController>();
        startLocalRotation = transform.localRotation;
    }

    // LateUpdate runs after the player has turned the camera this frame
    void LateUpdate()
    {
        if (transform.parent == null) return;

        // small figure-8 wobble while moving
        float moving = 0f;
        if (controller != null)
        {
            Vector3 v = controller.velocity;
            moving = Mathf.Clamp01(new Vector2(v.x, v.z).magnitude / 4f);
        }
        wobbleTimer += Time.deltaTime * wobbleSpeed * moving;
        Quaternion wobble = Quaternion.Euler(
            Mathf.Sin(wobbleTimer * 2f) * walkWobble * 0.5f * moving,
            Mathf.Sin(wobbleTimer) * walkWobble * moving,
            0f);

        Quaternion target = transform.parent.rotation * startLocalRotation * wobble;

        // ease toward where the camera points, but never fall too far behind
        Quaternion smoothed = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));
        float lag = Quaternion.Angle(smoothed, target);
        if (lag > maxLag)
            smoothed = Quaternion.RotateTowards(target, smoothed, maxLag);

        transform.rotation = smoothed;
    }
}
