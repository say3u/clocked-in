using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Put on the elevator buttons (they need a collider).
// The lobby release keycard authorizes the escape.
public class ElevatorExit : Interactable
{
    public string mainMenuScene = "MainMenu";

    [Header("Elevator Doors")]
    [SerializeField] Transform[] doorPanels;
    [SerializeField] Vector3[] openingOffsets;
    [SerializeField, Min(0.1f)] float openingDuration = 1.6f;
    [SerializeField] BoxCollider boardingArea;

    [Header("Departure")]
    [SerializeField, Min(0f)] float departureDelay = 2f;
    [SerializeField, Min(0.1f)] float fadeDuration = 1f;
    [SerializeField] CanvasGroup endingOverlay;
    [SerializeField] GameObject winPanel;

    public static bool Escaped { get; private set; }
    public static bool IsDeparting { get; private set; }
    public bool DoorsOpen { get; private set; }

    Vector3[] closedPositions;
    CharacterController playerController;
    bool opening;

    public override string Prompt => DoorsOpen ? "Elevator ready - step inside" :
        opening ? "Elevator doors opening..." : "Press E to call the elevator";

    void Start()
    {
        Escaped = false;   // reset when the scene restarts
        IsDeparting = false;
        DoorsOpen = false;
        opening = false;
        if (endingOverlay != null) endingOverlay.alpha = 0f;
        if (winPanel != null) winPanel.SetActive(false);
        playerController = FindAnyObjectByType<CharacterController>();
        if (doorPanels == null) return;

        closedPositions = new Vector3[doorPanels.Length];
        for (int i = 0; i < doorPanels.Length; i++)
            if (doorPanels[i] != null) closedPositions[i] = doorPanels[i].localPosition;
    }

    public override void Interact(PlayerInteract player)
    {
        if (opening || DoorsOpen || IsDeparting || Escaped || PauseMenu.IsPaused || ClueReader.IsReading ||
            GameOverScreen.IsShown || Time.timeScale <= 0f) return;

        if (!PlayerInteract.hasKey)
        {
            player.ShowMessage("The elevator is locked. It needs the lobby release keycard.");
            return;
        }

        if (!HasDoorSetup())
        {
            player.ShowMessage("The elevator is out of service.");
            return;
        }

        GameAudio.ElevatorDing();
        StartCoroutine(OpenDoors());
    }

    bool HasDoorSetup()
    {
        if (doorPanels == null || doorPanels.Length == 0 || openingOffsets == null ||
            openingOffsets.Length != doorPanels.Length || closedPositions == null ||
            !boardingArea || !boardingArea.enabled || !boardingArea.gameObject.activeInHierarchy ||
            !endingOverlay || !winPanel) return false;

        foreach (var panel in doorPanels)
            if (panel == null) return false;
        return true;
    }

    IEnumerator OpenDoors()
    {
        opening = true;
        float elapsed = 0f;
        float duration = Mathf.Max(.1f, openingDuration);
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            for (int i = 0; i < doorPanels.Length; i++)
                doorPanels[i].localPosition = closedPositions[i] + openingOffsets[i] * progress;
        }

        DoorsOpen = true;
        opening = false;
    }

    bool PlayerIsInside()
    {
        if (!playerController || !playerController.enabled || !boardingArea) return false;
        Vector3 playerCenter = playerController.transform.TransformPoint(playerController.center);
        Vector3 local = boardingArea.transform.InverseTransformPoint(playerCenter) - boardingArea.center;
        Vector3 half = boardingArea.size * .5f;
        return Mathf.Abs(local.x) < half.x && Mathf.Abs(local.y) < half.y && Mathf.Abs(local.z) < half.z;
    }

    void BeginDeparture()
    {
        IsDeparting = true;
        DoorsOpen = false;
        Time.timeScale = 0f;   // keep the player safe while the departure plays

        var flashlight = FindAnyObjectByType<Flashlight>();
        if (flashlight != null) flashlight.enabled = false;
        StartCoroutine(Depart());
    }

    IEnumerator Depart()
    {
        float elapsed = 0f;
        float duration = Mathf.Max(.1f, openingDuration);
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            for (int i = 0; i < doorPanels.Length; i++)
                doorPanels[i].localPosition = closedPositions[i] + openingOffsets[i] * (1f - progress);
        }

        yield return new WaitForSecondsRealtime(Mathf.Max(0f, departureDelay));

        elapsed = 0f;
        duration = Mathf.Max(.1f, fadeDuration);
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            endingOverlay.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        endingOverlay.alpha = 1f;
        winPanel.SetActive(true);
        Escaped = true;
        IsDeparting = false;
        var movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null) movement.enabled = false;
    }

    void Update()
    {
        if (!Escaped && !IsDeparting && DoorsOpen && PlayerInteract.hasKey && !PauseMenu.IsPaused &&
            !ClueReader.IsReading && !GameOverScreen.IsShown && Time.timeScale > 0f && PlayerIsInside())
            BeginDeparture();

        var kb = Keyboard.current;
        if (!Escaped || kb == null) return;

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }
    }

}
