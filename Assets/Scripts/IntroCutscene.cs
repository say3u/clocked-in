using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Opening cutscene: you wake up with your head on the desk, sit up, the monitor clock hits
// 12:00 AM, the power cuts, you look around and stand up, then you get control.
// Space skips it. Retry skips it too (the power just cuts right away).
// PowerOutage waits for this instead of its own timer while it's in the scene.
[DefaultExecutionOrder(-50)]
public class IntroCutscene : MonoBehaviour
{
    [Header("Camera path (world positions)")]
    public Vector3 headOnDeskPos = new Vector3(-1.75f, 0.99f, -1.55f);
    public Vector3 headOnDeskLook = new Vector3(-1.09f, 1.1f, -1.0f);
    public float headOnDeskRoll = 70f;
    public Vector3 sittingPos = new Vector3(-1.09f, 1.22f, -2.1f);
    public Vector3 lookAroundAt = new Vector3(2.5f, 1.3f, -2.6f);   // glance toward the aisle when the lights die

    [Header("Where you stand when you get control")]
    public Vector3 standingPos = new Vector3(0.6f, 1f, -2.1f);
    public float standingYaw = 0f;

    [Header("Monitor lock screen (sits in the monitor's own screen recess)")]
    public Vector3 screenCenter = new Vector3(-1.089f, 1.1035f, -0.957f);
    public Vector2 screenSize = new Vector2(0.50f, 0.284f);
    public float screenYaw = 180f;   // the screen faces the chair
    public string beforeTime = "11:59";
    public string midnightTime = "12:00";
    public string beforeDate = "Thursday, March 12";
    public string midnightDate = "Friday, March 13";

    [Header("Subtitles")]
    public string wakeLine = "...must have dozed off.";
    public string powerLine = "What the...?";
    public string controlHint = "Press F to turn on your flashlight";

    public static bool Active { get; private set; }
    public static bool PowerCutRequested { get; private set; }
    public TMP_FontAsset font;   // subtitle and skip hint font (same as the hints)
    public static bool SkipNext;   // GameOverScreen sets this so Retry doesn't replay the intro

    static readonly string[] playerScripts = { "PlayerMovement", "HeadBob", "Flashlight", "PlayerInteract", "FlashlightSway", "CameraShake", "PlayerBody" };

