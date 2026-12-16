using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Put on the elevator buttons (they need a collider).
// With the emergency key you escape and win, without it nothing happens.
public class ElevatorExit : Interactable
{
    public string mainMenuScene = "MainMenu";

    public static bool Escaped { get; private set; }

    public override string Prompt => "Press E to call the elevator";

    void Start()
    {
        Escaped = false;   // reset when the scene restarts
    }

    public override void Interact(PlayerInteract player)
    {
        if (!PlayerInteract.hasKey)
        {
            player.ShowMessage("The elevator is locked. It needs a key.");
            return;
        }

        Escaped = true;
        GameAudio.ElevatorDing();
        Time.timeScale = 0f;   // freezes the monster too

        var movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null) movement.enabled = false;
        var flashlight = FindAnyObjectByType<Flashlight>();
        if (flashlight != null) flashlight.enabled = false;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (!Escaped || kb == null) return;

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }
    }

    // temporary win screen, Isabelle can replace with real UI
    void OnGUI()
    {
        if (!Escaped) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 36, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, Screen.height / 2 - 60, Screen.width, 50), "YOU ESCAPED", style);
        style.fontSize = 20;
        GUI.Label(new Rect(0, Screen.height / 2, Screen.width, 40), "Press Enter for the main menu", style);
    }
}
