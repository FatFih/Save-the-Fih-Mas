using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [SerializeField] private Inventory inventory;

    [Header("Layout")]
    [SerializeField] private Vector2 screenAnchor = new Vector2(1f, 0f);
    [SerializeField] private Vector2 offsetFromAnchor = new Vector2(-200f, 200f);
    [SerializeField] private float slotSize = 90f;
    [SerializeField] private float slotDistance = 100f;
    [SerializeField] private bool showNumbers = true;

    [Header("Colours")]
    [SerializeField] private Color fillColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private Color ringColor = new Color(1f, 1f, 1f, 0.5f);
    [SerializeField] private Color selectedRingColor = Color.white;
    [SerializeField] private Color selectedFillColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color selectedTextColor = Color.black;
    [SerializeField] private float selectedScale = 1.15f;

    [Header("Optional")]
    [SerializeField] private TMP_Text selectedNameText;

    private static readonly Vector2[] Directions = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

    private RectTransform[] slotRoots;
    private Image[] fills;
    private Image[] rings;
    private Image[] icons;
    private TMP_Text[] labels;
    private TMP_Text[] numbers;

    private void Awake()
    {
        if (inventory == null) inventory = FindAnyObjectByType<Inventory>();
        Build();
    }

    private void OnEnable()
    {
        if (inventory != null) inventory.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.Changed -= Refresh;
    }

    private void Build()
    {
        Sprite disc = MakeCircleSprite(128, 0f);
        Sprite ring = MakeCircleSprite(128, 0.07f);

        RectTransform root = new GameObject("InventorySlots", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        root.anchorMin = root.anchorMax = screenAnchor;
        root.anchoredPosition = offsetFromAnchor;
        root.sizeDelta = Vector2.zero;

        int count = Inventory.SlotCount;
        slotRoots = new RectTransform[count];
        fills = new Image[count];
        rings = new Image[count];
        icons = new Image[count];
        labels = new TMP_Text[count];
        numbers = new TMP_Text[count];

        for (int i = 0; i < count; i++)
        {
            RectTransform slot = new GameObject($"Slot{i + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
            slot.SetParent(root, false);
            slot.sizeDelta = Vector2.one * slotSize;
            slot.anchoredPosition = Directions[i] * slotDistance;
            slotRoots[i] = slot;

            fills[i] = CreateImage("Fill", slot, disc, 0f);
            icons[i] = CreateImage("Icon", slot, null, slotSize * 0.18f);
            icons[i].preserveAspect = true;
            rings[i] = CreateImage("Ring", slot, ring, 0f);

            labels[i] = CreateText("Label", slot, slotSize * 0.15f, 18f, Vector2.zero);

            if (showNumbers)
            {
                numbers[i] = CreateText("Number", slot, 0f, 16f, new Vector2(0f, slotSize * 0.33f));
                numbers[i].text = (i + 1).ToString();
            }
        }
    }

    private void Refresh()
    {
        if (slotRoots == null || inventory == null) return;

        for (int i = 0; i < slotRoots.Length; i++)
        {
            ItemPickup item = inventory.GetSlot(i);
            bool selected = i == inventory.SelectedIndex;

            rings[i].color = selected ? selectedRingColor : ringColor;
            fills[i].color = selected ? selectedFillColor : fillColor;

            Color text = selected ? selectedTextColor : textColor;
            labels[i].color = text;
            if (numbers[i] != null) numbers[i].color = new Color(text.r, text.g, text.b, 0.7f);
            slotRoots[i].localScale = Vector3.one * (selected ? selectedScale : 1f);

            bool hasIcon = item != null && item.Icon != null;
            icons[i].enabled = hasIcon;
            icons[i].sprite = hasIcon ? item.Icon : null;
            labels[i].text = item != null && !hasIcon ? item.ItemName : "";
        }

        if (selectedNameText != null)
            selectedNameText.text = inventory.SelectedItem != null ? inventory.SelectedItem.ItemName : "";
    }

    private static Image CreateImage(string name, RectTransform parent, Sprite sprite, float inset)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.one * inset;
        rt.offsetMax = -Vector2.one * inset;

        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text CreateText(string name, RectTransform parent, float inset, float fontSize, Vector2 offset)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.one * inset + offset;
        rt.offsetMax = -Vector2.one * inset + offset;

        TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 8f;
        text.fontSizeMax = fontSize;
        text.raycastTarget = false;
        text.text = "";
        return text;
    }

    private static Sprite MakeCircleSprite(int size, float ringThickness)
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
                if (ringThickness > 0f)
                    alpha = Mathf.Min(alpha, Mathf.Clamp01((d - (1f - ringThickness)) * radius));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
