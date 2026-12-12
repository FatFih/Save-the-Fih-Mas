using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }
    public static bool IsOpen => Instance != null && (Instance.open || Instance.closedFrame == Time.frameCount);

    [Header("Layout")]
    [SerializeField, Range(0.2f, 1f)] private float widthPercent = 0.6f;
    [SerializeField] private float bottomMargin = 60f;
    [SerializeField] private float padding = 24f;
    [SerializeField] private float spacing = 8f;
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.55f);

    [Header("Text")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private float nameSize = 30f;
    [SerializeField] private float textSize = 24f;
    [SerializeField] private Color nameColor = new Color(1f, 0.85f, 0.5f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private TextAlignmentOptions textAlignment = TextAlignmentOptions.TopLeft;
    [SerializeField] private string nameSuffix = ":";
    [SerializeField] private string continueHint = "[E]";

    [Header("Typing")]
    [SerializeField] private float charactersPerSecond = 30f;
    [SerializeField] private float punctuationPause = 0.25f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private int blipEveryNCharacters = 2;

    [Header("Player")]
    [SerializeField] private bool freezePlayer = true;
    [SerializeField] private DoomPlayerController player;
    [SerializeField] private Inventory inventory;

    private GameObject panel;
    private TMP_Text nameText;
    private TMP_Text bodyText;
    private TMP_Text hintText;

    private bool open;
    private int openedFrame = -1;
    private int closedFrame = -1;
    private string[] lines;
    private int lineIndex;
    private bool typing;
    private int visible;
    private int total;
    private float timer;
    private float cps;
    private AudioClip blip;
    private Action onFinished;

    private void Awake()
    {
        Instance = this;
        if (player == null) player = FindAnyObjectByType<DoomPlayerController>();
        if (inventory == null) inventory = FindAnyObjectByType<Inventory>();
        Build();
        panel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Show(string characterName, string[] dialogueLines, float speedOverride, AudioClip voiceBlip, Action finished)
    {
        lines = dialogueLines;
        lineIndex = 0;
        cps = speedOverride > 0f ? speedOverride : charactersPerSecond;
        blip = voiceBlip;
        onFinished = finished;

        nameText.text = characterName + nameSuffix;
        panel.SetActive(true);
        open = true;
        openedFrame = Time.frameCount;
        SetPlayerFrozen(true);
        StartLine();
    }

    private void Update()
    {
        if (!open || PauseMenu.IsPaused) return;

        if (freezePlayer && player != null) player.canMove = false;

        if (typing) Type();

        hintText.alpha = typing ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);

        if (Time.frameCount == openedFrame) return;
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        if (typing) FinishLine();
        else NextLine();
    }

    private void StartLine()
    {
        bodyText.text = lines[lineIndex];
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        total = bodyText.textInfo.characterCount;
        visible = 0;
        timer = 0f;
        typing = total > 0;
    }

    private void Type()
    {
        timer -= Time.deltaTime;
        while (timer <= 0f && typing)
        {
            visible++;
            bodyText.maxVisibleCharacters = visible;

            if (visible >= total)
            {
                typing = false;
                break;
            }

            char c = bodyText.textInfo.characterInfo[visible - 1].character;
            timer += 1f / Mathf.Max(1f, cps);
            if (c == '.' || c == '!' || c == '?' || c == ',' || c == ';' || c == ':') timer += punctuationPause;

            if (blip != null && audioSource != null && !char.IsWhiteSpace(c) && visible % Mathf.Max(1, blipEveryNCharacters) == 0)
                audioSource.PlayOneShot(blip);
        }
    }

    private void FinishLine()
    {
        typing = false;
        visible = total;
        bodyText.maxVisibleCharacters = int.MaxValue;
    }

    private void NextLine()
    {
        lineIndex++;
        if (lineIndex < lines.Length) StartLine();
        else Close();
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        typing = false;
        closedFrame = Time.frameCount;
        panel.SetActive(false);
        SetPlayerFrozen(false);

        Action callback = onFinished;
        onFinished = null;
        callback?.Invoke();
    }

    private void SetPlayerFrozen(bool frozen)
    {
        if (!freezePlayer) return;
        if (player != null) player.canMove = !frozen;
        if (inventory != null) inventory.enabled = !frozen;
    }

    private void Build()
    {
        RectTransform rect = new GameObject("DialoguePanel", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(0.5f - widthPercent * 0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f + widthPercent * 0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, bottomMargin);
        rect.sizeDelta = Vector2.zero;
        panel = rect.gameObject;

        Image background = panel.AddComponent<Image>();
        background.color = backgroundColor;
        background.raycastTarget = false;

        VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
        int pad = Mathf.RoundToInt(padding);
        layout.padding = new RectOffset(pad, pad, pad, pad);
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = panel.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        nameText = MakeText("Name", nameSize, nameColor, TextAlignmentOptions.Center, FontStyles.Bold);
        bodyText = MakeText("Text", textSize, textColor, textAlignment, FontStyles.Normal);
        hintText = MakeText("Hint", textSize * 0.75f, textColor, TextAlignmentOptions.Right, FontStyles.Normal);
        hintText.text = continueHint;
    }

    private TMP_Text MakeText(string objectName, float size, Color color, TextAlignmentOptions alignment, FontStyles style)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(panel.transform, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }
}
