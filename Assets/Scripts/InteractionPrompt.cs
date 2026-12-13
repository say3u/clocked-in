using TMPro;
using UnityEngine;

// Shows a line like "E: Examine" under the crosshair.
// The interaction script (coming with the clue system) calls Show() while the player looks at something usable.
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
        instance.label.text = text;
        instance.label.gameObject.SetActive(true);
    }

    public static void Hide()
    {
        if (instance == null) return;
        instance.label.gameObject.SetActive(false);
    }
}
