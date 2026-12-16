using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Your character's thoughts at the bottom of the screen, with the key to press underneath.
// Each line shows once, when it becomes useful (lights out, first chase, first clue...).
public class HintDialogue : MonoBehaviour
{
    public TMP_FontAsset font;   // leave empty for the default font
    public float lineTime = 4.5f;

    static HintDialogue instance;

    TextMeshProUGUI thought, keyHint;
    CanvasGroup group;
    readonly Queue<(string line, string key, float time)> queue = new Queue<(string, string, float)>();
    readonly HashSet<string> shown = new HashSet<string>();
    bool showing;

    PlayerMovement player;
    Flashlight flashlight;
    MonsterFollow monster;
    bool wasChasing, everChased, wasTired;
    int lastClues;

    void Awake()
    {
        instance = this;
        BuildUI();
    }

    IEnumerator Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        flashlight = FindAnyObjectByType<Flashlight>(FindObjectsInactive.Include);
        monster = FindAnyObjectByType<MonsterFollow>();

        // wait for the intro cutscene to hand over control
        while (IntroCutscene.Active) yield return null;
        yield return new WaitForSeconds(0.8f);

        if (flashlight == null || !flashlight.IsOn)
        {
            Say("It's pitch black... I need some light.", "[F]  Flashlight", 30f, "dark");
            while (flashlight != null && !flashlight.IsOn) yield return null;
            Skip("dark");
            yield return new WaitForSeconds(1f);
        }

        Say("Where did everyone go? I have to find a way out.", "", lineTime, "start");
        Say("", "[WASD]  Move      [Shift]  Run      [C]  Crouch      [E]  Interact", 6f, "controls");
    }

    void Update()
    {
        if (player == null) return;

        if (monster != null)
        {
            bool chasing = monster.IsChasing;
            if (chasing && !wasChasing && !everChased)
            {
                everChased = true;
                Interrupt("What is THAT?! RUN!", "[Shift]  Sprint", 3.5f, "run");
            }
            if (!chasing && wasChasing && everChased)
                Say("I think I lost it... it can't see me as far with the flashlight off.", "[F]  Flashlight off to hide", 6f, "lost");
            wasChasing = chasing;
        }

        if (player.Tired && !wasTired && everChased)
            Say("Can't... breathe... I need to lose it around a corner.", "", 4f, "tired");
        wasTired = player.Tired;

        int clues = PlayerInteract.cluesFound;
        if (clues > lastClues)
        {
            if (clues == 1) Say("A number... this could be part of a code.", "[1-7]  Reread your notes", 5f, "firstclue");
            bool codeDone = true;
            foreach (int digit in PlayerInteract.code) if (digit < 0) codeDone = false;
            if (codeDone) Say("That's all four numbers. There was a keypad by the lab...", "", 5f, "code");
            lastClues = clues;
        }
    }

    // queue a line (each id only ever shows once)
    public static void Say(string line, string key, float time, string id)
    {
        if (instance == null || !instance.shown.Add(id)) return;
        instance.queue.Enqueue((line, key, time));
        if (!instance.showing) instance.StartCoroutine(instance.Run());
    }

    // show right now, dropping anything waiting
    void Interrupt(string line, string key, float time, string id)
    {
        if (!shown.Add(id)) return;
        queue.Clear();
        StopAllCoroutines();
        showing = false;
        queue.Enqueue((line, key, time));
        StartCoroutine(Run());
    }

    // hide a line early if it's still up (for example once you turn the flashlight on)
    void Skip(string id) => skipNow = true;
    bool skipNow;

    IEnumerator Run()
    {
        showing = true;
        while (queue.Count > 0)
        {
            var (line, key, time) = queue.Dequeue();
            thought.text = line;
            keyHint.text = key;
            skipNow = false;
            yield return FadeTo(1f, 0.35f);
            for (float t = 0f; t < time && !skipNow; t += Time.unscaledDeltaTime)
            {
                group.alpha = Hidden() ? 0f : 1f;
                yield return null;
            }
            yield return FadeTo(0f, 0.4f);
        }
        showing = false;
    }

    IEnumerator FadeTo(float target, float seconds)
    {
        float start = group.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Hidden() ? 0f : Mathf.Lerp(start, target, t / seconds);
            yield return null;
        }
        group.alpha = Hidden() ? 0f : target;
    }

    static bool Hidden() => PauseMenu.IsPaused || ClueReader.IsReading || GameOverScreen.IsShown || IntroCutscene.Active;

    void BuildUI()
    {
        var go = new GameObject("Hint Dialogue Canvas");
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        thought = MakeText(go.transform, "Thought", 40f, 175f, new Color(0.92f, 0.92f, 0.9f), FontStyles.Italic);
        keyHint = MakeText(go.transform, "Key Hint", 28f, 125f, new Color(0.75f, 0.75f, 0.72f, 0.9f), FontStyles.Normal);
    }

    TextMeshProUGUI MakeText(Transform parent, string name, float size, float y, Color color, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.outlineWidth = 0.15f;
        text.outlineColor = new Color32(0, 0, 0, 200);
        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(1600f, 60f);
        rt.anchoredPosition = new Vector2(0f, y);
        return text;
    }
}
