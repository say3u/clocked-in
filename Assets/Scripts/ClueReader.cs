using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Keep this on an active canvas; only the panel child starts hidden.
public class ClueReader : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text titleLabel;
    [SerializeField] TMP_Text bodyLabel;
    [SerializeField] Button closeButton;
    [SerializeField] DocumentPresentation presentation;

    static ClueReader instance;
    public static bool IsReading => instance != null && instance.reading;
    public static int ClosedFrame { get; private set; } = -1;

    readonly List<MonoBehaviour> disabledForReading = new List<MonoBehaviour>();
    bool reading;
    int openedFrame;
    float previousTimeScale;
    bool previousAudioPause;
    CursorLockMode previousCursorLock;
    bool previousCursorVisible;
    GameObject previousSelection;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        ClosedFrame = -1;
    }

    void Awake()
    {
        instance = this;
        panel.SetActive(false);
        closeButton.onClick.AddListener(Close);
    }

    public static bool Show(string title, string body, DocumentStyle style = DocumentStyle.Plain, string annotation = "")
    {
        if (instance == null)
        {
            Debug.LogWarning("Add the ClueReaderCanvas prefab to the scene before placing clues.");
            return false;
        }

        if (IsReading || PauseMenu.IsPaused || GameOverScreen.IsShown ||
            ElevatorExit.Escaped || Time.timeScale <= 0f) return false;

        instance.Open(title, body, style, annotation);
        return true;
    }

    // Switching an archived document keeps the original pause/cursor snapshot intact.
    public static bool ShowStored(string title, string body, DocumentStyle style = DocumentStyle.Plain, string annotation = "")
    {
        if (instance == null || PauseMenu.IsPaused || CodeLock.IsOpen || CaughtJumpscare.IsPlaying ||
            GameOverScreen.IsShown || ElevatorExit.IsDeparting || ElevatorExit.Escaped) return false;
        if (!IsReading) return Show(title, body, style, annotation);

        instance.SetDocument(title, body, style, annotation);
        instance.openedFrame = Time.frameCount;
        return true;
    }

    void SetDocument(string title, string body, DocumentStyle style, string annotation)
    {
        titleLabel.text = title;
        bodyLabel.text = body;
        if (presentation != null) presentation.Apply(style, title, body, annotation);
        else if (!string.IsNullOrEmpty(annotation)) bodyLabel.text += "\n\n" + annotation;
    }

    void Open(string title, string body, DocumentStyle style, string annotation)
    {
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        previousSelection = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject : null;

        reading = true;
        openedFrame = Time.frameCount;
        SetDocument(title, body, style, annotation);

        disabledForReading.Clear();
        DisableForReading(FindFirstObjectByType<PlayerMovement>());
        DisableForReading(FindFirstObjectByType<Flashlight>());
        DisableForReading(FindFirstObjectByType<HeadBob>());

        // Freeze navigation, animation, the clock, and scare timers together.
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        panel.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    void DisableForReading(MonoBehaviour script)
    {
        if (script == null || !script.enabled) return;
        disabledForReading.Add(script);
        script.enabled = false;
    }

    void Update()
    {
        if (!reading || Time.frameCount == openedFrame) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.eKey.wasPressedThisFrame ||
            keyboard.escapeKey.wasPressedThisFrame)) Close();
    }

    public void Close()
    {
        if (!reading) return;

        reading = false;
        ClosedFrame = Time.frameCount;
        panel.SetActive(false);

        bool gameplayEnded = GameOverScreen.IsShown || ElevatorExit.Escaped;
        if (!gameplayEnded && !PauseMenu.IsPaused)
        {
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            foreach (var script in disabledForReading)
                if (script != null) script.enabled = true;

            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection);
        }
        disabledForReading.Clear();
    }

    void OnDisable()
    {
        Close();
        if (instance == this) instance = null;
    }

    void OnEnable()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
    }
}
