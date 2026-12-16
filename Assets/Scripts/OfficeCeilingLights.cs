using UnityEngine;

// Keeps the physical light bars and their room lighting in sync with the power cut.
public class OfficeCeilingLights : MonoBehaviour
{
    [SerializeField] Light[] lights;
    [SerializeField] Renderer[] tubes;
    [SerializeField, ColorUsage(false, true)] Color litEmission = new Color(1.8f, 1.95f, 2.1f);
    [SerializeField] Color unlitTubeColor = new Color(.38f, .39f, .4f);

    float[] originalIntensities;
    MaterialPropertyBlock properties;
    public float Brightness { get; private set; } = 1f;

    void Awake()
    {
        originalIntensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            if (lights[i]) originalIntensities[i] = lights[i].intensity;
        properties = new MaterialPropertyBlock();
        SetBrightness(1f);
    }

    public void SetBrightness(float brightness)
    {
        Brightness = Mathf.Clamp01(brightness);
        if (originalIntensities == null) return;
        for (int i = 0; i < lights.Length; i++)
        {
            if (!lights[i]) continue;
            lights[i].intensity = originalIntensities[i] * Brightness;
            lights[i].enabled = Brightness > 0f;
        }
        foreach (var tube in tubes)
        {
            if (!tube) continue;
            properties.Clear();
            tube.GetPropertyBlock(properties);
            properties.SetColor("_EmissionColor", litEmission * Brightness);
            properties.SetColor("_BaseColor", Color.Lerp(unlitTubeColor, Color.white, Brightness));
            tube.SetPropertyBlock(properties);
        }
    }
}
