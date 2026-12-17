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
    [SerializeField] Color normalColor = new Color(0.85f, 0.84f, 0.8f, 0.85f);
    [SerializeField] Color tiredColor = new Color(0.6f, 0.12f, 0.1f, 0.9f);
    [SerializeField] float hideDelay = 1f;    // seconds at full stamina before the bar fades away
    [SerializeField] float fadeInSpeed = 8f;
    [SerializeField] float fadeOutSpeed = 1.5f;

    float timeFull;

    void Start()
    {
        if (player == null) player = FindAnyObjectByType<PlayerMovement>();
        group.alpha = 0f;

        // one thin quiet line at the top of the screen, nothing else
        var bar = (RectTransform)group.transform;
        bar.sizeDelta = new Vector2(240f, 3f);
        var back = bar.GetComponentInChildren<Image>();
        if (back != null && back != fillImage) back.color = new Color(1f, 1f, 1f, 0.12f);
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
        fillImage.color = player.Tired ? tiredColor : normalColor;

        bool full = value >= 0.999f && !player.Tired;
        timeFull = full ? timeFull + Time.unscaledDeltaTime : 0f;

        float target = (full && timeFull > hideDelay) ? 0f : 1f;
        float speed = target > group.alpha ? fadeInSpeed : fadeOutSpeed;
        group.alpha = Mathf.MoveTowards(group.alpha, target, speed * Time.unscaledDeltaTime);
    }
}
