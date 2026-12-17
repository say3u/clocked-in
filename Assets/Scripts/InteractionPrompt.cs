using TMPro;
using UnityEngine;

// Shows the current interaction under the crosshair using the HUD's font and layout.
public class InteractionPrompt : MonoBehaviour
{
    [SerializeField] TMP_Text label;

    static InteractionPrompt instance;

    public static bool Showing => instance != null && instance.label.gameObject.activeSelf;   // the crosshair opens up while this is true

    void Awake()
    {
        instance = this;
        label.gameObject.SetActive(false);
    }

    public static void Show(string text)
    {
        if (instance == null) return;
        if (string.IsNullOrEmpty(text)) { Hide(); return; }
        // "E: Examine" -> key chip + action, same style as the other hints
        if (text.Length > 2 && text[1] == ':') text = HintDialogue.Key(text.Substring(0, 1)) + text.Substring(2).Trim();
        if (instance.label.text != text) instance.label.text = text;
        if (!instance.label.gameObject.activeSelf) instance.label.gameObject.SetActive(true);
    }

    public static void Hide()
    {
        if (instance == null) return;
        if (instance.label.gameObject.activeSelf) instance.label.gameObject.SetActive(false);
    }
}
