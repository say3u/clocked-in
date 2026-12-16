using UnityEngine;

// Put on any object the player can pick up as a clue. It needs a collider.
public class Clue : Interactable
{
    public string title = "Incident Report";
    [TextArea] public string message = "D0n't stay past midnight";
    public int codePosition = 0;   // 0 = first digit; -1 = story clue without a code digit
    public int digit = 0;          // the number hidden in the message
    public DocumentStyle documentStyle;
    [TextArea(3, 10)] public string annotation;

    public override string Prompt => "Press E to pick up";

    public override void Interact(PlayerInteract player)
    {
        if (!CanInteract || !ClueReader.Show(title, message, documentStyle, annotation)) return;
        NotesHotbar.Remember(title, message, documentStyle, annotation);
        GameAudio.PaperRustle();

        if (codePosition >= 0 && codePosition < PlayerInteract.code.Length)
            PlayerInteract.code[codePosition] = digit;
        else if (codePosition != -1)
            Debug.LogWarning(name + " has a codePosition outside 0 to " + (PlayerInteract.code.Length - 1));

        PlayerInteract.cluesFound++;
        MonsterFollow.ClueFound();   // it gets a little faster with every clue
        CompletePickup();
        Destroy(gameObject);
    }
}
