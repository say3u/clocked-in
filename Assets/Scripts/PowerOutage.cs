
using System.Collections;
using UnityEngine;

public class PowerOutage : MonoBehaviour
{
    [SerializeField] private Light directionalLight;
    [SerializeField] private float outageDelay = 25f;
    [SerializeField] private float flickerDuration = 5f;
    [SerializeField] private OfficeCeilingLights ceilingLights;

    [Header("Emergency Lights")]
    [SerializeField] private GameObject emergencyLights;
    [SerializeField] private float emergencyDelay = 2f;
    [SerializeField] private float minIntensity = 0.2f;
    [SerializeField] private float maxIntensity = 1f;
    [SerializeField] private float pulseSpeed = 2f;

    private float originalIntensity;
    private float originalReflection;
    private Color originalAmbient;

    IEnumerator Start()
    {
        // Keep emergency lights off initially
        emergencyLights.SetActive(false);

        // Save the original lighting settings
        originalIntensity = directionalLight.intensity;
        originalReflection = RenderSettings.reflectionIntensity;
        originalAmbient = RenderSettings.ambientLight;

        // Wait before flickering begins (the intro cutscene decides when, if it's in the scene)
        if (FindAnyObjectByType<IntroCutscene>() != null)
            yield return new WaitUntil(() => IntroCutscene.PowerCutRequested);
        else
            yield return new WaitForSeconds(outageDelay);

        // the HUD clock hits 12:00 the moment the lights start to go
        var clock = FindAnyObjectByType<GameClock>();
        if (clock != null) clock.TriggerMidnight();

        float elapsed = 0f;

        // Flicker the office lighting
        while (elapsed < flickerDuration)
        {
            float brightness = Random.Range(0.05f, 0.3f);
            SetLighting(brightness);

            float delay = Random.Range(0.1f, 0.3f);
            yield return new WaitForSeconds(delay);
            elapsed += delay;

            if (elapsed >= flickerDuration)
                break;

            SetLighting(1f);

            delay = Random.Range(0.15f, 0.4f);
            yield return new WaitForSeconds(delay);
            elapsed += delay;
        }

        // Complete blackout
        SetLighting(0f);
        GameAudio.PowerOff();
        MonsterFollow.Appear();   // it wasn't there before

        Debug.Log("Power outage started");

        // Wait before activating emergency lights
        yield return new WaitForSeconds(emergencyDelay);

        emergencyLights.SetActive(true);

        Debug.Log("Emergency lights activated");

        // Find all emergency lights
        Light[] lights =
            emergencyLights.GetComponentsInChildren<Light>();

        // Slowly pulse the emergency lights
        float pulseTime = 0f;

        while (true)
        {
            float pulse =
                (1f - Mathf.Cos(pulseTime * pulseSpeed)) / 2f;

            float intensity =
                Mathf.Lerp(minIntensity, maxIntensity, pulse);

            foreach (Light light in lights)
            {
                light.intensity = intensity;
            }

            pulseTime += Time.deltaTime;

            yield return null;
        }
    }

    private void SetLighting(float brightness)
    {
        if (ceilingLights != null) ceilingLights.SetBrightness(brightness);

        directionalLight.intensity =
            originalIntensity * brightness;

        RenderSettings.reflectionIntensity =
            originalReflection * brightness;

        RenderSettings.ambientLight =
            Color.Lerp(Color.black, originalAmbient, brightness);
    }
}
