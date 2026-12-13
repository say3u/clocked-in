
using System.Collections;
using UnityEngine;

public class PowerOutage : MonoBehaviour
{
    [SerializeField] private Light directionalLight;
    [SerializeField] private float outageDelay = 25f;
    [SerializeField] private float flickerDuration = 5f;

    private float originalIntensity;
    private float originalReflection;
    private Color originalAmbient;

    IEnumerator Start()
    {
        // Save the original lighting settings
        originalIntensity = directionalLight.intensity;
        originalReflection = RenderSettings.reflectionIntensity;
        originalAmbient = RenderSettings.ambientLight;

        // Wait before flickering begins
        yield return new WaitForSeconds(outageDelay);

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

        Debug.Log("Power outage started");
    }

    private void SetLighting(float brightness)
    {
        directionalLight.intensity =
            originalIntensity * brightness;

        RenderSettings.reflectionIntensity =
            originalReflection * brightness;

        RenderSettings.ambientLight =
            Color.Lerp(Color.black, originalAmbient, brightness);
    }
}
