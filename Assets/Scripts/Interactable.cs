using UnityEngine;

// Anything the player can look at and press E on (clues, keypad, key, elevator).
// The object needs a collider. Turn the script off to stop it being used.
public abstract class Interactable : MonoBehaviour
{
    ClueSequence sequence;

    public bool CanInteract => isActiveAndEnabled && (sequence == null || sequence.IsCurrent(this));
    public abstract string Prompt { get; }
    public abstract void Interact(PlayerInteract player);

    internal void SetSequence(ClueSequence owner) => sequence = owner;

    protected void CompletePickup()
    {
        if (sequence != null) sequence.Complete(this);
    }
}
