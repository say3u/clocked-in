using System.Collections.Generic;
using UnityEngine;

// Gives each emergency light (Emergency_01, 02...) a ceiling fixture with a red bulb you can see.
// The bulb is dark until the power cuts and glows with the light's own pulse after.
public class EmergencyBulbs : MonoBehaviour
{
    public string lightNamePrefix = "Emergency_";
    public float maxCeilingDistance = 0.8f;   // mounts on the ceiling if it's this close above the light
    public Color housingColor = new Color(0.12f, 0.12f, 0.13f);
    public Color bulbOffColor = new Color(0.25f, 0.05f, 0.05f);
    public float glowStrength = 6f;

    readonly List<(Light light, Material bulb)> bulbs = new List<(Light, Material)>();

    void Start()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!light.name.StartsWith(lightNamePrefix)) continue;

            Vector3 top = light.transform.position + Vector3.up * 0.1f;
            if (Physics.Raycast(light.transform.position, Vector3.up, out RaycastHit hit, maxCeilingDistance, ~0, QueryTriggerInteraction.Ignore))
                top = hit.point;

            var fixture = new GameObject(light.name + " Fixture");
            fixture.transform.SetParent(transform, false);
            fixture.transform.position = top;

            // base plate on the ceiling
            Part(PrimitiveType.Cube, fixture.transform, new Vector3(0f, -0.02f, 0f), new Vector3(0.24f, 0.04f, 0.14f), Material(lit, housingColor));
            // metal cage around the bulb
            Part(PrimitiveType.Cylinder, fixture.transform, new Vector3(0f, -0.045f, 0f), new Vector3(0.13f, 0.01f, 0.13f), Material(lit, housingColor));

            var bulbMat = Material(lit, bulbOffColor);
            bulbMat.EnableKeyword("_EMISSION");
            bulbMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            Part(PrimitiveType.Sphere, fixture.transform, new Vector3(0f, -0.08f, 0f), new Vector3(0.11f, 0.08f, 0.11f), bulbMat);

            // the light sits right under the bulb so it lights the room from the fixture
            light.transform.position = top + Vector3.down * 0.16f;
            bulbs.Add((light, bulbMat));
        }
    }

    void Update()
    {
        foreach (var (light, bulb) in bulbs)
        {
            float on = light != null && light.enabled && light.gameObject.activeInHierarchy ? light.intensity : 0f;
            bulb.SetColor("_EmissionColor", light.color * on * glowStrength);
            bulb.SetColor("_BaseColor", on > 0f ? light.color : bulbOffColor);
        }
    }

    static Material Material(Shader shader, Color color)
    {
        var mat = new Material(shader);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.5f);
        return mat;
    }

    static void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
