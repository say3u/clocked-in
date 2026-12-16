using TMPro;
using UnityEngine;

// Shows the current interaction under the crosshair using the HUD's font and layout.
public class InteractionPrompt : MonoBehaviour
{
    [SerializeField] TMP_Text label;

    static InteractionPrompt instance;

    void Awake()
    {
        instance = this;
        label.gameObject.SetActive(false);
    }

    public static void Show(string text)
    {
        if (instance == null) return;
        if (string.IsNullOrEmpty(text)) { Hide(); return; }
        if (instance.label.text != text) instance.label.text = text;
        if (!instance.label.gameObject.activeSelf) instance.label.gameObject.SetActive(true);
    }

    public static void Hide()
    {
        if (instance == null) return;
        if (instance.label.gameObject.activeSelf) instance.label.gameObject.SetActive(false);
    }
}
