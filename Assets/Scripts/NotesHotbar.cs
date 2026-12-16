using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Lives on an active canvas; only the bar child is hidden when it is unavailable.
public class NotesHotbar : MonoBehaviour
{
    [SerializeField] GameObject bar;
    [SerializeField] Button[] slots;
    [SerializeField] GameObject[] icons;
    [SerializeField] TMP_Text selectedTitle;
    [SerializeField] Outline[] borders;
    [SerializeField, Range(0f, 1f)] float gameplayOpacity = .4f;

    CanvasGroup visibility;

    static readonly Key[] numberKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7 };
    static readonly Key[] numpadKeys = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7 };
    static NotesHotbar instance;

    readonly List<(string title, string body, DocumentStyle style, string annotation)> notes = new List<(string, string, DocumentStyle, string)>();
    int selectedIndex = -1;
    int hoveredIndex = -1;

    public int Count => notes.Count;
    bool Unavailable => PauseMenu.IsPaused || CodeLock.IsOpen || CaughtJumpscare.IsPlaying ||
        GameOverScreen.IsShown || ElevatorExit.IsDeparting || ElevatorExit.Escaped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    void Awake()
    {
        instance = this;
        visibility = bar.GetComponent<CanvasGroup>();
        if (visibility == null) visibility = bar.AddComponent<CanvasGroup>();
        visibility.alpha = gameplayOpacity;
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].onClick.AddListener(() => Open(index));
            var hover = slots[i].gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { hoveredIndex = index; RefreshTitle(); });
            hover.triggers.Add(enter);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { hoveredIndex = -1; RefreshTitle(); });
            hover.triggers.Add(exit);
        }
        RefreshSlots();
        bar.SetActive(false);
    }

    public static void Remember(string title, string body, DocumentStyle style = DocumentStyle.Plain, string annotation = "")
    {
        if (instance == null)
        {
            Debug.LogWarning("Add the NotesHotbarCanvas prefab to keep collected documents.");
            return;
        }

        for (int i = 0; i < instance.notes.Count; i++)
            if (instance.notes[i].title == title && instance.notes[i].body == body) return;

        if (instance.notes.Count >= instance.slots.Length)
        {
            Debug.LogWarning("The notes hotbar has no empty slots.");
            return;
        }

        instance.notes.Add((title, body, style, annotation));
        instance.selectedIndex = instance.notes.Count - 1;
        instance.RefreshSlots();
        instance.bar.SetActive(!instance.Unavailable);
    }

    public bool Open(int index)
    {
        if (index < 0 || index >= notes.Count || Unavailable ||
            ClueReader.ClosedFrame == Time.frameCount || CodeLock.ClosedFrame == Time.frameCount) return false;

        var note = notes[index];
        if (!ClueReader.ShowStored(note.title, note.body, note.style, note.annotation)) return false;
        selectedIndex = index;
        GameAudio.PaperRustle();
        RefreshSlots();
        return true;
    }

    void Update()
    {
        bool visible = notes.Count > 0 && !Unavailable;
        if (bar.activeSelf != visible) bar.SetActive(visible);
        if (!visible)
        {
            hoveredIndex = -1;
            RefreshTitle();
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        for (int i = 0; i < Mathf.Min(slots.Length, numberKeys.Length); i++)
        {
            if (!keyboard[numberKeys[i]].wasPressedThisFrame && !keyboard[numpadKeys[i]].wasPressedThisFrame) continue;
            Open(i);
            break;
        }
    }

    void RefreshSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            bool collected = i < notes.Count;
            slots[i].interactable = collected;
            icons[i].SetActive(collected);
            borders[i].effectColor = collected && i == selectedIndex ? Color.white : Color.clear;
        }
        RefreshTitle();
    }

    void LateUpdate()
    {
        visibility.alpha = ClueReader.IsReading ? 1f : gameplayOpacity;
        RefreshTitle();
    }

    void RefreshTitle()
    {
        int index = hoveredIndex >= 0 && hoveredIndex < notes.Count ? hoveredIndex : selectedIndex;
        string title = ClueReader.IsReading && index >= 0 && index < notes.Count ? notes[index].title : "";
        if (selectedTitle.text != title) selectedTitle.text = title;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
