using UnityEngine;

// The visible equipment shares the flashlight's sway and supplies its beam origin.
public class FirstPersonFlashlight : MonoBehaviour
{
    [SerializeField] Transform model;
    [SerializeField] Renderer lens;
    [SerializeField] Transform beamOrigin;
    [SerializeField] Flashlight flashlight;
    [SerializeField, Min(.1f)] float wallClearance = .65f;

    Transform cameraTransform;
    Vector3 restingPosition;
    Quaternion restingRotation;
    MaterialPropertyBlock lensProperties;
    float lowered;

    void Awake()
    {
        if (flashlight == null) flashlight = GetComponentInParent<Flashlight>();
        if (beamOrigin != null) flashlight.SetBeamOrigin(beamOrigin);
        cameraTransform = GetComponentInParent<Camera>().transform;
        restingPosition = model.localPosition;
        restingRotation = model.localRotation;
        lensProperties = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        bool visible = !IntroCutscene.Active && !ClueReader.IsReading &&
            !CaughtJumpscare.IsPlaying && !GameOverScreen.IsShown && !ElevatorExit.Escaped &&
            (!FlashlightPickup.Required || FlashlightPickup.HasFlashlight);   // empty-handed until you grab it off the desk
        if (model.gameObject.activeSelf != visible) model.gameObject.SetActive(visible);
        if (!visible) return;

        // Pull the equipment down near walls so the barrel stays out of the geometry.
        float target = 0f;
        if (Physics.SphereCast(cameraTransform.position, .08f, cameraTransform.forward,
            out var hit, wallClearance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            target = 1f - Mathf.Clamp01((hit.distance - .15f) / Mathf.Max(.01f, wallClearance - .15f));
        lowered = Mathf.Lerp(lowered, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
        float breath = Mathf.Sin(Time.time * 1.7f) * .002f;
        model.localPosition = restingPosition + new Vector3(0, breath - lowered * .16f, -lowered * .12f);
        model.localRotation = restingRotation * Quaternion.Euler(lowered * 28f, 0, lowered * 8f);

        lens.GetPropertyBlock(lensProperties);
        lensProperties.SetColor("_EmissionColor", flashlight.IsOn ? new Color(.8f, 1f, 1.2f) : Color.black);
        lens.SetPropertyBlock(lensProperties);
    }
}
