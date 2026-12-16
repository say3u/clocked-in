using System.Collections.Generic;
using UnityEngine;

// Puts rows of little blinking status LEDs on the front of every server rack
// (any renderer with "Server_Room_server" in its name). They keep blinking after the power cut,
// like they're on backup power, so the server room is never fully dark.
public class ServerLights : MonoBehaviour
{
    public string serverNameContains = "Server_Room_server";
    public Color rackColor = new Color(0.16f, 0.17f, 0.19f);   // dark charcoal cabinets instead of the plain white
    public Vector3 localFront = new Vector3(-1f, 0f, 0f);        // the glass door side, in the model's own axes
    public float unitFrontOffset = 0.035f;                       // how far the server units' faces are in front of the pivot
    public float[] unitHeights = { 0.13f, 0.455f, 0.76f, 1.07f, 1.375f, 1.68f };   // the 6 server units, above the pivot
    public int ledsPerUnit = 6;
    public float ledSize = 0.014f;
    public float glow = 3f;
    public Color[] colors =
    {
        new Color(0.1f, 1f, 0.3f),   // green, most of them
        new Color(0.1f, 1f, 0.3f),
        new Color(0.1f, 1f, 0.3f),
        new Color(0.2f, 0.55f, 1f),  // blue
        new Color(1f, 0.6f, 0.1f),   // amber
    };
    public float rackLightIntensity = 0.25f;   // faint colored spill on the floor in front of each rack

    class Led { public Material mat; public Color color; public float rate, phase; public bool steady; }
    readonly List<Led> leds = new List<Led>();
    Material rackMaterial;

    void Start()
    {
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.name.Contains(serverNameContains)) continue;
            if (rackMaterial == null) { rackMaterial = new Material(r.sharedMaterial); rackMaterial.SetColor("_BaseColor", rackColor); }
            r.sharedMaterial = rackMaterial;

            Vector3 front = r.transform.TransformDirection(localFront).normalized;
            var holder = new GameObject(r.name + " LEDs").transform;
            holder.SetParent(transform, false);
            holder.SetPositionAndRotation(r.transform.position + front * unitFrontOffset, Quaternion.LookRotation(-front));

            foreach (float height in unitHeights)
            {
                for (int i = 0; i < ledsPerUnit; i++)
                {
                    float x = 0.06f + i * ledSize * 2.4f;
                    float y = height;
                    var led = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(led.GetComponent<Collider>());
                    led.transform.SetParent(holder, false);
                    led.transform.localPosition = new Vector3(x, y, -0.002f);
                    led.transform.localRotation = Quaternion.identity;
                    led.transform.localScale = Vector3.one * ledSize;
                    var color = colors[Random.Range(0, colors.Length)];
                    var mat = new Material(unlit);
                    mat.SetColor("_BaseColor", color);
                    var rend = led.GetComponent<Renderer>();
                    rend.sharedMaterial = mat;
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    leds.Add(new Led { mat = mat, color = color, rate = Random.Range(1.5f, 9f), phase = Random.value * 10f, steady = Random.value < 0.3f });
                }
            }

            if (rackLightIntensity > 0f)
            {
                var spill = new GameObject("Rack Glow").AddComponent<Light>();
                spill.transform.SetParent(holder, false);
                spill.transform.localPosition = new Vector3(0f, 1f, -0.6f);
                spill.type = LightType.Point;
                spill.color = new Color(0.3f, 0.9f, 0.6f);
                spill.range = 1.6f;
                spill.intensity = rackLightIntensity;
                spill.shadows = LightShadows.None;
            }
        }
    }

    void Update()
    {
        float t = Time.time;
        foreach (var led in leds)
        {
            float on = led.steady ? 1f : (Mathf.Sin(t * led.rate + led.phase) > -0.2f ? 1f : 0.08f);
            led.mat.SetColor("_BaseColor", led.color * on * (on > 0.5f ? glow : 1f));
        }
    }
}
