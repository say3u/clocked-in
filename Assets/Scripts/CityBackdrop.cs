using UnityEngine;
using UnityEngine.Rendering;

// The blocky night city you see out the office windows.
// Builds a ring of box towers around the building when the game starts (same city every time,
// because the seed is fixed). The office is high up, so the streets are far below in the haze.
// Right-click the component > Rebuild City to preview it in the editor without pressing Play.
public class CityBackdrop : MonoBehaviour
{
    public Material towerMaterial;
    public Material beaconMaterial;

    [Header("Layout")]
    public int seed = 4;
    public int towerCount = 280;
    public float innerRadius = 50f;     // nothing closer than this to the office
    public float outerRadius = 480f;
    public float groundY = -120f;       // street level, way below our floor (y = 0)

    [Header("Tower size")]
    public Vector2 width = new Vector2(14f, 40f);
    public Vector2 nearTopY = new Vector2(-60f, 25f);   // tops of towers close by
    public Vector2 farTopY = new Vector2(-40f, 90f);    // far towers can be taller (the downtown)

    [Header("Rooftop lights")]
    public bool rooftopLights = true;   // red warning lights on the tall towers
    public float beaconMinTopY = 10f;   // towers taller than this get a red warning light
    public float beaconSize = 2.2f;

    const string RootName = "Generated City";

    void Awake()
    {
        Build();
    }

    [ContextMenu("Rebuild City")]
    public void Build()
    {
        var old = transform.Find(RootName);
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }

        var root = new GameObject(RootName).transform;
        root.SetParent(transform, false);
        if (!Application.isPlaying) root.gameObject.hideFlags = HideFlags.DontSave;  // editor preview isn't saved into the scene

        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var rnd = new System.Random(seed);
        float R() => (float)rnd.NextDouble();

        for (int i = 0; i < towerCount; i++)
        {
            // more towers near the middle of the ring, fewer far out
            float angle = R() * Mathf.PI * 2f;
            float t = Mathf.Sqrt(R());
            float radius = Mathf.Lerp(innerRadius, outerRadius, t);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);

            float w = Mathf.Lerp(width.x, width.y, R());
            float d = Mathf.Lerp(width.x, width.y, R());
            Vector2 topRange = Vector2.Lerp(nearTopY, farTopY, t);
            float top = Mathf.Lerp(topRange.x, topRange.y, R() * R());   // most towers stay low, a few stick up
            if (R() < 0.06f) top += 40f;                                    // the odd skyscraper

            float topWithCrown = top;
            Box(root, cube, towerMaterial, pos, w, d, groundY, top, "Tower");

            // blocky stepped top
            if (R() < 0.55f)
            {
                float sw = w * Mathf.Lerp(0.4f, 0.7f, R());
                float sd = d * Mathf.Lerp(0.4f, 0.7f, R());
                float sh = Mathf.Lerp(4f, 14f, R());
                Vector3 off = new Vector3((R() - 0.5f) * (w - sw), 0, (R() - 0.5f) * (d - sd));
                Box(root, cube, towerMaterial, pos + off, sw, sd, top, top + sh, "Crown");
                topWithCrown = top + sh;
                pos += off;

                // antenna
                if (R() < 0.35f)
                {
                    float ah = Mathf.Lerp(8f, 20f, R());
                    Box(root, cube, towerMaterial, pos, 0.8f, 0.8f, topWithCrown, topWithCrown + ah, "Antenna");
                    topWithCrown += ah;
                }
            }

            if (rooftopLights && topWithCrown > beaconMinTopY && beaconMaterial != null)
            {
                var b = Box(root, cube, beaconMaterial, pos, beaconSize, beaconSize, topWithCrown, topWithCrown + beaconSize, "Beacon");
                b.name = "Beacon";
            }
        }
    }

    static GameObject Box(Transform parent, Mesh mesh, Material mat, Vector3 xz, float w, float d, float bottom, float top, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(xz.x, (bottom + top) * 0.5f, xz.z);
        go.transform.localScale = new Vector3(w, Mathf.Max(0.1f, top - bottom), d);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return go;
    }
}
