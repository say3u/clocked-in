using UnityEngine;

public class MaintenanceMasterKey : Interactable
{
    [TextArea(4, 12)] public string message =
        "Tag: MAINTENANCE MASTER\nAccess: Manager's office\n\n[Attached note]\n" +
        "If the office is locked, use this key.\n\n" +
        "The Night Program files and lab access instructions are kept with the manager's participant records.";

    public override string Prompt => "Press E to take the master key";

    public override void Interact(PlayerInteract player)
    {
        if (!CanInteract || PlayerInteract.hasMaintenanceKey || !ClueReader.Show("Maintenance Master Key", message)) return;

        PlayerInteract.hasMaintenanceKey = true;
        GameAudio.KeyPickup();
        PlayerInteract.cluesFound++;
        CompletePickup();
        Destroy(gameObject);
    }
}
