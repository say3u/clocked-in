using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Put on the Spot Light. F turns it on and off.
[DefaultExecutionOrder(100)]
public class Flashlight : MonoBehaviour
{
    [Header("Look")]
    public bool applyLook = true;                                  // untick to use the Light's own settings
    public Color beamColor = new Color(0.86f, 0.9f, 1f);           // cool white, try (1, 0.93, 0.8) for a warm bulb
    public bool softShadows = true;
    public bool beamPattern = true;                                // bright center, darker ring, soft edge

    [Header("Bounce light (dim glow around you so outside the beam isn't pitch black)")]
    public float bounceIntensity = 0.25f;   // 0 turns it off
    public float bounceRange = 6f;
    public Vector3 bounceOffset = Vector3.zero;
    public LayerMask bounceCullingMask = ~0;
    public uint bounceRenderingLayerMask = 1;

    Light flashlight;
    Light bounce;
    Transform beamOrigin;

    public bool IsOn => flashlight != null && flashlight.enabled;   // the monster spots you farther away when it's on

    public void SetBeamOrigin(Transform origin) => beamOrigin = origin;

    void Start()
    {
        flashlight = GetComponent<Light>();

        if (applyLook)
        {
            flashlight.color = beamColor;
            if (softShadows)
            {
                flashlight.shadows = LightShadows.Soft;
                flashlight.shadowStrength = 1f;
            }
            if (beamPattern) flashlight.cookie = MakeBeamPattern(256);
        }

        if (bounceIntensity > 0f)
        {
            var go = new GameObject("Flashlight Bounce");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = bounceOffset;
            bounce = go.AddComponent<Light>();
            bounce.type = LightType.Point;
            bounce.color = beamColor;
            bounce.intensity = bounceIntensity;
            bounce.range = bounceRange;
            bounce.shadows = LightShadows.None;
            bounce.cullingMask = bounceCullingMask;
            bounce.GetUniversalAdditionalLightData().renderingLayers = bounceRenderingLayerMask;
            bounce.enabled = flashlight.enabled;
        }
    }

    void Update()
    {
        // no flashlight in your hand yet: it's on the desk (FlashlightPickup)
        if (FlashlightPickup.Required && !FlashlightPickup.HasFlashlight)
        {
            flashlight.enabled = false;
            if (bounce != null) bounce.enabled = false;
            return;
        }

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            flashlight.enabled = !flashlight.enabled;
            GameAudio.FlashlightClick();
        }

        if (bounce != null) bounce.enabled = flashlight.enabled;
    }

    void LateUpdate()
    {
        // The visual rig sways independently; emit from its lens after it has moved.
        if (beamOrigin != null)
            transform.SetPositionAndRotation(beamOrigin.position, beamOrigin.rotation);
    }

    // Makes a round light pattern like a real flashlight reflector:
    // a hot center, a faint ring around it, a wide dim halo, and a little dirt on the lens.
    static Texture2D MakeBeamPattern(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);   // 0 = center, 1 = edge

                float hotspot = 0.72f * (1f - Mathf.SmoothStep(0f, 0.4f, r));
                float halo = 0.22f * (1f - Mathf.SmoothStep(0.3f, 1f, r)) + 0.05f * (1f - r);   // wide dim spill (low = darker edges, scarier)
                float ring = 0.12f * Mathf.Exp(-Mathf.Pow((r - 0.36f) / 0.04f, 2f));
                float dirt = 0.9f + 0.1f * Mathf.PerlinNoise(x * 0.05f, y * 0.05f);

                float v = r >= 1f ? 0f : Mathf.Clamp01((hotspot + halo + ring) * dirt);
                byte b = (byte)(v * 255f);
                pixels[y * size + x] = new Color32(b, b, b, b);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}
