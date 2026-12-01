using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static StatusPanelUI;

/// <summary>성장 담당자가 제공하는 카드 표시 데이터. 보상 수치나 적용 로직은 소유하지 않습니다.</summary>
[Serializable]
public sealed class LevelUpCardData
{
    public int SkillId;
    public string Name;
    public string Rarity;
    public Color Accent = Color.white;
    public Sprite Icon;
    public string Description;
    public string ActiveDescription;
    public string PassiveDescription;
    public string ActiveButtonLabel = "N";
    public string FlavorText;
}

/// <summary>레벨업 카드 표시 전용 뷰. 선택 효과와 전투 정지는 호출자가 처리합니다.</summary>
public sealed class LevelUpSelectionPanel : MonoBehaviour
{
    private readonly List<Card> cards = new List<Card>();
    private RectTransform root;
    private CanvasGroup headingFade;
    private CanvasGroup popupFade;
    private float selectionElapsed;
    private const float SelectionScale = 1.22f;
    private const float SelectionHold = .08f;
    private const float SelectionFade = .38f;
    private GameObject detailsRoot;
    private TMP_Text detailsTitle;
    private TMP_Text detailsText;
    private Button detailsClose;
    private Action<int> onSelected;
    private Action<int> onReroll;
    private readonly List<Button> rerollButtons = new List<Button>();
    private TMP_Text rerollCount;
    private bool selectionPending;
    private Coroutine deal;
    private int dealChoiceCount;
    private int rerollsLeft;
    private GameObject messageRoot;
    private TMP_Text messageTitle;
    private TMP_Text messageText;
    private Button messageConfirm;
    private Action onConfirmed;

    internal bool IsPlayingSelectionEffect { get; private set; }
    private bool IsDealing => dealChoiceCount > 0;

    public void Initialize(RectTransform content, TMP_FontAsset font)
    {
        if (root != null) return;
        popupFade = Util.GetOrAddComponent<CanvasGroup>(gameObject);
        var panel = (RectTransform)content.parent;
        panel.anchorMin = new Vector2(.025f, .045f);
        panel.anchorMax = new Vector2(.975f, .90f);
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        var background = panel.GetComponent<Image>();
        if (background != null) background.color = Navy;
        // 교체 대상은 기존 프리팹의 제목뿐입니다. 외부에서 넣은 콘텐츠는 보존합니다.
        foreach (Transform child in panel)
            if (child != content && child.name == "Title") child.gameObject.SetActive(false);
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        content.offsetMin = content.offsetMax = Vector2.zero;
        root = Stretch(content, "LevelUpSelection");
        var title = Rect(root, "LevelUpHeading", 375, -26, 250, 50);
        Border(title, new Color32(113, 247, 255, 255), 2);
        headingFade = title.gameObject.AddComponent<CanvasGroup>();
        var heading = Text(Stretch(title, "Label"), "레벨 업", font, 38, new Color32(153, 248, 255, 255));
        heading.fontStyle = FontStyles.Bold;
        Glow(heading.gameObject, new Color(0, .9f, 1f, .45f), 2);

        for (int i = 0; i < 3; i++)
        {
            int index = i;
            cards.Add(new Card(Rect(root, "Choice" + i, 60 + i * 305, 55, 275, 350), font,
                () => Select(index), () => ShowDetails(index)));
            rerollButtons.Add(Button(Rect(root, "Reroll" + i, 60 + i * 305, 414, 275, 34), "리롤", font,
                new Color32(113, 247, 255, 255), () => Reroll(index)));
        }
        rerollCount = Text(Rect(root, "RerollCount", 680, 6, 290, 36), "", font, 22,
            new Color32(153, 248, 255, 255), TextAlignmentOptions.Right);
        rerollCount.fontStyle = FontStyles.Bold;
        detailsRoot = Stretch(root, "CardDetails").gameObject;
        Image((RectTransform)detailsRoot.transform, new Color(0, 0, 0, .85f), true);
        var detailPanel = Rect(detailsRoot.transform, "Panel", 240, 75, 520, 350);
        Border(detailPanel, new Color32(113, 247, 255, 255), 2);
        detailsTitle = Text(Rect(detailPanel, "Title", 60, 25, 880, 65), "", font, 32, Color.white);
        detailsText = Text(Rect(detailPanel, "Description", 65, 110, 870, 270), "", font, 23, Color.white, TextAlignmentOptions.TopLeft);
        detailsClose = Button(Rect(detailPanel, "Close", 650, 425, 280, 50), "닫기", font,
            new Color32(113, 247, 255, 255), HideDetails);
        detailsRoot.SetActive(false);
        messageRoot = Rect(root, "Message", 260, 100, 480, 270).gameObject;
        Border((RectTransform)messageRoot.transform, new Color32(113, 247, 255, 255), 2);
        messageTitle = Text(Rect(messageRoot.transform, "Title", 60, 50, 880, 90), "", font, 34, Color.white);
        messageText = Text(Rect(messageRoot.transform, "Content", 75, 170, 850, 130), "", font, 24, Color.white);
        messageConfirm = Button(Rect(messageRoot.transform, "Confirm", 350, 370, 300, 65), "확인", font,
            new Color32(113, 247, 255, 255), ConfirmMessage);
        messageRoot.SetActive(false);
        SetChoices(Array.Empty<LevelUpCardData>(), null);
    }

