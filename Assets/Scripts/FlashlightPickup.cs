using UnityEngine;

// The flashlight lying on your desk. You start empty-handed after the intro.
// Press E to pick it up: the first-person hand and flashlight show up and F starts working.
public class FlashlightPickup : Interactable
{
    public GameObject model;                 // Brandon's FirstPersonFlashlight prefab (the hand piece is hidden on the desk)
    public string handPieceName = "Hand and Forearm";
    public float length = 0.24f;             // how long the flashlight is on the desk
    public float findGlow = 0.07f;           // faint light so you can make it out in the dark

    public static bool HasFlashlight { get; private set; }
    public static bool Required { get; private set; }   // false in scenes without a pickup, so F just works there

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { HasFlashlight = false; Required = false; }

    public override string Prompt => "E: Pick up flashlight";

    void Awake() => Required = true;

    void Start()
    {
        // a fresh game (the intro plays) starts empty-handed; Retry keeps it if you already had it
        if (IntroCutscene.Active) HasFlashlight = false;
        if (HasFlashlight) { Destroy(gameObject); return; }

        if (model != null) PlaceModel();

        var box = gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(length + 0.04f, 0.08f, 0.1f);
        box.center = new Vector3(0f, 0.03f, 0f);

        if (findGlow > 0f)
        {
            var glow = new GameObject("Find Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(0.75f, 0.8f, 1f);
            glow.range = 0.7f;
            glow.intensity = findGlow;
            glow.shadows = LightShadows.None;
        }
    }

    // copy of the model without the hand, laid flat along this object's X axis and resting on the desk
    void PlaceModel()
    {
        // use the prefab's Model child: it has the materials, and skips the hand rig script
        var source = model.transform.Find("Model");
        var copy = Instantiate(source != null ? source.gameObject : model, transform, false);
        copy.name = "Desk Flashlight";
        foreach (var t in copy.GetComponentsInChildren<Transform>(true))
            if (t.name == handPieceName) t.gameObject.SetActive(false);
        foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var l in copy.GetComponentsInChildren<Light>(true)) Destroy(l);

        // the model's longest side becomes its length on the desk
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;
        copy.transform.localScale = Vector3.one;
        Bounds b = LocalBounds(copy.transform);
        Vector3 s = b.size;
        Quaternion lay = Quaternion.identity;
        if (s.y >= s.x && s.y >= s.z) lay = Quaternion.Euler(0f, 0f, 90f);
        else if (s.z >= s.x && s.z >= s.y) lay = Quaternion.Euler(0f, 90f, 0f);
        copy.transform.localRotation = lay;

        b = LocalBounds(copy.transform);
        float scale = length / Mathf.Max(0.001f, b.size.x);
        copy.transform.localScale = Vector3.one * scale;
        b = LocalBounds(copy.transform);
        copy.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);

        foreach (var r in copy.GetComponentsInChildren<Renderer>())
        {
            r.gameObject.layer = gameObject.layer;   // the hand rig draws on its own layer; the desk copy is normal scenery
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    // bounds of all visible pieces, in this object's local space
    Bounds LocalBounds(Transform root)
    {
        bool any = false;
        var b = new Bounds();
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (!r.gameObject.activeInHierarchy) continue;
            var rb = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = rb.center + Vector3.Scale(rb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = transform.InverseTransformPoint(corner);
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    public override void Interact(PlayerInteract player)
    {
        HasFlashlight = true;
        GameAudio.ItemPickup();
        Destroy(gameObject);
    }
}
