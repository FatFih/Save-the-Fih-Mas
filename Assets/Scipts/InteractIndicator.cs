using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class InteractIndicator : MonoBehaviour
{
    [SerializeField] private ItemInteractor interactor;
    [SerializeField] private bool showForOtherInteractables = true;

    [Header("Look")]
    [SerializeField] private Sprite itemSprite;
    [SerializeField] private Sprite otherSprite;
    [SerializeField, Range(0.02f, 0.5f)] private float ringThickness = 0.12f;

    [Header("Animation")]
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.2f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.9f;
    [SerializeField] private float pulseSpeed = 3f;
    [SerializeField, Range(0f, 0.5f)] private float pulseScale = 0.1f;
    [SerializeField] private float fadeSpeed = 6f;

    private Image image;
    private Color baseColor;
    private Vector3 baseScale;
    private float visibility;

    private void Awake()
    {
        image = GetComponent<Image>();
        image.raycastTarget = false;
        if (interactor == null) interactor = FindAnyObjectByType<ItemInteractor>();
        if (itemSprite == null) itemSprite = MakeCircleSprite(128, 0f);
        if (otherSprite == null) otherSprite = MakeCircleSprite(128, ringThickness);
        image.sprite = itemSprite;

        baseColor = image.color;
        baseScale = transform.localScale;
        ApplyAlpha(0f);
    }

    private void Update()
    {
        IInteractable target = interactor != null ? interactor.Target : null;
        bool isItem = target is ItemPickup;
        bool show = target != null && !string.IsNullOrEmpty(interactor.Prompt) && (isItem || showForOtherInteractables);

        if (show) image.sprite = isItem ? itemSprite : otherSprite;

        visibility = Mathf.MoveTowards(visibility, show ? 1f : 0f, Time.unscaledDeltaTime * fadeSpeed);

        float pulse = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
        ApplyAlpha(Mathf.Lerp(minAlpha, maxAlpha, pulse) * visibility);
        transform.localScale = baseScale * (1f + pulse * pulseScale);
    }

    private void ApplyAlpha(float alpha)
    {
        image.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
    }

    private static Sprite MakeCircleSprite(int size, float thickness)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float radius = size * 0.5f;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius)) / radius;
                float alpha = Mathf.Clamp01((1f - d) * radius);
                if (thickness > 0f)
                    alpha = Mathf.Min(alpha, Mathf.Clamp01((d - (1f - thickness)) * radius));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