    /// <summary>최대 세 선택지를 표시합니다. 콜백은 실제 효과 적용/팝업 완료를 담당합니다.</summary>
    public void SetChoices(IReadOnlyList<LevelUpCardData> choices, Action<int> selected,
        int rerollsRemaining = 0, Action<int> reroll = null, int rerolledIndex = -1)
    {
        if (root == null) throw new InvalidOperationException("Initialize must be called before SetChoices.");
        if (choices == null || choices.Count > 3) throw new ArgumentException("Level-up requires at most three cards.", nameof(choices));
        ResetSelectionEffect();
        onSelected = selected;
        onReroll = reroll;
        selectionPending = false;
        detailsRoot.SetActive(false);
        messageRoot.SetActive(false);
        onConfirmed = null;
        StopDeal();
        if (choices.Count > 0 && !isActiveAndEnabled) headingFade.alpha = 0f;
        for (int i = 0; i < cards.Count; i++)
        {
            LevelUpCardData data = i < choices.Count ? choices[i] : null;
            cards[i].Show(data, selected != null);
            if (data != null && (rerolledIndex < 0 || rerolledIndex == i))
                cards[i].BeginReveal(rerolledIndex < 0 ? i * .15f : 0f);
        }
        ShowReroll(choices.Count, rerollsRemaining, reroll != null && selected != null);
        if (selected != null && choices.Count > 0 && rerolledIndex < 0)
        {
            dealChoiceCount = choices.Count;
            TryStartDeal();
        }
    }

    private void OnEnable() => TryStartDeal();

    private void TryStartDeal()
    {
        // 팝업을 열기 전에 준비한 카드는 활성화될 때 셔플합니다.
        if (IsDealing && isActiveAndEnabled) deal = StartCoroutine(DealCards(dealChoiceCount));
    }

    private void LateUpdate()
    {
        float delta = Time.unscaledDeltaTime;
        if (headingFade != null && headingFade.alpha < 1f)
            headingFade.alpha = Mathf.MoveTowards(headingFade.alpha, 1f, delta / .25f);
        foreach (var card in cards) card.TickReveal(delta, updatePosition: !IsDealing);
        if (IsPlayingSelectionEffect) TickSelectionEffect(delta);
    }

    public void Focus()
    {
        if (IsDealing) return;
        if (messageRoot != null && messageRoot.activeSelf) { messageConfirm.Select(); return; }
        if (detailsRoot != null && detailsRoot.activeSelf) { detailsClose.Select(); return; }
        foreach (var card in cards)
            if (card.Root.gameObject.activeSelf) { card.Focus(); return; }
    }

    private void Select(int index)
    {
        if (IsDealing || selectionPending || onSelected == null) return;
        selectionPending = true;
        IsPlayingSelectionEffect = true;
        selectionElapsed = 0f;
        var selected = cards[index].Root;
        selected.SetAsLastSibling();
        selected.localScale = Vector3.one * SelectionScale;
        popupFade.interactable = false;
        onSelected(index);
    }

