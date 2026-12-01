using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>상태창의 uGUI 배치와 재사용 가능한 표시 셀. 기준 도안은 1000x500입니다.</summary>
internal static class StatusPanelUI
{
    internal static readonly Color Navy = new Color32(10, 10, 35, 255);
    internal static readonly Color Ink = new Color32(13, 42, 49, 255);
    internal static readonly Color CommonSkillFrameColor = new Color32(184, 178, 196, 255);
    private static readonly Dictionary<string, Sprite> elementIcons = new Dictionary<string, Sprite>();
    private static Sprite rounded;
    internal static Sprite Rounded
    {
        get
        {
            if (rounded != null) return rounded;
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float dx = x - Mathf.Clamp(x, 8, 23), dy = y - Mathf.Clamp(y, 8, 23);
                    texture.SetPixel(x, y, new Color(1, 1, 1, dx * dx + dy * dy <= 64 ? 1 : 0));
                }
            texture.Apply();
            rounded = Sprite.Create(texture, new Rect(0, 0, 32, 32), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, Vector4.one * 8);
            rounded.hideFlags = HideFlags.HideAndDontSave;
            return rounded;
        }
    }

    internal static Sprite ElementIcon(string element)
    {
        if (string.IsNullOrEmpty(element)) return null;
        if (elementIcons.TryGetValue(element, out Sprite cached) && cached != null) return cached;
        string glyph = element switch
        {
            "ELEM_FIRE" => "....#..../...##..../...###.../.#.###.#./.#######./####.####/###...###/.###.###./..#####..",
            "ELEM_WATER" => "....#..../...###.../...###.../..#####../.##.####./.##.####./.#######./..#####../...###...",
            "ELEM_EARTH" => "........./.....#.../....###../..#.###../.#######./#########/###.#####/#########/.........",
            "ELEM_ICE" => "#...#...#/.#..#..#./..#.#.#../...###.../#########/...###.../..#.#.#../.#..#..#./#...#...#",
            "ELEM_LIGHTNING" => ".....###./....###../...###.../..######./.######../....##.../...##..../..##...../..#......",
            "ELEM_WIND" => "........./.....##../....#..#./########./........./######.../......#../....##.../.........",
            "ELEM_ENERGY" => "....#..../....#..../.#..#..#./..#####../#########/..#####../.#..#..#./....#..../....#....",
            "ELEM_PHYSICAL" => ".......##/......##./.....##../....##.../.#..#..../..##...../..##...../.#..#..../#........",
            _ => null
        };
        if (glyph == null) return null;
        const int size = 15;
        const int center = size / 2;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int radiusSquared = (x - center) * (x - center) + (y - center) * (y - center);
                if (radiusSquared <= 53)
                    pixels[y * size + x] = radiusSquared > 40
                        ? new Color32(145, 222, 255, 255) : new Color32(29, 81, 130, 255);
            }
        string[] rows = glyph.Split('/');
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                if (rows[y][x] == '#') pixels[(11 - y) * size + x + 3] = new Color32(240, 251, 255, 255);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = element, filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite icon = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect);
        icon.name = element;
        icon.hideFlags = HideFlags.HideAndDontSave;
        elementIcons[element] = icon;
        return icon;
    }

    internal static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x / 1000f, 1f - (y + height) / 500f);
        rect.anchorMax = new Vector2((x + width) / 1000f, 1f - y / 500f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
    internal static RectTransform Stretch(Transform parent, string name)
    {
        return Rect(parent, name, 0, 0, 1000, 500);
    }
    internal static Image Image(RectTransform rect, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = Rounded;
        image.type = UnityEngine.UI.Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }
    internal static RectTransform SkillFrame(Transform parent, string name)
    {
        var root = Stretch(parent, name);
        // 원본 그림의 어두운 1픽셀을 제외한 4/62 두께와 맞춥니다.
        const float border = 4f / 62f;
        Image[] edges = {
            Image(Rect(root, "Top", 0, 0, 1000, 500 * border), CommonSkillFrameColor),
            Image(Rect(root, "Bottom", 0, 500 * (1 - border), 1000, 500 * border), CommonSkillFrameColor),
            Image(Rect(root, "Left", 0, 0, 1000 * border, 500), CommonSkillFrameColor),
            Image(Rect(root, "Right", 1000 * (1 - border), 0, 1000 * border, 500), CommonSkillFrameColor)
        };
        foreach (var edge in edges)
        {
            edge.sprite = null;
            edge.type = UnityEngine.UI.Image.Type.Simple;
        }
        return root;
    }
    internal static TMP_Text Text(RectTransform rect, string value, TMP_FontAsset font, float size = 28,
        Color? color = null, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        float scaled = UiFontScale.Size(size);
        text.fontSize = scaled;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Min(UiFontScale.Size(12), scaled);
        text.fontSizeMax = scaled;
        text.color = color ?? Color.black;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        if (text.GetComponent<UiFontScaledMarker>() == null)
            text.gameObject.AddComponent<UiFontScaledMarker>();
        return text;
    }
    internal static Button Button(RectTransform rect, string label, TMP_FontAsset font, Color color, UnityAction action)
    {
        var image = Image(rect, color, true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Text(Stretch(rect, "Label"), label, font, 30);
        return button;
    }
    internal sealed class Cell
    {
        internal readonly RectTransform Rect;
        private readonly Image background;
        private readonly Outline outline;
        private readonly Image icon;
        private readonly TMP_Text label;
        private readonly TMP_Text skillLevelLabel;
        private readonly TMP_Text skillKeyword;
        private readonly Image elementBadge;
        private readonly RectTransform equippedBadge;
        private readonly RectTransform utilityFrame;
        private Button button;
        internal void SetAction(UnityAction action)
        {
            button = Rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            background.raycastTarget = true;
            button.onClick.AddListener(action);
        }
        internal void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value;
        }
        internal Cell(RectTransform rect, TMP_FontAsset font, bool showSkillDetails = false, Material levelMaterial = null)
        {
            Rect = rect;
            background = Image(rect, new Color32(231, 232, 231, 255));
            outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(1, -1);
            icon = Image(StatusPanelUI.Rect(rect, "Icon", 100, 30, 800, 350), Color.white);
            icon.type = UnityEngine.UI.Image.Type.Simple;
            icon.preserveAspect = true;
            label = Text(StatusPanelUI.Rect(rect, showSkillDetails ? "Locked" : "Name", 45, 20, 910, 460), "", font, 19);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            if (showSkillDetails)
            {
                // 등급 테두리가 포함된 그림을 슬롯 전체에 맞추고 글자는 그 위에 유지합니다.
                icon.rectTransform.anchorMin = Vector2.zero;
                icon.rectTransform.anchorMax = Vector2.one;
                icon.preserveAspect = false;
                rect.gameObject.AddComponent<RectMask2D>();
                utilityFrame = SkillFrame(rect, "UtilityFrame");
                utilityFrame.gameObject.SetActive(false);
                skillLevelLabel = Text(StatusPanelUI.Rect(rect, "SkillLevel", 70, 365, 470, 97), "", font,
                    16, Color.white, TextAlignmentOptions.BottomLeft);
                skillLevelLabel.fontStyle = FontStyles.Bold;
                skillLevelLabel.textWrappingMode = TextWrappingModes.NoWrap;
                if (levelMaterial != null) skillLevelLabel.fontSharedMaterial = levelMaterial;
                var keywordBadge = StatusPanelUI.Rect(rect, "Keyword", 570, 370, 375, 105);
                Image(keywordBadge, new Color32(220, 241, 255, 255));
                skillKeyword = Text(Stretch(keywordBadge, "Label"), "", font, 15, Ink);
                skillKeyword.fontStyle = FontStyles.Bold;
                skillKeyword.fontSizeMin = UiFontScale.Size(8);
                skillKeyword.textWrappingMode = TextWrappingModes.NoWrap;
                keywordBadge.gameObject.SetActive(false);
                elementBadge = Image(StatusPanelUI.Rect(rect, "ElementBadge", 38, 21, 300, 148), Color.white);
                elementBadge.type = UnityEngine.UI.Image.Type.Simple;
                elementBadge.preserveAspect = true;
                elementBadge.enabled = false;
                equippedBadge = StatusPanelUI.Rect(rect, "EquippedBadge", 362, 35, 590, 133);
                var badge = Image(equippedBadge, new Color32(119, 238, 186, 255));
                badge.sprite = null;
                badge.type = UnityEngine.UI.Image.Type.Simple;
                var equippedLabel = Text(Stretch(equippedBadge, "Label"), "장착 중", font, 15, Ink);
                equippedLabel.fontStyle = FontStyles.Bold;
                equippedLabel.fontSizeMin = UiFontScale.Size(8);
                equippedLabel.textWrappingMode = TextWrappingModes.NoWrap;
                equippedBadge.gameObject.SetActive(false);
            }
        }
        internal void Show(string name, Sprite sprite = null, bool locked = false, bool equipped = false,
            int skillLevel = 0, Color? rarityColor = null, bool utility = false, Sprite elementIcon = null, string keyword = null)
        {
            background.color = locked ? new Color32(47, 51, 66, 255)
                : equipped ? new Color32(119, 238, 186, 255) : new Color32(231, 232, 231, 255);
            icon.sprite = sprite;
            icon.enabled = sprite != null && !locked;
            label.color = locked ? new Color32(158, 166, 182, 255) : Ink;
            if (skillLevelLabel != null)
            {
                bool owned = !locked && skillLevel > 0;
                outline.enabled = !owned || !icon.enabled;
                utilityFrame.gameObject.SetActive(owned && icon.enabled && utility);
                // 아이콘의 어두운 가장자리만 마스크 바깥으로 밀어내어 색 테두리만 남깁니다.
                float inset = owned && icon.enabled && !utility ? 1f / 62f : 0f;
                icon.rectTransform.anchorMin = new Vector2(-inset, -inset);
                icon.rectTransform.anchorMax = new Vector2(1 + inset, 1 + inset);
                outline.effectColor = owned ? rarityColor ?? Ink : Ink;
                outline.effectDistance = owned && rarityColor.HasValue ? new Vector2(2, -2) : new Vector2(1, -1);
                skillLevelLabel.text = owned ? $"Lv.{skillLevel}" : "";
                skillKeyword.text = keyword;
                skillKeyword.transform.parent.gameObject.SetActive(owned && !string.IsNullOrEmpty(keyword));
                elementBadge.sprite = elementIcon;
                elementBadge.enabled = owned && elementIcon != null;
                equippedBadge.gameObject.SetActive(owned && equipped);
                label.text = locked ? "잠김" : "";
                label.gameObject.SetActive(locked);
                return;
            }
            label.text = locked ? "잠김" : equipped ? "[장착]\n" + name : name ?? "";
            label.rectTransform.anchorMin = new Vector2(.045f, .04f);
            label.rectTransform.anchorMax = new Vector2(.955f, sprite != null ? .25f : .96f);
        }
    }
    internal sealed class ItemGrid
    {
        private readonly ScrollRect scroll;
        private readonly RectTransform viewport;
        private readonly RectTransform content;
        private readonly TMP_FontAsset font;
        private readonly List<Cell> cells = new List<Cell>();
        private readonly int visibleColumns;
        private readonly int rows;
        private int count;
        private int lastCount = -1;
        private Vector2 lastSize;
        internal ItemGrid(Transform parent, string name, TMP_FontAsset font, int visibleColumns, int rows)
        {
            this.font = font;
            this.visibleColumns = visibleColumns;
            this.rows = rows;
            var root = Rect(parent, name, 0, 0, 1000, 444);
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            viewport = Stretch(root, "Viewport");
            Image(viewport, new Color(0, 0, 0, .001f), true);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Stretch(viewport, "Content");
            content.anchorMin = Vector2.zero;
            content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, .5f);
            scroll.viewport = viewport;
            scroll.content = content;
            var barRect = Rect(parent, name + "Scrollbar", 0, 460, 1000, 32);
            Image(barRect, new Color32(185, 193, 198, 255), true);
            var bar = barRect.gameObject.AddComponent<Scrollbar>();
            var handle = Image(Stretch(barRect, "Handle"), new Color32(50, 232, 183, 255), true);
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.LeftToRight;
            scroll.horizontalScrollbar = bar;
        }
        internal void Refresh(IReadOnlyList<PlayerOwnedItem> items)
        {
            count = Mathf.Max(visibleColumns * rows, items != null ? items.Count : 0);
            while (cells.Count < count)
                cells.Add(new Cell(Stretch(content, "Item" + cells.Count), font));
            for (int i = 0; i < cells.Count; i++)
            {
                bool occupied = items != null && i < items.Count;
                cells[i].Show(occupied ? items[i].Name : "", occupied ? items[i].Icon : null);
                cells[i].Rect.gameObject.SetActive(i < count);
            }
            Layout();
        }
        internal void Layout()
        {
            Vector2 size = viewport.rect.size;
            if (lastCount == count && lastSize == size) return;
            lastSize = size;
            lastCount = count;
            int pageCapacity = visibleColumns * rows;
            int pages = Mathf.Max(1, Mathf.CeilToInt((float)count / pageCapacity));
            int columns = pages * visibleColumns;
            content.sizeDelta = new Vector2(Mathf.Max(1, size.x) * pages, 0);
            float cellSize = Mathf.Max(1, Mathf.Min(size.x / visibleColumns, size.y / rows) - 8);
            for (int i = 0; i < count && i < cells.Count; i++)
            {
                var rect = cells[i].Rect;
                int pageIndex = i % pageCapacity;
                int column = i / pageCapacity * visibleColumns + pageIndex % visibleColumns;
                int row = pageIndex / visibleColumns;
                rect.anchorMin = rect.anchorMax = new Vector2((column + .5f) / columns, 1f - (row + .5f) / rows);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.one * cellSize;
            }
        }
    }
}
