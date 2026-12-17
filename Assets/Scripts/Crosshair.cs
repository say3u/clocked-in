using UnityEngine;
using UnityEngine.UI;

// Put on the crosshair Image. A small soft dot that opens into a thin ring
// when you look at something you can use (whenever the interaction prompt shows).
[RequireComponent(typeof(Image))]
public class Crosshair : MonoBehaviour
{
    public float dotSize = 5f;
    public float ringSize = 22f;
    public Color idleColor = new Color(1f, 1f, 1f, 0.5f);
    public Color useColor = new Color(0.95f, 0.77f, 0.42f, 0.9f);   // same gold as the key hints
    public float speed = 14f;

    Image image;
    Sprite dot, ring;
    float open;   // 0 = dot, 1 = ring

    void Awake()
    {
        image = GetComponent<Image>();
        image.raycastTarget = false;
        dot = MakeSprite(64, 0f);
        ring = MakeSprite(64, 0.78f);
        image.sprite = dot;
    }

    void Update()
    {
        float target = InteractionPrompt.Showing ? 1f : 0f;
        open = Mathf.MoveTowards(open, target, speed * Time.unscaledDeltaTime);
        float t = open * open * (3f - 2f * open);

        image.sprite = t > 0.35f ? ring : dot;
        float size = Mathf.Lerp(dotSize, ringSize, t);
        image.rectTransform.sizeDelta = new Vector2(size, size);
        image.color = Color.Lerp(idleColor, useColor, t);
    }

    // round antialiased dot, or a ring when hole > 0 (hole = inner radius / outer radius)
    static Sprite MakeSprite(int size, float hole)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float r = size / 2f, edge = 1.5f;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01((r - 1f - d) / edge);
                if (hole > 0f) a *= Mathf.Clamp01((d - r * hole) / edge);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