    private void TickSelectionEffect(float delta)
    {
        selectionElapsed += delta;
        float elapsedAfterHold = Mathf.Max(0f, selectionElapsed - SelectionHold);
        float fade = Mathf.Clamp01(elapsedAfterHold / SelectionFade);
        popupFade.alpha = 1f - fade;
        if (fade < 1f) return;

        IsPlayingSelectionEffect = false;
    }

    private void ResetSelectionEffect()
    {
        IsPlayingSelectionEffect = false;
        if (popupFade == null) return;
        popupFade.alpha = 1f;
        popupFade.interactable = true;
        foreach (var card in cards) card.Root.localScale = Vector3.one;
    }

    private void Reroll(int index)
    {
        if (IsDealing || selectionPending || onReroll == null) return;
        onReroll(index);
    }

    /// <summary>카드가 자리 잡기 전에는 고르거나 리롤하지 못합니다. 레벨업은 시간을 멈추므로 실제 시간으로 재생합니다.</summary>
    private IEnumerator DealCards(int choiceCount)
    {
        Canvas.ForceUpdateCanvases();
        for (int i = 0; i < cards.Count; i++) cards[i].SetSelectable(false);
        for (int i = 0; i < rerollButtons.Count; i++) rerollButtons[i].interactable = false;

        var shown = new bool[cards.Count];
        var home = new Vector2[cards.Count];
        Vector2 pile = Vector2.zero;
        int pileCount = 0;
        var parent = (RectTransform)root;
        for (int i = 0; i < cards.Count; i++)
        {
            RectTransform rect = cards[i].Root;
            rect.anchoredPosition = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            shown[i] = rect.gameObject.activeSelf;
            if (!shown[i]) continue;
            home[i] = (rect.anchorMin + rect.anchorMax) * 0.5f;
            pile += home[i];
            pileCount++;
        }
        if (pileCount > 0) pile /= pileCount;

        const float duration = 0.5f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, t));
            float shuffle = 1f - settle;
            for (int i = 0; i < cards.Count; i++)
            {
                if (!shown[i]) continue;
                RectTransform rect = cards[i].Root;
                Vector2 stacked = (pile - home[i]) * parent.rect.size;
                float wobble = Mathf.Sin(t * 18f + i * 2.1f) * 36f * shuffle;
                Vector2 fan = new Vector2((i - 1) * 42f, Mathf.Cos(t * 14f + i) * 18f) * shuffle;
                rect.anchoredPosition = Vector2.Lerp(stacked + fan + new Vector2(wobble, 0f), Vector2.zero, settle);
                rect.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 14f * shuffle);
                rect.localScale = Vector3.one * Mathf.Lerp(0.86f, 1f, settle);
            }
            yield return null;
        }

        for (int i = 0; i < cards.Count; i++)
        {
            cards[i].ResetMotion();
            cards[i].SetSelectable(shown[i] && onSelected != null);
        }
        dealChoiceCount = 0;
        deal = null;
        ShowReroll(choiceCount, rerollsLeft, onReroll != null && onSelected != null);
    }

    private void StopDeal()
    {
        if (deal != null) StopCoroutine(deal);
        deal = null;
        dealChoiceCount = 0;
        foreach (var card in cards) card.ResetMotion();
    }

    private void ShowReroll(int choiceCount, int rerollsRemaining, bool visible)
    {
        rerollsLeft = Mathf.Max(0, rerollsRemaining);
        if (rerollCount != null)
        {
            rerollCount.gameObject.SetActive(visible);
            if (visible) rerollCount.text = "리롤 " + rerollsLeft;
        }
        for (int i = 0; i < rerollButtons.Count; i++)
        {
            bool show = visible && i < choiceCount;
            rerollButtons[i].gameObject.SetActive(show);
            rerollButtons[i].interactable = show && rerollsRemaining > 0;
        }
    }

    public void ShowMessage(string title, string content, Action confirmed)
    {
        if (root == null) throw new InvalidOperationException("Initialize must be called before ShowMessage.");
        StopDeal();
        ResetSelectionEffect();
        onSelected = null;
        onReroll = null;
        selectionPending = false;
        onConfirmed = confirmed;
        headingFade.alpha = 1f;
        ShowReroll(0, 0, false);
        foreach (var card in cards) card.Root.gameObject.SetActive(false);
        detailsRoot.SetActive(false);
        messageTitle.text = title;
        messageText.text = content;
        messageRoot.SetActive(true);
        Focus();
    }

    private void ConfirmMessage()
    {
        var callback = onConfirmed;
        onConfirmed = null;
        callback?.Invoke();
    }

    private void ShowDetails(int index)
    {
        var data = cards[index].Data;
        if (data == null) return;
        detailsTitle.text = data.Name;
        detailsText.text = DescribeDetails(data);
        detailsRoot.SetActive(true);
        detailsRoot.transform.SetAsLastSibling();
        detailsClose.Select();
    }

    internal static string DescribeDetails(LevelUpCardData data)
    {
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(data.Description)) parts.Add(data.Description);
        if (!string.IsNullOrEmpty(data.ActiveDescription)) parts.Add("액티브 " + data.ActiveButtonLabel + "\n" + data.ActiveDescription);
        if (!string.IsNullOrEmpty(data.PassiveDescription)) parts.Add("패시브\n" + data.PassiveDescription);
        if (!string.IsNullOrEmpty(data.FlavorText)) parts.Add(data.FlavorText);
        return string.Join("\n\n", parts);
    }

    private void HideDetails() { detailsRoot.SetActive(false); Focus(); }
    private void OnDisable()
    {
        if (deal != null) StopCoroutine(deal);
        deal = null;
        ResetSelectionEffect();
        if (detailsRoot != null) detailsRoot.SetActive(false);
    }

    private static void Glow(GameObject target, Color color, float width)
    {
        var glow = target.AddComponent<Outline>();
        glow.effectColor = color;
        glow.effectDistance = new Vector2(width, -width);
    }

    private static void Border(RectTransform rect, Color color, float width)
    {
        Image(rect, Navy, true);
        // 네 변은 직사각형 안에 배치하여 해상도에 따라 같은 비율로 늘어납니다.
        Image(Rect(rect, "Top", 0, 0, 1000, width * 2), color);
        Image(Rect(rect, "Bottom", 0, 500 - width * 2, 1000, width * 2), color);
        Image(Rect(rect, "Left", 0, 0, width * 3, 500), color);
        Image(Rect(rect, "Right", 1000 - width * 3, 0, width * 3, 500), color);
        Glow(rect.gameObject, new Color(color.r, color.g, color.b, .4f), 2);
    }

    internal sealed class Card
    {
        internal readonly RectTransform Root;
        internal readonly Button Info;
        internal LevelUpCardData Data { get; private set; }
        private const float RevealDuration = .35f;
        private readonly CanvasGroup reveal;
        private readonly Vector2 settledPosition;
        private float revealElapsed = RevealDuration;
        private readonly Button select;
        private readonly Image icon;
        private readonly RectTransform utilityFrame;
        private readonly TMP_Text name;
        private readonly TMP_Text rarity;
        private readonly TMP_Text description;
        private readonly TMP_Text active;
        private readonly TMP_Text passive;
        private readonly TMP_Text flavor;
        private readonly TMP_Text activeTag;
        private readonly TMP_Text passiveTag;
        private readonly List<Image> edges = new List<Image>();

        internal Card(RectTransform rect, TMP_FontAsset font, UnityEngine.Events.UnityAction choose, UnityEngine.Events.UnityAction info)
        {
            Root = rect;
            settledPosition = rect.anchoredPosition;
            reveal = rect.gameObject.AddComponent<CanvasGroup>();
            Border(rect, Color.white, 3);
            foreach (Transform child in rect)
                if (child.TryGetComponent<Image>(out var edge)) edges.Add(edge);
            if (choose != null)
            {
                select = rect.gameObject.AddComponent<Button>();
                select.targetGraphic = rect.GetComponent<Image>();
                select.transition = Selectable.Transition.None;
                select.onClick.AddListener(choose);
            }
            var iconRoot = Rect(rect, "IconFrame", 405, 12, 190, 70);
            // 그림에 등급 테두리가 포함되어 있으므로 중복 테두리와 안쪽 여백을 만들지 않습니다.
            icon = Image(Stretch(iconRoot, "Icon"), Color.white);
            icon.type = UnityEngine.UI.Image.Type.Simple;
            icon.preserveAspect = false;
            utilityFrame = SkillFrame(iconRoot, "UtilityFrame");
            utilityFrame.gameObject.SetActive(false);
            name = Text(Rect(rect, "Name", 55, 95, 890, 55), "", font, 35);
            name.fontStyle = FontStyles.Bold;
            Glow(name.gameObject, new Color(1, 1, 1, .25f), 2);
            rarity = Text(Rect(rect, "Rarity", 100, 157, 800, 28), "", font, 16);
            rarity.fontStyle = FontStyles.Bold;
            Info = Button(Rect(rect, "Info", 915, 10, 65, 28), "i", font, Navy, info);
            var infoOutline = Info.gameObject.AddComponent<Outline>();
            infoOutline.effectColor = new Color32(105, 190, 28, 255);
            infoOutline.effectDistance = Vector2.one;
            Info.GetComponentInChildren<TMP_Text>().color = new Color32(105, 230, 50, 255);
            description = Text(Rect(rect, "Description", 80, 220, 840, 210), "", font, 20, Color.white, TextAlignmentOptions.TopLeft);
            activeTag = Tag(rect, "Active", 190, font);
            active = Text(Rect(rect, "ActiveDescription", 80, 245, 840, 88), "", font, 19, Color.white, TextAlignmentOptions.TopLeft);
            passiveTag = Tag(rect, "Passive", 335, font);
            passive = Text(Rect(rect, "PassiveDescription", 80, 390, 840, 80), "", font, 19, Color.white, TextAlignmentOptions.TopLeft);
            flavor = Text(Rect(rect, "Flavor", 65, 475, 900, 18), "", font, 11, new Color32(191, 190, 203, 255), TextAlignmentOptions.Right);
        }

        private static TMP_Text Tag(Transform parent, string name, float y, TMP_FontAsset font)
        {
            var tag = Rect(parent, name + "Tag", 45, y, name == "Active" ? 320 : 245, 40);
            Border(tag, new Color32(145, 250, 255, 255), 3);
            return Text(Stretch(tag, "Label"), "", font, 20, new Color32(145, 250, 255, 255));
        }

        internal void Show(LevelUpCardData data, bool selectable)
        {
            Data = data;
            Root.gameObject.SetActive(data != null);
            if (data == null) return;
            bool utility = data.SkillId >= 30000 && data.SkillId < 40000;
            Color accent = utility ? CommonSkillFrameColor : data.Accent;
            foreach (var edge in edges) edge.color = accent;
            Color glow = utility ? accent : Color.white;
            Root.GetComponent<Outline>().effectColor = new Color(glow.r, glow.g, glow.b, .4f);
            utilityFrame.gameObject.SetActive(utility && data.Icon != null);
            icon.sprite = data.Icon;
            icon.enabled = data.Icon != null;
            name.text = data.Name;
            name.color = rarity.color = data.Accent;
            rarity.text = data.Rarity;
            description.text = data.Description;
            active.text = data.ActiveDescription;
            passive.text = data.PassiveDescription;
            activeTag.text = "액티브 " + data.ActiveButtonLabel;
            passiveTag.text = "패시브";
            activeTag.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(data.ActiveDescription));
            passiveTag.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(data.PassiveDescription));
            flavor.text = data.FlavorText;
            SetSelectable(selectable);
        }

        internal void SetSelectable(bool selectable)
        {
            if (select != null) select.interactable = selectable && Data != null;
            Info.interactable = (select == null || selectable) && Data != null;
        }

        internal void ResetMotion()
        {
            Root.anchoredPosition = Vector2.zero;
            Root.localRotation = Quaternion.identity;
            Root.localScale = Vector3.one;
        }

        internal void BeginReveal(float delay)
        {
            revealElapsed = -delay;
            TickReveal(0f);
        }

        internal void TickReveal(float delta, bool updatePosition = true)
        {
            if (!Root.gameObject.activeSelf || revealElapsed >= RevealDuration) return;
            revealElapsed += delta;
            float progress = Mathf.Clamp01(revealElapsed / RevealDuration);
            float remaining = 1f - progress;
            reveal.alpha = progress;
            if (updatePosition) Root.anchoredPosition = settledPosition + Vector2.down * (22f * remaining * remaining);
            reveal.blocksRaycasts = reveal.interactable = progress >= 1f;
        }

        internal void Focus()
        {
            if (select != null && select.interactable) select.Select();
            else Info.Select();
        }
    }

}
