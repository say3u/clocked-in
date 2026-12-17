using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public class MaintenanceLockedDoor : Interactable
{
    [SerializeField] Transform hinge;
    [SerializeField] NavMeshObstacle navigationBlocker;
    [SerializeField] NavMeshLink accessLink;
    [SerializeField] float openAngle = 90f;
    [SerializeField, Min(.1f)] float openingSeconds = .7f;

    public bool IsOpen { get; private set; }
    public bool IsOpening { get; private set; }

    Quaternion closedRotation;
    bool restoreAccessLink;

    public override string Prompt => IsOpening ? "Opening office door..." :
        PlayerInteract.hasMaintenanceKey ? "Press E to unlock the manager's office" : "Press E to check the locked door";

    void Awake()
    {
        closedRotation = hinge.localRotation;
        if (accessLink != null)
        {
            restoreAccessLink = accessLink.enabled;
            accessLink.enabled = false;
        }
    }

    public override void Interact(PlayerInteract player)
    {
        if (IsOpen || IsOpening || ClueReader.IsReading || PauseMenu.IsPaused ||
            GameOverScreen.IsShown || ElevatorExit.Escaped) return;

        if (!PlayerInteract.hasMaintenanceKey)
        {
            bool reachedStorage = FindAnyObjectByType<ClueSequence>()?.CurrentPickup is MaintenanceMasterKey;
            player.ShowMessage(reachedStorage
                ? "Locked. The maintenance master key is in storage."
                : "Locked. I'll need a key to open this.");
            return;
        }

        player.ShowMessage("Manager's office unlocked.");
        StartCoroutine(OpenDoor());
    }

    IEnumerator OpenDoor()
    {
        IsOpening = true;
        Quaternion target = closedRotation * Quaternion.Euler(0, openAngle, 0);
        float duration = Mathf.Max(.1f, openingSeconds);
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            hinge.localRotation = Quaternion.Slerp(closedRotation, target, Mathf.SmoothStep(0, 1, elapsed / duration));
            yield return null;
        }
        hinge.localRotation = target;
        IsOpen = true;
        IsOpening = false;
        if (navigationBlocker != null) navigationBlocker.enabled = false;
        if (accessLink != null) accessLink.enabled = restoreAccessLink;
        enabled = false;
    }
}