    Transform player, cam;
    Vector3 camPos;
    Quaternion camRot;
    readonly List<Behaviour> disabled = new List<Behaviour>();
    readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    readonly List<Renderer> hiddenBody = new List<Renderer>();
    Light flashlightLight;
    GameObject screen;
    TextMeshPro clockText, dateText;
    Light screenGlow;
    Canvas overlay;
    Image fade;
    RectTransform barTop, barBottom;
    TextMeshProUGUI subtitle, skipHint;
    Coroutine running;
    bool finished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Active = false; PowerCutRequested = false; SkipNext = false; }

    void Awake()
    {
        PowerCutRequested = false;
        Active = !SkipNext;
        if (SkipNext)
        {
            SkipNext = false;
            PowerCutRequested = true;   // straight into the dark
        }
    }

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p == null || Camera.main == null) { Finish(); return; }
        player = p.transform;
        cam = Camera.main.transform;

        PlacePlayer();
        if (!Active) return;

        BuildScreen();
        BuildOverlay();
        TakeOverPlayer();
        running = StartCoroutine(Play());
    }

    void Update()
    {
        if (!Active || finished) return;
        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
        {
            if (running != null) StopCoroutine(running);
            PowerCutRequested = true;
            if (screen != null) screen.SetActive(false);
            Finish();
        }
    }

    void LateUpdate()
    {
        if (!Active || finished || cam == null) return;
        cam.SetPositionAndRotation(camPos, camRot);
    }

    IEnumerator Play()
    {
        // black, then blink awake with your head on the desk
        SetPose(headOnDeskPos, Quaternion.LookRotation(headOnDeskLook - headOnDeskPos) * Quaternion.Euler(0, 0, headOnDeskRoll));
        fade.color = Color.black;
        yield return new WaitForSeconds(1.5f);
        yield return Fade(1f, 0.35f, 0.7f);
        yield return Fade(0.35f, 1f, 0.25f);
        yield return new WaitForSeconds(0.35f);
        yield return Fade(1f, 0f, 0.9f);
        yield return new WaitForSeconds(0.8f);

        // sit up and look at the monitor
        Subtitle(wakeLine);
        yield return MoveTo(sittingPos, LookAt(sittingPos, screenCenter + Vector3.down * 0.05f), 2.4f);
        yield return new WaitForSeconds(1.6f);
        Subtitle("");

        // midnight
        clockText.text = midnightTime;
        dateText.text = midnightDate;
        GameAudio.KeypadBeep();
        yield return new WaitForSeconds(1.4f);

        // the power cuts: PowerOutage flickers the office, the screen flickers with it
        PowerCutRequested = true;
        for (float t = 0f; t < 2f; t += 0.12f)
        {
            screen.SetActive(Random.value > 0.45f);
            yield return new WaitForSeconds(0.12f);
        }
        screen.SetActive(false);

        // pitch black for a moment, until the red emergency lights come on
        Subtitle(powerLine);
        yield return new WaitForSeconds(2.4f);

        // look around
        yield return MoveTo(sittingPos + Vector3.up * 0.03f, LookAt(sittingPos, lookAroundAt), 1.3f);
        yield return new WaitForSeconds(1.2f);
        Subtitle("");

        // stand up
        Vector3 standEye = standingPos + Vector3.up * 0.6f;
        yield return MoveTo(standEye, Quaternion.Euler(0f, standingYaw, 0f), 1.8f);
        Finish();
    }

    IEnumerator MoveTo(Vector3 pos, Quaternion rot, float seconds)
    {
        Vector3 fromPos = camPos;
        Quaternion fromRot = camRot;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            SetPose(Vector3.Lerp(fromPos, pos, k), Quaternion.Slerp(fromRot, rot, k));
            yield return null;
        }
        SetPose(pos, rot);
    }

    IEnumerator Fade(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        fade.color = new Color(0f, 0f, 0f, to);
    }

    static Quaternion LookAt(Vector3 from, Vector3 to) => Quaternion.LookRotation(to - from);

    void SetPose(Vector3 pos, Quaternion rot)
    {
        camPos = pos;
        camRot = rot;
        if (cam != null) cam.SetPositionAndRotation(pos, rot);
    }

    void Subtitle(string line)
    {
        if (subtitle != null) subtitle.text = line;
    }

    // you get control standing in the aisle next to your desk
    void PlacePlayer()
    {
        var controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        player.SetPositionAndRotation(standingPos, Quaternion.Euler(0f, standingYaw, 0f));
        if (controller != null) controller.enabled = true;
    }

    void TakeOverPlayer()
    {
        foreach (var b in player.GetComponentsInChildren<Behaviour>(true))
        {
            if (b != null && b.enabled && System.Array.IndexOf(playerScripts, b.GetType().Name) >= 0)
            {
                b.enabled = false;
                disabled.Add(b);
            }
        }

        var flashlight = player.GetComponentInChildren<Flashlight>(true);
        if (flashlight != null)
        {
            flashlightLight = flashlight.GetComponent<Light>();
            foreach (var l in flashlight.GetComponentsInChildren<Light>(true)) l.enabled = false;
        }

        // your own body would float in the aisle while the camera is at the desk
        foreach (var r in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            if (r.enabled) { r.enabled = false; hiddenBody.Add(r); }

        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c != overlay && c.enabled && c.isRootCanvas) { c.enabled = false; hiddenCanvases.Add(c); }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Finish()
    {
        if (finished) return;
        finished = true;

        if (cam != null && player != null)
        {
            cam.localPosition = new Vector3(0f, 0.6f, 0f);
            cam.localRotation = Quaternion.identity;
            PlacePlayer();
        }

        foreach (var b in disabled) if (b != null) b.enabled = true;
        foreach (var r in hiddenBody) if (r != null) r.enabled = true;
        foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
        if (flashlightLight != null) flashlightLight.enabled = false;   // dark until you press F

        Active = false;
        PowerCutRequested = true;
        if (overlay != null) StartCoroutine(FadeOutOverlay());

        var interact = player != null ? player.GetComponent<PlayerInteract>() : null;
        // the flashlight hint now comes from HintDialogue
        if (interact != null && !string.IsNullOrEmpty(controlHint) && FindAnyObjectByType<HintDialogue>() == null) interact.ShowMessage(controlHint);
    }

    IEnumerator FadeOutOverlay()
    {
        if (skipHint != null) skipHint.text = "";
        Subtitle("");
        float barHeight = barTop.sizeDelta.y;
        float startAlpha = fade.color.a;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = t / 0.8f;
            barTop.sizeDelta = barBottom.sizeDelta = new Vector2(0f, Mathf.Lerp(barHeight, 0f, k));
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(startAlpha, 0f, k));
            yield return null;
        }
        Destroy(overlay.gameObject);
    }

    void BuildScreen()
    {
        screen = new GameObject("Intro Monitor Screen");
        screen.transform.SetPositionAndRotation(screenCenter, Quaternion.Euler(0f, screenYaw, 0f));

        // lock screen wallpaper: dark blue at the top fading to teal, lit by itself
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(screen.transform, false);
        quad.transform.localScale = new Vector3(screenSize.x, screenSize.y, 1f);
        quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // a quad's front faces -Z
        var wallpaper = new Texture2D(4, 64) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++)
        {
            float k = y / 63f;
            var c = Color.Lerp(new Color(0.03f, 0.13f, 0.17f), new Color(0.02f, 0.04f, 0.1f), k);
            for (int x = 0; x < 4; x++) wallpaper.SetPixel(x, y, c);
        }
        wallpaper.Apply();
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        var mat = new Material(shader != null ? shader : Shader.Find("Unlit/Texture"));
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", wallpaper);
        mat.mainTexture = wallpaper;
        quad.GetComponent<Renderer>().material = mat;
        quad.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        clockText = ScreenText("Clock", beforeTime, 1.25f, 0.022f, FontStyles.Normal);
        dateText = ScreenText("Date", beforeDate, 0.3f, -0.05f, FontStyles.Normal);

        // the screen lights up the keyboard and your face a little
        var glowGo = new GameObject("Screen Glow");
        glowGo.transform.SetParent(screen.transform, false);
        glowGo.transform.localPosition = new Vector3(0f, 0f, 0.3f);
        screenGlow = glowGo.AddComponent<Light>();
        screenGlow.type = LightType.Point;
        screenGlow.color = new Color(0.5f, 0.7f, 0.9f);
        screenGlow.range = 1.4f;
        screenGlow.intensity = 0.45f;
        screenGlow.shadows = LightShadows.None;
    }

    TextMeshPro ScreenText(string name, string text, float size, float y, FontStyles style)
    {
        var go = new GameObject(name);
        go.transform.SetParent(screen.transform, false);
        go.transform.localPosition = new Vector3(0f, y, 0.001f);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var t = go.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.92f, 0.95f, 1f);
        t.rectTransform.sizeDelta = new Vector2(screenSize.x, 0.12f);
        return t;
    }

    void BuildOverlay()
    {
        var go = new GameObject("Intro Overlay");
        overlay = go.AddComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 500;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        barTop = Bar("Bar Top", 1f);
        barBottom = Bar("Bar Bottom", 0f);

        var fadeGo = new GameObject("Fade", typeof(RectTransform));
        fadeGo.transform.SetParent(go.transform, false);
        fade = fadeGo.AddComponent<Image>();
        fade.color = Color.black;
        fade.raycastTarget = false;
        Stretch(fade.rectTransform);

        subtitle = Text("Subtitle", 32f, new Vector2(0.5f, 0f), new Vector2(0f, 150f));
        subtitle.fontStyle = FontStyles.Italic;
        skipHint = Text("Skip Hint", 22f, new Vector2(1f, 0f), new Vector2(-170f, 50f));
        skipHint.text = HintDialogue.Key("Space") + "Skip";
        skipHint.color = new Color(1f, 1f, 1f, 0.6f);
    }

    RectTransform Bar(string name, float anchorY)
    {
        var bar = new GameObject(name, typeof(RectTransform));
        bar.transform.SetParent(overlay.transform, false);
        var img = bar.AddComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, anchorY);
        rt.anchorMax = new Vector2(1f, anchorY);
        rt.pivot = new Vector2(0.5f, anchorY);
        rt.sizeDelta = new Vector2(0f, 120f);
        rt.anchoredPosition = Vector2.zero;
        return rt;
    }

    TextMeshProUGUI Text(string name, float size, Vector2 anchor, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(overlay.transform, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = "";
        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(1200f, 80f);
        rt.anchoredPosition = position;
        return text;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
