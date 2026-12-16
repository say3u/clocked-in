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
    public float glowStrength = 1.6f;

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

            top = ClearSpot(top);
            // the ceiling can be a different height over there, so find it again right above the new spot
            Vector3 below = new Vector3(top.x, light.transform.position.y, top.z);
            if (Physics.Raycast(below, Vector3.up, out RaycastHit ceiling, maxCeilingDistance + 0.5f, ~0, QueryTriggerInteraction.Ignore))
                top = ceiling.point;
            else if (CeilingFromLightBars(top, out float y))
                top.y = y;

            var fixture = new GameObject(light.name + " Fixture");
            fixture.transform.SetParent(transform, false);
            fixture.transform.position = top;

            // slim ceiling unit: dark housing with a flat red lens underneath
            var housing = Material(lit, housingColor);
            Part(PrimitiveType.Cube, fixture.transform, new Vector3(0f, -0.025f, 0f), new Vector3(0.34f, 0.05f, 0.11f), housing);
            Part(PrimitiveType.Cube, fixture.transform, new Vector3(-0.155f, -0.04f, 0f), new Vector3(0.03f, 0.03f, 0.115f), housing);   // end caps
            Part(PrimitiveType.Cube, fixture.transform, new Vector3(0.155f, -0.04f, 0f), new Vector3(0.03f, 0.03f, 0.115f), housing);

            var bulbMat = Material(lit, bulbOffColor);
            bulbMat.SetFloat("_Smoothness", 0.85f);
            bulbMat.EnableKeyword("_EMISSION");
            bulbMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            Part(PrimitiveType.Cube, fixture.transform, new Vector3(0f, -0.055f, 0f), new Vector3(0.28f, 0.02f, 0.085f), bulbMat);

            // the light sits just under the lens so it lights the room from the fixture
            light.transform.position = top + Vector3.down * 0.12f;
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

    // the office ceiling has no collider in some rooms, so read its height off the nearest ceiling light bar
    static bool CeilingFromLightBars(Vector3 spot, out float y)
    {
        y = 0f;
        float best = 6f;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.name != "Metal Housing") continue;
            Vector3 c = r.bounds.center;
            float d = new Vector2(c.x - spot.x, c.z - spot.z).magnitude;
            if (d < best && Mathf.Abs(r.bounds.max.y - spot.y) < 1f) { best = d; y = r.bounds.max.y; }
        }
        return best < 6f;
    }

    // slide the fixture along the ceiling if a camera or another light is already there
    static Vector3 ClearSpot(Vector3 spot)
    {
        var small = new List<Bounds>();
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Bounds b = r.bounds;
            if (b.size.x < 2f && b.size.z < 2f && b.size.y < 1f && Vector3.Distance(b.center, spot) < 1.5f) small.Add(b);
        }
        foreach (var offset in new[] { Vector3.zero, Vector3.right * 0.5f, Vector3.left * 0.5f, Vector3.forward * 0.5f, Vector3.back * 0.5f, Vector3.right * 0.8f, Vector3.left * 0.8f })
        {
            var area = new Bounds(spot + offset + Vector3.down * 0.05f, new Vector3(0.5f, 0.2f, 0.3f));
            bool blocked = false;
            foreach (var b in small) if (b.Intersects(area)) { blocked = true; break; }
            if (!blocked) return spot + offset;
        }
        return spot;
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
