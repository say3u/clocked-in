using UnityEngine;
using UnityEngine.UI;

// Thin stamina bar that fades out when full. Needs these two lines added to PlayerMovement:
//   public float Stamina01 => stamina / maxStamina;
//   public bool Tired => tired;
public class StaminaBar : MonoBehaviour
{
    [SerializeField] PlayerMovement player;   // optional, found automatically if left empty
    [SerializeField] CanvasGroup group;       // on the StaminaBar root, controls the fade
    [SerializeField] RectTransform fill;      // stretch/stretch, all offsets 0
    [SerializeField] Image fillImage;
    [SerializeField] Color normalColor = new Color(0.85f, 0.82f, 0.72f, 1f);
    [SerializeField] Color tiredColor = new Color(0.55f, 0.1f, 0.1f, 1f);
    [SerializeField] float hideDelay = 1f;    // seconds at full stamina before the bar fades away
    [SerializeField] float fadeInSpeed = 8f;
    [SerializeField] float fadeOutSpeed = 1.5f;

    [Header("Look")]
    [SerializeField] Color lowColor = new Color(0.85f, 0.45f, 0.15f, 1f);   // runs warm orange as it drains
    [SerializeField] Color trailColor = new Color(1f, 1f, 1f, 0.35f);      // the part you just used, catches up after a moment
    [SerializeField] float trailDelay = 0.35f;
    [SerializeField] float trailSpeed = 0.8f;

    float timeFull;
    float trail = 1f, trailWait;
    RectTransform trailRect;
    Image glow;

    void Start()
    {
        if (player == null) player = FindAnyObjectByType<PlayerMovement>();
        group.alpha = 0f;
        Dress();
    }

    // thin frame, a fading "just used" trail behind the fill, and a soft glow under it
    void Dress()
    {
        var bar = (RectTransform)group.transform;
        bar.sizeDelta = new Vector2(360f, 6f);

        var frame = MakeImage("Frame", bar, new Color(0f, 0f, 0f, 0.6f));
        frame.rectTransform.offsetMin = new Vector2(-2f, -2f);
        frame.rectTransform.offsetMax = new Vector2(2f, 2f);
        frame.transform.SetAsFirstSibling();

        glow = MakeImage("Glow", bar, new Color(1f, 0.9f, 0.7f, 0f));
        glow.rectTransform.offsetMin = new Vector2(-6f, -5f);
        glow.rectTransform.offsetMax = new Vector2(6f, 5f);
        glow.transform.SetAsFirstSibling();

        trailRect = MakeImage("Trail", fill.parent, trailColor).rectTransform;
        trailRect.SetSiblingIndex(fill.GetSiblingIndex());

        // little notches every quarter so you can read how much is left at a glance
        for (int i = 1; i < 4; i++)
        {
            var notch = MakeImage("Notch", bar, new Color(0f, 0f, 0f, 0.55f)).rectTransform;
            notch.anchorMin = new Vector2(i / 4f, 0f);
            notch.anchorMax = new Vector2(i / 4f, 1f);
            notch.offsetMin = new Vector2(-1f, 0f);
            notch.offsetMax = new Vector2(1f, 0f);
        }
    }

    static Image MakeImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // drains in from both ends toward the middle
    static void SetWidth(RectTransform rt, float value)
    {
        rt.anchorMin = new Vector2(0.5f - value / 2f, 0f);
        rt.anchorMax = new Vector2(0.5f + value / 2f, 1f);
    }

    void Update()
    {
        if (player == null) return;

        float value = Mathf.Clamp01(player.Stamina01);
        SetWidth(fill, value);

        // trail waits a moment, then slides down to the real value
        if (value >= trail) { trail = value; trailWait = trailDelay; }
        else if ((trailWait -= Time.unscaledDeltaTime) <= 0f) trail = Mathf.MoveTowards(trail, value, trailSpeed * Time.unscaledDeltaTime);
        if (trailRect != null) SetWidth(trailRect, trail);

        if (player.Tired)
        {
            // out of breath: pulse red
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 9f);
            fillImage.color = Color.Lerp(tiredColor * 0.6f, tiredColor, pulse);
            if (glow != null) glow.color = new Color(tiredColor.r, 0.05f, 0.05f, 0.25f * pulse);
        }
        else
        {
            fillImage.color = Color.Lerp(lowColor, normalColor, Mathf.InverseLerp(0.15f, 0.7f, value));
            if (glow != null) glow.color = new Color(1f, 0.9f, 0.7f, 0.08f);
        }

        bool full = value >= 0.999f && !player.Tired;
        timeFull = full ? timeFull + Time.unscaledDeltaTime : 0f;

        float target = (full && timeFull > hideDelay) ? 0f : 1f;
        float speed = target > group.alpha ? fadeInSpeed : fadeOutSpeed;
        group.alpha = Mathf.MoveTowards(group.alpha, target, speed * Time.unscaledDeltaTime);
    }
}
