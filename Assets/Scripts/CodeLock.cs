using UnityEngine;
using UnityEngine.InputSystem;

// Put on the lab door keypad (it needs a collider). Look at it and press E to type the code.
// The right code opens the lab door.
public class CodeLock : Interactable
{
    public string correctCode = "1234";   // must match the clue digits, in order
    public GameObject door;               // the door leaf, with its origin at the hinge

    public static bool IsOpen { get; private set; }
    public static int ClosedFrame { get; private set; } = -1;

    string typed = "";
    string status = "";
    float statusTimer;
    int openedFrame;
    PlayerMovement player;

    public override string Prompt => "Press E to use keypad";

    void Start()
    {
        IsOpen = false;   // reset when the scene restarts
        player = FindAnyObjectByType<PlayerMovement>();
    }

    public override void Interact(PlayerInteract who)
    {
        if (IsOpen) return;

        IsOpen = true;
        openedFrame = Time.frameCount;
        typed = "";
        status = "";
        if (player != null) player.enabled = false;   // stop walking while typing
        if (Keyboard.current != null) Keyboard.current.onTextInput += OnType;
    }

    void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        ClosedFrame = Time.frameCount;
        if (Keyboard.current != null) Keyboard.current.onTextInput -= OnType;
        if (player != null) player.enabled = true;
    }

    // works with the number row and the numpad
    void OnType(char c)
    {
        if (!IsOpen || PauseMenu.IsPaused) return;
        if (char.IsDigit(c) && typed.Length < correctCode.Length) { typed += c; GameAudio.KeypadBeep(); }
    }

    void Update()
    {
        if (statusTimer > 0) statusTimer -= Time.unscaledDeltaTime;

        var kb = Keyboard.current;
        if (kb == null || !IsOpen || PauseMenu.IsPaused) return;

        if (kb.backspaceKey.wasPressedThisFrame && typed.Length > 0)
            typed = typed.Substring(0, typed.Length - 1);

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            Submit();
        else if (kb.eKey.wasPressedThisFrame && Time.frameCount != openedFrame)
            Close();
    }

    void Submit()
    {
        if (typed == correctCode)
        {
            GameAudio.KeypadCorrect();
            Close();
            if (door != null)
            {
                if (!door.TryGetComponent<HingedDoor>(out var hingedDoor))
                    hingedDoor = door.AddComponent<HingedDoor>();
                hingedDoor.Open();
            }
            var interact = FindAnyObjectByType<PlayerInteract>();
            if (interact != null) interact.ShowMessage("The lab door unlocked");
            enabled = false;   // keypad can't be used again
        }
        else
        {
            typed = "";
            GameAudio.KeypadWrong();
            status = "Wrong code";
            statusTimer = 1.5f;
        }
    }

    void OnDisable()
    {
        Close();
    }

    // temporary keypad screen, Isabelle can replace with real UI
    void OnGUI()
    {
        if (!IsOpen || PauseMenu.IsPaused) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 36, alignment = TextAnchor.MiddleCenter };
        GUI.Box(new Rect(Screen.width / 2 - 180, Screen.height / 2 - 90, 360, 160), "");

        string shown = string.Join(" ", typed.PadRight(correctCode.Length, '_').ToCharArray());
        GUI.Label(new Rect(0, Screen.height / 2 - 60, Screen.width, 50), shown, style);

        style.fontSize = 18;
        GUI.Label(new Rect(0, Screen.height / 2, Screen.width, 40),
            statusTimer > 0 ? status : "Type the code, Enter to try, E to leave", style);
    }
}
