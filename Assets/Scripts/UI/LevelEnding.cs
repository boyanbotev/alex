using System;
using System.Collections.Generic;
using System.Text;
using Ink.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Story screen layout: title on top, footer of buttons pinned to the bottom, and the paged text filling
// whatever height is left. The footer reserves room for the passage's choices before pagination, so
// choices can never be pushed below the screen edge.
public sealed class LevelEnding : MonoBehaviour
{
    private const float RowHeight = 56;
    private const float MinRowHeight = 36;
    private const float RowSpacing = 12;
    private const float MaxFooterShare = 0.5f;
    private const float NavigationHeight = 40;

    private Story story;
    private TextMeshProUGUI text;
    private RectTransform area;
    private RectTransform footer;
    private LayoutElement footerSize;
    private Action onComplete;
    private Action addFinalButtons;
    private int finalRows;
    private float rowHeight = RowHeight;
    private Vector2 measuredSize;
    private GameObject panel;
    private TextMeshProUGUI pageNumber;
    private TextMeshProUGUI titleLabel;
    private RectTransform pageNavigation;
    private Button previousButton;
    private Button nextButton;
    private RectTransform tooltip;
    private TextMeshProUGUI tooltipText;
    private TMP_FontAsset readingFont;
    private bool reading;
    private readonly List<GameObject> buttons = new();

    // Story effects are written to a staged copy and only reach the save when the player moves on,
    // so returning to the main menu and replaying the level starts from the previous campaign state.
    private CampaignState stagedCampaign;

    public void Show(TextAsset json, IReadOnlyDictionary<Faction, float> factionScores)
    {
        stagedCampaign = SaveManager.Campaign.Stage();
        BuildPanel("Level completed");
        text.richText = false;
        var summary = new StringBuilder();
        foreach (var score in factionScores)
            summary.AppendLine($"{score.Key.name}: {score.Value:P0}");
        text.text = summary.ToString().TrimEnd();
        ShowPassage(() => AddButton("Continue", () => ShowStory(json, null, null), primary: true), 1);
    }

    public void ShowPrelude(TextAsset json, Action beginLevel)
    {
        ShowStory(json, "Prelude", beginLevel);
    }

    private void ShowStory(TextAsset json, string title, Action completion)
    {
        onComplete = completion;
        reading = true;
        BuildPanel(title ?? "Placeholder title");
        try
        {
            if (json == null) throw new InvalidOperationException("Assign an exported Ink JSON to the story.");
            story = new Story(json.text);
            story.onError += (message, type) =>
            {
                if (type == Ink.ErrorType.Warning) Debug.LogWarning(message);
                else throw new InvalidOperationException(message);
            };
            if (stagedCampaign != null) CampaignInkBindings.Bind(story, stagedCampaign);
            string tagged = TitleTag(story.globalTags);
            if (tagged != null && titleLabel != null)
            {
                titleLabel.text = tagged;
                panel.name = tagged;
            }
            ContinueStory();
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not play the Ink story: {exception.Message}");
            text.text = "The story could not be loaded. Check the Unity Console for details.";
            ShowPassage(AddEndButtons, 1);
        }
    }

    private void ContinueStory()
    {
        try
        {
            var output = new StringBuilder();
            while (story.canContinue) output.Append(story.Continue());
            text.text = output.ToString().Trim();
            var choices = story.currentChoices;
            if (choices.Count == 0) ShowPassage(AddEndButtons, 1);
            else ShowPassage(() =>
            {
                foreach (Choice choice in choices)
                {
                    int index = choice.index;
                    string lockReason = ChoiceRequirements.LockReason(choice.tags, Stat, ChoiceLockMessages.Shared);
                    if (lockReason != null)
                    {
                        AddLockedChoice(choice.text, lockReason);
                        continue;
                    }
                    AddButton(choice.text, () =>
                    {
                        story.ChooseChoiceIndex(index);
                        ContinueStory();
                    });
                }
            }, choices.Count);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Ink story error: {exception.Message}");
            text.text = "The story could not be read. Check the Unity Console for details.";
            ShowPassage(AddEndButtons, 1);
        }
    }

