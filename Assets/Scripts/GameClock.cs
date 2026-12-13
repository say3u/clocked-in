using TMPro;
using UnityEngine;
using UnityEngine.Events;

// In-game clock that ticks toward midnight, then flips to 12:00 AM and flickers.
// Runs on scaled time, so it stops while the game is paused or the player is reading a clue.
public class GameClock : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] int startHour24 = 23;
    [SerializeField] int startMinute = 30;
    [SerializeField] float secondsUntilMidnight = 300f;  // real seconds from start to midnight
    [SerializeField] Color midnightColor = new Color(0.6f, 0.1f, 0.1f, 1f);
    [SerializeField] bool flickerAfterMidnight = true;

    // Hook the team's power-out / emergency lights / exits-lock here (Inspector) or listen in code
    public UnityEvent onMidnight;

    public static bool IsMidnight { get; private set; }

    float elapsed;
    bool midnightReached;
    Color normalColor;
    float flickerTimer;

    void Start()
    {
        IsMidnight = false;
        normalColor = label.color;
        Refresh();
    }

    void Update()
    {
        if (!midnightReached)
        {
            elapsed += Time.deltaTime;
            if (elapsed >= secondsUntilMidnight) TriggerMidnight();
            else Refresh();
        }
        else if (flickerAfterMidnight)
        {
            flickerTimer -= Time.unscaledDeltaTime;
            if (flickerTimer <= 0f)
            {
                float[] levels = { 1f, 1f, 0.35f, 0f };
                label.alpha = levels[Random.Range(0, levels.Length)];
                flickerTimer = Random.Range(0.05f, 0.4f);
            }
        }
    }

    // Also callable from other scripts to force midnight (for example a story trigger)
    public void TriggerMidnight()
    {
        if (midnightReached) return;

        midnightReached = true;
        IsMidnight = true;
        elapsed = secondsUntilMidnight;
        label.color = midnightColor;
        Refresh();
        onMidnight.Invoke();
    }

    void Refresh()
    {
        int startTotal = startHour24 * 60 + startMinute;
        int minutesToMidnight = Mathf.Max(1, 24 * 60 - startTotal);
        float progress = Mathf.Clamp01(elapsed / secondsUntilMidnight);

        int total = (startTotal + Mathf.FloorToInt(progress * minutesToMidnight)) % (24 * 60);
        int hour24 = total / 60;
        int minute = total % 60;

        string suffix = hour24 >= 12 ? "PM" : "AM";
        int hour12 = hour24 % 12;
        if (hour12 == 0) hour12 = 12;

        label.text = hour12 + ":" + minute.ToString("00") + " " + suffix;
    }
}
