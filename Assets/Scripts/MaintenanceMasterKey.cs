using UnityEngine;

public class MaintenanceMasterKey : Interactable
{
    [TextArea(4, 12)] public string message = "<b>KEY TYPE</b>\nMaintenance master\n\n<b>AUTHORIZED ACCESS</b>\nManager's office";
    [TextArea(3, 10)] public string annotation =
        "If the office is locked, use this key.\n\n" +
        "The Night Program files and lab access instructions are kept with the manager's participant records.";

    public override string Prompt => "Press E to take the master key";

    public override void Interact(PlayerInteract player)
    {
        if (!CanInteract || PlayerInteract.hasMaintenanceKey || !ClueReader.Show("Maintenance Master Key", message, DocumentStyle.MaintenanceTag, annotation)) return;
        NotesHotbar.Remember("Maintenance Master Key", message, DocumentStyle.MaintenanceTag, annotation);

        PlayerInteract.hasMaintenanceKey = true;
        GameAudio.ItemPickup();
        PlayerInteract.cluesFound++;
        CompletePickup();
        Destroy(gameObject);
    }
}