    // finalRows: how many button rows the last page needs (one per choice, or one for a single row of buttons).
    private void ShowPassage(Action addButtons, int rows)
    {
        addFinalButtons = addButtons;
        finalRows = Mathf.Max(1, rows);
        text.pageToDisplay = 1;
        Paginate();
        ShowPage();
    }

    // Reserve footer space for the busiest page, then let TMP paginate the text into the remaining height.
    private void Paginate()
    {
        Canvas.ForceUpdateCanvases();
        ReserveFooter(finalRows);
        text.pageToDisplay = Mathf.Clamp(text.pageToDisplay, 1, PageCount());
        measuredSize = area.rect.size;
    }

    private void ReserveFooter(int rows)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(area);
        float available = area.rect.height * MaxFooterShare - RowSpacing * (rows - 1);
        rowHeight = Mathf.Clamp(available / rows, MinRowHeight, RowHeight);
        footerSize.minHeight = footerSize.preferredHeight = rows * rowHeight + (rows - 1) * RowSpacing;
        LayoutRebuilder.ForceRebuildLayoutImmediate(area);
    }

    private int PageCount()
    {
        text.ForceMeshUpdate();
        return Mathf.Max(1, text.textInfo.pageCount);
    }

    private void Update()
    {
        // Re-flow the text when the reading area changes size (window resize, canvas scaler settling).
        if (panel == null || addFinalButtons == null) return;
        if ((area.rect.size - measuredSize).sqrMagnitude < 1f) return;
        Paginate();
        ShowPage();
    }

    private void ClearButtons()
    {
        foreach (GameObject button in buttons)
        {
            button.SetActive(false);
            Destroy(button);
        }
        buttons.Clear();
    }

    private void ShowPage()
    {
        ClearButtons();
        HideTooltip();
        int pages = PageCount();
        int page = text.pageToDisplay;
        pageNumber.text = pages > 1 ? $"{page} / {pages}" : "";
        SetNavigationVisible(previousButton, pages > 1 && page > 1);
        SetNavigationVisible(nextButton, page < pages);
        // Choices only appear once the whole passage has been read; their space is reserved on every page.
        if (page >= pages) addFinalButtons?.Invoke();
    }

    // Hidden navigation keeps its slot so the page number stays centred.
    private static void SetNavigationVisible(Button button, bool visible)
    {
        CanvasGroup group = button.GetComponent<CanvasGroup>();
        group.alpha = visible ? 1 : 0;
        group.interactable = group.blocksRaycasts = visible;
    }

    private RectTransform Row()
    {
        RectTransform row = Rect("Navigation", footer);
        LayoutElement size = row.gameObject.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = rowHeight;
        size.flexibleHeight = 0;
        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 24;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        buttons.Add(row.gameObject);
        return row;
    }

    private void AddEndButtons()
    {
        RectTransform row = Row();
        if (onComplete != null)
            AddButton("Begin level 1", () => onComplete(), row, true);
        else if (GameManager.Instance.HasNextLevel)
            AddButton(GameManager.Instance.HasInterlude ? "Continue" : "Next level",
                () =>
                {
                    if (stagedCampaign != null) SaveManager.Campaign.ApplyStoryEffects(stagedCampaign);
                    GameManager.Instance.LoadNextLevel();
                }, row, true);
        AddButton("Main menu", () => SceneManager.LoadScene("Main Menu"), row);
    }

    private void BuildPanel(string heading)
    {
        if (panel != null)
        {
            panel.SetActive(false);
            Destroy(panel);
        }
        buttons.Clear();
        addFinalButtons = null;
        var root = new GameObject(heading ?? "Ending story", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        panel = root;
        root.transform.SetParent(transform, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform background = Rect("Background", root.transform);
        Stretch(background, Vector2.zero, Vector2.zero);
        background.gameObject.AddComponent<Image>();
        UIStyleBinding.Bind(background, UIStyleBinding.Role.Background);
        background.gameObject.AddComponent<UIInputBlocker>();

        area = Rect("Reading area", background);
        Stretch(area, new Vector2(24, 40), new Vector2(-24, -40));
        area.anchorMin = new Vector2(0.14f, 0);
        area.anchorMax = new Vector2(0.86f, 1);
        VerticalLayoutGroup layout = area.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 20;
        layout.padding = new RectOffset(12, 12, 12, 12);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        titleLabel = null;
        if (!string.IsNullOrEmpty(heading))
        {
            titleLabel = Label("Title", area, 44);
            titleLabel.text = heading;
            titleLabel.alignment = TextAlignmentOptions.Center;
        }
        text = Label("Story", area, 32);
        text.richText = true;
        text.lineSpacing = 10;
        text.paragraphSpacing = 22;
        text.overflowMode = TextOverflowModes.Page;
        // Zero preferred height so the text only takes the space left after the title and footer.
        LayoutElement textSize = text.gameObject.AddComponent<LayoutElement>();
        textSize.minHeight = 0;
        textSize.preferredHeight = 0;
        textSize.flexibleHeight = 1;

        // "Previous   2 / 3   Next": always laid out at a fixed height so showing it never reflows the text.
        pageNavigation = Rect("Page navigation", area);
        LayoutElement navigationSize = pageNavigation.gameObject.AddComponent<LayoutElement>();
        navigationSize.minHeight = navigationSize.preferredHeight = NavigationHeight;
        navigationSize.flexibleHeight = 0;
        HorizontalLayoutGroup navigationLayout = pageNavigation.gameObject.AddComponent<HorizontalLayoutGroup>();
        navigationLayout.spacing = 16;
        navigationLayout.childControlWidth = navigationLayout.childControlHeight = true;
        navigationLayout.childForceExpandWidth = false;
        navigationLayout.childForceExpandHeight = true;
        previousButton = AddButton("Previous", () => { text.pageToDisplay--; ShowPage(); }, pageNavigation);
        pageNumber = Label("Page number", pageNavigation, 20);
        UIStyleBinding.Bind(pageNumber, UIStyleBinding.Role.MutedText);
        pageNumber.alignment = TextAlignmentOptions.Center;
        pageNumber.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        nextButton = AddButton("Next", () => { text.pageToDisplay++; ShowPage(); }, pageNavigation);
        foreach (Button navigation in new[] { previousButton, nextButton })
        {
            LayoutElement size = navigation.GetComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = NavigationHeight;
            size.minWidth = size.preferredWidth = 150;
            size.flexibleWidth = 0;
            navigation.gameObject.AddComponent<CanvasGroup>();
        }

        footer = Rect("Choices", area);
        footerSize = footer.gameObject.AddComponent<LayoutElement>();
        // Child rows force-expand their buttons, which would otherwise report flexible height up through the
        // footer and make it share the spare space with the story text.
        footerSize.flexibleHeight = 0;
        VerticalLayoutGroup footerLayout = footer.gameObject.AddComponent<VerticalLayoutGroup>();
        footerLayout.spacing = RowSpacing;
        footerLayout.childControlWidth = true;
        footerLayout.childControlHeight = true;
        footerLayout.childForceExpandWidth = true;
        footerLayout.childForceExpandHeight = false;
        footerLayout.childAlignment = TextAnchor.LowerCenter;

        BuildTooltip(background);

        if (reading)
        {
            var source = Resources.Load<Font>("Fonts/EBGaramond");
            if (UIStyle.Shared.narrativeFont == null && source != null && readingFont == null) readingFont = TMP_FontAsset.CreateFontAsset(source);
            foreach (var label in new[] { area.Find("Title")?.GetComponent<TextMeshProUGUI>(), text })
            {
                if (label == null) continue;
                if (UIStyle.Shared.narrativeFont != null) label.font = UIStyle.Shared.narrativeFont;
                else if (readingFont != null) label.font = readingFont;
                UIStyleBinding.Bind(label, UIStyleBinding.Role.NarrativeText);
            }
        }
    }

    private void OnDestroy()
    {
        if (readingFont == null) return;
        foreach (Texture2D atlas in readingFont.atlasTextures)
            if (atlas != null) Destroy(atlas);
        Destroy(readingFont.material);
        Destroy(readingFont);
    }

    // "# title: Warping" at the top of an ink file names the story screen.
    private static string TitleTag(IEnumerable<string> tags)
    {
        if (tags == null) return null;
        foreach (string tag in tags)
        {
            int colon = tag?.IndexOf(':') ?? -1;
            if (colon < 0 || !tag.Substring(0, colon).Trim().Equals("title", StringComparison.OrdinalIgnoreCase)) continue;
            string title = tag.Substring(colon + 1).Trim();
            if (title.Length > 0) return title;
        }
        return null;
    }

    // Stats are stored under their ink function names (get_depression), so "depression" finds them too.
    private float? Stat(string name)
    {
        var scores = (stagedCampaign ?? SaveManager.Campaign)?.scores;
        var score = scores?.Find(s => s.key == name) ?? scores?.Find(s => s.key == "get_" + name);
        return score?.value;
    }

    // A choice the player's stats rule out: struck through and unclickable, with the reason shown in red on hover.
    private void AddLockedChoice(string caption, string reason)
    {
        Button button = AddButton(caption, () => { });
        button.interactable = false;
        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
        label.richText = true;
        string struck = $"<s>{caption}</s>";
        label.text = struck;
        Color dimmed = label.color;
        dimmed.a *= 0.55f;
        label.color = dimmed;

        var trigger = button.gameObject.AddComponent<EventTrigger>();
        void On(EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(action);
            trigger.triggers.Add(entry);
        }
        var target = (RectTransform)button.transform;
        On(EventTriggerType.PointerEnter, _ => ShowTooltip(reason, target));
        On(EventTriggerType.PointerExit, _ => HideTooltip());
    }

    // Floats just above the hovered button, over everything else, so the layout never moves.
    private void ShowTooltip(string reason, RectTransform target)
    {
        tooltip.gameObject.SetActive(true);
        tooltipText.text = reason;
        // Set after activation: the style binding re-applies its default colour on enable.
        tooltipText.color = ChoiceLockMessages.Shared.color;
        tooltip.SetAsLastSibling();
        Rect bounds = target.rect;
        tooltip.position = target.TransformPoint(new Vector3(bounds.center.x, bounds.yMax));
        tooltip.anchoredPosition += new Vector2(0, 6);
    }

    private void HideTooltip()
    {
        if (tooltip != null) tooltip.gameObject.SetActive(false);
    }

    private void BuildTooltip(Transform parent)
    {
        tooltip = Rect("Lock reason", parent);
        tooltip.anchorMin = tooltip.anchorMax = new Vector2(0.5f, 0.5f);
        tooltip.pivot = new Vector2(0.5f, 0);
        var image = tooltip.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        UIStyleBinding.Bind(image, UIStyleBinding.Role.Panel);
        var layout = tooltip.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 6, 6);
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fitter = tooltip.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        tooltipText = Label("Reason", tooltip, 22);
        tooltipText.textWrappingMode = TextWrappingModes.NoWrap;
        tooltip.gameObject.SetActive(false);
    }

    private Button AddButton(string caption, UnityEngine.Events.UnityAction action, RectTransform parent = null, bool primary = false)
    {
        RectTransform rect = Rect("Ending button", parent != null ? parent : footer);
        rect.gameObject.AddComponent<Image>();
        LayoutElement size = rect.gameObject.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = rowHeight;
        size.flexibleWidth = 1;
        var button = rect.gameObject.AddComponent<Button>();
        button.onClick.AddListener(action);
        TextMeshProUGUI label = Label("Label", rect, 24);
        Stretch(label.rectTransform, new Vector2(12, 4), new Vector2(-12, -4));
        label.alignment = TextAlignmentOptions.Center;
        // Long choices shrink to fit their row instead of spilling out of the button.
        label.enableAutoSizing = true;
        label.fontSizeMin = 14;
        label.fontSizeMax = 24;
        label.text = caption;
        UIStyleBinding.Bind(button, primary ? UIStyleBinding.Role.PrimaryButton : UIStyleBinding.Role.SecondaryButton);
        if (parent == null) buttons.Add(rect.gameObject);
        return button;
    }

    private static TextMeshProUGUI Label(string name, Transform parent, float size)
    {
        var label = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = size;
        UIStyleBinding.Bind(label, UIStyleBinding.Role.Text);
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }
}
