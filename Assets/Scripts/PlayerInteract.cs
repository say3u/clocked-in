using UnityEngine;
using UnityEngine.InputSystem;

// Put on the Main Camera. Look at a clue and press E to pick it up.
public class PlayerInteract : MonoBehaviour
{
    public float reach = 2.5f;       // how close you have to be
    public float messageTime = 4f;   // how long the clue text stays up

    // the door code, -1 means that digit hasn't been found yet
    public static int[] code = { -1, -1, -1, -1 };
    public static int cluesFound;

    Clue lookingAt;
    string message;
    float messageTimer;

    void Start()
    {
        // reset when the scene restarts
        for (int i = 0; i < code.Length; i++) code[i] = -1;
        cluesFound = 0;
    }

    void Update()
    {
        lookingAt = null;
        if (PauseMenu.IsPaused || GameOverScreen.IsShown) return;

        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore))
            lookingAt = hit.collider.GetComponentInParent<Clue>();

        if (lookingAt != null && Keyboard.current.eKey.wasPressedThisFrame)
            PickUp(lookingAt);

        if (messageTimer > 0) messageTimer -= Time.deltaTime;
    }

    void PickUp(Clue clue)
    {
        if (clue.codePosition >= 0 && clue.codePosition < code.Length)
            code[clue.codePosition] = clue.digit;
        else
            Debug.LogWarning(clue.name + " has a codePosition outside 0 to " + (code.Length - 1));

        cluesFound++;
        message = clue.message;
        messageTimer = messageTime;
        Destroy(clue.gameObject);
    }

    // temporary text, Isabelle can replace with real UI
    void OnGUI()
    {
        if (PauseMenu.IsPaused) return;
        if (lookingAt != null)
            GUI.Label(new Rect(Screen.width / 2 - 60, Screen.height / 2 + 20, 200, 30), "Press E to pick up");
        if (messageTimer > 0)
            GUI.Label(new Rect(Screen.width / 2 - 200, Screen.height - 120, 400, 60), message);
    }
}
