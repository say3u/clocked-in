using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Put one in a scene. Every button in that scene (menus, pause, game over, notes)
// gets a soft tick when you hover or select it and a click when you press it.
public class MenuClickSounds : MonoBehaviour
{
    public AudioClip click;
    public AudioClip hover;
    public AudioMixerGroup output;   // the SFX group, so the volume slider works
    [Range(0f, 1f)] public float clickVolume = 0.6f;
    [Range(0f, 1f)] public float hoverVolume = 0.25f;

    static MenuClickSounds current;
    static AudioSource player;   // survives scene loads, so the Start Game click isn't cut off

    void Awake()
    {
        current = this;
        if (player == null)
        {
            var go = new GameObject("Menu Click Sounds");
            DontDestroyOnLoad(go);
            player = go.AddComponent<AudioSource>();
            player.playOnAwake = false;
            player.spatialBlend = 0f;
            player.ignoreListenerPause = true;   // still clicks while a note or the pause menu has the game paused
        }
        player.outputAudioMixerGroup = output;
    }

    void Start()
    {
        foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            if (button.gameObject.scene == gameObject.scene && button.GetComponent<ButtonSound>() == null)
                button.gameObject.AddComponent<ButtonSound>();
    }

    void OnDestroy() { if (current == this) current = null; }

    static void Play(bool isClick)
    {
        if (current == null || player == null) return;
        var clip = isClick ? current.click : current.hover;
        if (clip == null) return;
        player.pitch = Random.Range(0.96f, 1.04f);
        player.PlayOneShot(clip, isClick ? current.clickVolume : current.hoverVolume);
    }

    // hover with the mouse or move to it with the keyboard
    class ButtonSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        Button button;
        float lastHover;

        void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(() => Play(true));
        }

        public void OnPointerEnter(PointerEventData e) => Hover();
        public void OnSelect(BaseEventData e) => Hover();

        void Hover()
        {
            if (!button.interactable || Time.unscaledTime - lastHover < 0.08f) return;
            lastHover = Time.unscaledTime;
            Play(false);
        }
    }
}
