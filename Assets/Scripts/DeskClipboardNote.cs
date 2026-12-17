using UnityEngine;

// A lead to the first clue, kept separate from the seven story pickups.
public class DeskClipboardNote : Interactable
{
    [TextArea(3, 6)] public string message =
        "Left you a note in the break room.\n\nPlease read it before you leave tonight.";
    [SerializeField] Renderer outline;

    public bool HasBeenRead { get; private set; }
    public override string Prompt => "E: Read note";

    ClueSequence clueSequence;

    void Start() => clueSequence = FindAnyObjectByType<ClueSequence>();

    void LateUpdate()
    {
        if (outline != null)
            outline.enabled = !HasBeenRead && (clueSequence == null || clueSequence.CurrentIndex == 0);
    }

    public override void Interact(PlayerInteract player)
    {
        if (!CanInteract || IntroCutscene.Active ||
            !ClueReader.Show("A note for you", message, DocumentStyle.Handwritten)) return;

        HasBeenRead = true;
        if (outline != null) outline.enabled = false;
        GameAudio.PaperRustle();
    }
}
