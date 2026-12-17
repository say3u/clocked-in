using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Keybind and feature hints at the bottom of the screen, each shown once when it becomes useful,
// plus short messages from interactions (door unlocked, key picked up...).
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

        if (FlashlightPickup.Required && !FlashlightPickup.HasFlashlight)
        {
            Say("", "Your flashlight is on the desk", 30f, "find");
            while (!FlashlightPickup.HasFlashlight) yield return null;
            Skip("find");
            yield return new WaitForSeconds(0.6f);
        }

        var clueSequence = FindAnyObjectByType<ClueSequence>();
        if (clueSequence != null && clueSequence.CurrentIndex == 0)
        {
            var deskNote = FindAnyObjectByType<DeskClipboardNote>();
            if (deskNote != null)
                Message(deskNote.HasBeenRead
                    ? "Maybe I should check that note in the break room."
                    : "There's a note on my clipboard.", 6f);
        }

        if (flashlight == null || !flashlight.IsOn)
        {
            Say("", Key("F") + "Flashlight", 30f, "dark");
            while (flashlight != null && !flashlight.IsOn) yield return null;
            Skip("dark");
            yield return new WaitForSeconds(1f);
        }

        Say("", Key("WASD") + "Move     " + Key("Shift") + "Sprint     " + Key("C") + "Crouch     " + Key("Esc") + "Pause", 6f, "controls");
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
                Interrupt("", Key("Shift") + "Sprint", 3.5f, "run");
            }
            if (!chasing && wasChasing && everChased)
                Say("", Key("F") + "Flashlight off so it can't spot you from as far", 5f, "lost");
            wasChasing = chasing;
        }

        if (player.Tired && !wasTired && everChased)
            Say("", "Out of stamina. Walk to recover", 3.5f, "tired");
        wasTired = player.Tired;

        int clues = PlayerInteract.cluesFound;
        if (clues > lastClues)
        {
            if (clues == 1) Say("", Key("1-7") + "Reread your notes", 5f, "firstclue");
            lastClues = clues;
        }
    }

    // "F" -> a little key chip in front of the action
    public static string Key(string key) => $"<color=#F2C46B>[{key}]</color>  ";

    // short message from an interaction, on its own line above the hints
    public static bool Message(string text, float seconds = 3f)
    {
        if (instance == null) return false;
        instance.message.text = text;
        instance.messageTimer = seconds;
        return true;
    }

    float messageTimer;
    TextMeshProUGUI message;
    CanvasGroup messageGroup;

    void LateUpdate()
    {
        if (messageGroup == null) return;
        messageTimer -= Time.unscaledDeltaTime;
        float target = messageTimer > 0f && !Hidden() ? 1f : 0f;
        messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, target, Time.unscaledDeltaTime * (target > 0f ? 6f : 2.5f));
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

        thought = MakeText(go.transform, "Thought", 28f, 150f, new Color(0.92f, 0.92f, 0.9f), FontStyles.Normal);
        keyHint = MakeText(go.transform, "Key Hint", 26f, 95f, new Color(0.9f, 0.9f, 0.88f), FontStyles.Normal);

        // messages get their own canvas group so they fade separately from the hints
        var msgGo = new GameObject("Message Canvas");
        msgGo.transform.SetParent(transform, false);
        var msgCanvas = msgGo.AddComponent<Canvas>();
        msgCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        msgCanvas.sortingOrder = 301;
        var msgScaler = msgGo.AddComponent<CanvasScaler>();
        msgScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        msgScaler.referenceResolution = new Vector2(1920f, 1080f);
        messageGroup = msgGo.AddComponent<CanvasGroup>();
        messageGroup.alpha = 0f;
        messageGroup.interactable = false;
        messageGroup.blocksRaycasts = false;
        message = MakeText(msgGo.transform, "Message", 27f, 190f, Color.white, FontStyles.Normal);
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
        text.outlineWidth = 0.18f;
        text.outlineColor = new Color32(0, 0, 0, 220);
        text.characterSpacing = 1f;
        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(1600f, 60f);
        rt.anchoredPosition = new Vector2(0f, y);
        return text;
    }
}
