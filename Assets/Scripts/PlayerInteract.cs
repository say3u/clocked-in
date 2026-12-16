using UnityEngine;
using UnityEngine.InputSystem;

// Put on the Main Camera. Look at a clue, keypad, key or elevator and press E.
public class PlayerInteract : MonoBehaviour
{
    public float reach = 2.5f;       // how close you have to be
    public float messageTime = 4f;   // how long messages stay up

    // the door code, -1 means that digit hasn't been found yet
    public static int[] code = { -1, -1, -1, -1 };
    public static int cluesFound;
    public static bool hasKey;
    public static bool hasMaintenanceKey;

    Interactable target;
    string message;
    float messageTimer;

    void Start()
    {
        // reset when the scene restarts
        for (int i = 0; i < code.Length; i++) code[i] = -1;
        cluesFound = 0;
        hasKey = false;
        hasMaintenanceKey = false;
    }

    void Update()
    {
        if (messageTimer > 0) messageTimer -= Time.deltaTime;

        target = null;
        if (IntroCutscene.Active || PauseMenu.IsPaused || CaughtJumpscare.IsPlaying ||
            GameOverScreen.IsShown || ElevatorExit.IsDeparting || ElevatorExit.Escaped ||
            ClueReader.IsReading || ClueReader.ClosedFrame == Time.frameCount ||
            CodeLock.IsOpen || CodeLock.ClosedFrame == Time.frameCount)
        {
            InteractionPrompt.Hide();
            return;
        }

        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore))
        {
            var found = hit.collider.GetComponentInParent<Interactable>();
            if (found != null && found.CanInteract) target = found;
        }

        InteractionPrompt.Show(target != null ? target.Prompt : "");

        if (target != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            InteractionPrompt.Hide();
            target.Interact(this);
        }
    }

    public void ShowMessage(string text)
    {
        if (HintDialogue.Message(text, messageTime)) return;   // shown in the game's font when the hint UI is there
        message = text;
        messageTimer = messageTime;
    }

    void OnDisable() => InteractionPrompt.Hide();

    // Temporary feedback messages; interaction prompts use the handwritten HUD label.
    void OnGUI()
    {
        if (PauseMenu.IsPaused || ElevatorExit.IsDeparting || ElevatorExit.Escaped || ClueReader.IsReading) return;
        if (messageTimer > 0)
            GUI.Label(new Rect(Screen.width / 2 - 200, Screen.height - 120, 400, 60), message);
    }
}
