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

    float timeFull;

    void Start()
    {
        if (player == null) player = FindAnyObjectByType<PlayerMovement>();
        group.alpha = 0f;
    }

    void Update()
    {
        if (player == null) return;

        float value = Mathf.Clamp01(player.Stamina01);
        fill.anchorMax = new Vector2(value, 1f);
        fillImage.color = player.Tired ? tiredColor : normalColor;

        bool full = value >= 0.999f && !player.Tired;
        timeFull = full ? timeFull + Time.unscaledDeltaTime : 0f;

        float target = (full && timeFull > hideDelay) ? 0f : 1f;
        float speed = target > group.alpha ? fadeInSpeed : fadeOutSpeed;
        group.alpha = Mathf.MoveTowards(group.alpha, target, speed * Time.unscaledDeltaTime);
    }
}
