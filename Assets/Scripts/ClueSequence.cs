using UnityEngine;

// Assign the pickups in story order. Unlisted pickups, such as the test keycard, stay available.
[DefaultExecutionOrder(-100)]
public class ClueSequence : MonoBehaviour
{
    [SerializeField] Interactable[] pickups;

    public int CurrentIndex { get; private set; }
    public Interactable CurrentPickup => pickups != null && CurrentIndex < pickups.Length
        ? pickups[CurrentIndex] : null;

    void Awake()
    {
        CurrentIndex = 0;
        if (pickups == null) return;

        foreach (var pickup in pickups)
            if (pickup != null) pickup.SetSequence(this);
        RefreshOutlines();
    }

    public bool IsCurrent(Interactable pickup) => pickup != null && pickup == CurrentPickup;

    public void Complete(Interactable pickup)
    {
        if (!IsCurrent(pickup)) return;
        CurrentIndex++;
        RefreshOutlines();
    }

    void RefreshOutlines()
    {
        foreach (var pickup in pickups)
        {
            if (pickup == null) continue;
            var outline = pickup.transform.Find("White Outline");
            if (outline != null && outline.TryGetComponent<Renderer>(out var renderer))
                renderer.enabled = IsCurrent(pickup);
        }
    }
}
