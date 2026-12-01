using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static StatusPanelUI;

/// <summary>일시정지 메뉴의 스킬·스탯·유물 탭과 설정을 표시합니다.</summary>
public sealed class PlayerStatusPanel : MonoBehaviour
{
    private enum Tab { Skills, Stats, Relics }

    private PlayerData source;
    private PlayerLoadout loadout;
    private bool subscribed;
    private GameObject mainRoot;
    private CanvasGroup mainInput;
    private GameObject optionsRoot;
    private Button backButton;
    private RectTransform contentRoot;
    private readonly List<TMP_Text> statValues = new List<TMP_Text>();
    private TMP_Text levelValue;
    private readonly List<Cell> attacks = new List<Cell>();
    private readonly List<Cell> tacticals = new List<Cell>();
    private Material skillLevelMaterial;
    private readonly List<GameObject> tabPages = new List<GameObject>();
    private readonly List<Button> tabButtons = new List<Button>();
    private ItemGrid relicGrid;
    private GameObject augmentSection;
    private ItemGrid augmentGrid;
    private TMP_Text removalCount;
    private GameObject skillDetailsRoot;
    private CanvasGroup skillDetailsInput;
    private LevelUpSelectionPanel.Card skillCard;
    private Data.SkillData selectedSkill;
    private Button equipButton;
    private TMP_Text equipLabel;
    private Button removeButton;
    private GameObject noticeRoot;
    private TMP_Text noticeTitle;
    private TMP_Text noticeText;
    private Button noticeCancel;
    private Button noticeConfirm;
    private Action confirmRemoval;
    private Slider master;
    private Slider bgm;
    private Slider effect;
    private TMP_Text masterValue;
    private TMP_Text bgmValue;
    private TMP_Text effectValue;
    private MobileControlLayout controlLayout;
    private Button swapControlsButton;
    private TMP_Text swapControlsLabel;
    public int AttackSlotCount => attacks.Count;
    public int TacticalSlotCount => tacticals.Count;
    public bool OptionsVisible => optionsRoot != null && optionsRoot.activeSelf;

    public void Initialize(RectTransform content, Button back, PlayerData data, TMP_FontAsset font)
    {
        Unsubscribe();
        source = data;
        loadout = data != null ? data.Loadout : null;
        if (mainRoot == null) Build(content, back, font);
        Subscribe();
        CloseSkillDetails();
        ShowTab(Tab.Skills);
        HideOptions();
        Canvas.ForceUpdateCanvases();
        Refresh();
    }

    private void Build(RectTransform content, Button back, TMP_FontAsset font)
    {
        contentRoot = content;
        backButton = back;
        var panel = (RectTransform)content.parent;
        panel.anchorMin = new Vector2(.075f, .12f);
        panel.anchorMax = new Vector2(.94f, .86f);
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        var panelImage = panel.GetComponent<Image>();
        if (panelImage == null) panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.sprite = Rounded;
        panelImage.type = UnityEngine.UI.Image.Type.Sliced;
        panelImage.color = Navy;
        // 기존 일시정지 제목/안내만 교체하고 뒤로가기 Button/리스너는 보존합니다.
        foreach (Transform child in panel)
            if (child != content && child != back.transform) child.gameObject.SetActive(false);
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        content.offsetMin = content.offsetMax = Vector2.zero;
        mainRoot = Stretch(content, "StatusContent").gameObject;
        mainInput = mainRoot.AddComponent<CanvasGroup>();
        var skills = AddTab(Tab.Skills, "스킬", font);
        var stats = AddTab(Tab.Stats, "스탯", font);
        var relics = AddTab(Tab.Relics, "유물", font);
        BuildStats(stats, font);
        BuildSkillSlots(skills, font);
        Header(relics, "유물", 20, 15, 125, new Color32(248, 197, 173, 255), font);
        relicGrid = new ItemGrid(Rect(relics, "RelicInventory", 20, 83, 960, 306), "Relics", font, 4, 2);
        augmentSection = Stretch(relics, "OwnedAugments").gameObject;
        Header(augmentSection.transform, "증강", 20, 407, 125, new Color32(182, 227, 154, 255), font);
        augmentGrid = new ItemGrid(Rect(augmentSection.transform, "AugmentInventory", 155, 395, 825, 105),
            "Augments", font, 8, 1);
        var gear = Button(Rect(mainRoot.transform, "OptionsButton", 936, 16, 43, 43), "설정", font,
            new Color32(221, 228, 231, 255), ShowOptions);
        gear.GetComponentInChildren<TMP_Text>().text = "";
        for (int i = 0; i < 4; i++)
        {
            var tooth = Rect(gear.transform, "GearTeeth" + i, 390, 35, 220, 430);
            tooth.localRotation = Quaternion.Euler(0, 0, i * 45);
            Image(tooth, Color.white);
        }
        Image(Rect(gear.transform, "GearCenter", 200, 100, 600, 300), Color.white);
        Image(Rect(gear.transform, "GearHole", 365, 182.5f, 270, 135), new Color32(137, 151, 160, 255));
        var backRect = (RectTransform)back.transform;
        backRect.anchorMin = new Vector2(.845f, .04f);
        backRect.anchorMax = new Vector2(.975f, .11f);
        backRect.offsetMin = backRect.offsetMax = Vector2.zero;
        var backImage = back.GetComponent<Image>();
        if (backImage == null) backImage = back.gameObject.AddComponent<Image>();
        backImage.sprite = Rounded;
        backImage.type = UnityEngine.UI.Image.Type.Sliced;
        backImage.color = new Color32(255, 116, 132, 255);
        back.targetGraphic = backImage;
        var backText = back.GetComponentInChildren<TMP_Text>();
        if (backText == null) backText = Text(Stretch(backRect, "Label"), "뒤로가기", font, 29);
        backText.color = Ink;
        back.transform.SetAsLastSibling();
        BuildOptions(content, font);
        BuildSkillDetails(content, font);
    }

    private RectTransform AddTab(Tab tab, string title, TMP_FontAsset font)
    {
        var page = Rect(mainRoot.transform, tab.ToString(), 23, 69, 954, 350);
        tabPages.Add(page.gameObject);
        tabButtons.Add(Button(Rect(mainRoot.transform, tab + "Tab", 24 + (int)tab * 124, 16, 112, 43),
            title, font, Color.white, () => ShowTab(tab)));
        return page;
    }

    private void ShowTab(Tab tab)
    {
        for (int i = 0; i < tabPages.Count; i++)
        {
            bool selected = i == (int)tab;
            tabPages[i].SetActive(selected);
            tabButtons[i].targetGraphic.color = selected
                ? new Color32(250, 147, 204, 255) : new Color32(221, 228, 231, 255);
        }
    }

    private void BuildStats(Transform parent, TMP_FontAsset font)
    {
        var stats = Rect(parent, "StatValues", 20, 42, 960, 430);
        Image(stats, new Color32(249, 233, 197, 255));
        levelValue = Text(Rect(stats, "PlayerLevel", 32, 20, 250, 60), "", font, 30, Ink, TextAlignmentOptions.Left);
        levelValue.fontStyle = FontStyles.Bold;
        levelValue.textWrappingMode = TextWrappingModes.NoWrap;
        string[] labels = { "체력", "체력 재생", "피해량", "이동 속도", "방어력", "MP", "MP 회복", "재사용 대기시간",
            "속성 피해량(전체)", "투사체 개수", "투사체 크기", "방어막 체력", "기술 범위", "경험치 획득", "획득 반경" };
        int[] positions = { 0, 1, 5, 13, 7, 2, 3, 14, 6, 8, 9, 4, 10, 12, 11 };
        for (int i = 0; i < labels.Length; i++)
        {
            float x = 32 + positions[i] / 5 * 320;
            float y = 95 + positions[i] % 5 * 74;
            Text(Rect(stats, "StatLabel" + i, x, y, 174, 53), labels[i], font, 20, Ink, TextAlignmentOptions.Left);
            var valueLabel = Text(Rect(stats, "StatValue" + i, x + 180, y, 108, 53), "—", font, 19, Ink, TextAlignmentOptions.Right);
            valueLabel.textWrappingMode = TextWrappingModes.NoWrap;
            statValues.Add(valueLabel);
            Image(Rect(stats, "Divider" + i, x, y + 58, 288, 1), new Color(0.3f, .25f, .2f, .25f));
        }
    }

    private void BuildSkillSlots(Transform parent, TMP_FontAsset font)
    {
        TMP_FontAsset levelFont = font != null ? font : TMP_Settings.defaultFontAsset;
        if (levelFont != null && levelFont.material != null)
        {
            skillLevelMaterial = new Material(levelFont.material);
            skillLevelMaterial.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
            skillLevelMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, .15f);
            skillLevelMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
        }
        Header(parent, "공격 스킬", 20, 15, 165, new Color32(250, 147, 204, 255), font);
        Header(parent, "전략 스킬", 594, 15, 165, new Color32(195, 234, 248, 255), font);
        for (int i = 0; i < PlayerLoadout.AttackCapacity; i++)
        {
            int index = i;
            var cell = new Cell(Rect(parent, "AttackSlot" + i, 20 + i % 4 * 132, 86 + i / 4 * 180, 110, 157),
                font, true, skillLevelMaterial);
            cell.SetAction(() => ShowSkillDetails(loadout?.GetAttackSkill(index)));
            attacks.Add(cell);
        }
        for (int i = 0; i < PlayerLoadout.TacticalCapacity; i++)
        {
            int index = i;
            var cell = new Cell(Rect(parent, "TacticalSlot" + i, 594 + i % 3 * 132, 86 + i / 3 * 180, 110, 157),
                font, true, skillLevelMaterial);
            cell.SetAction(() => ShowSkillDetails(loadout?.GetTacticalSkill(index)));
            tacticals.Add(cell);
        }
    }

    private static void Header(Transform parent, string title, float x, float y, float width, Color color, TMP_FontAsset font)
    {
        var rect = Rect(parent, title, x, y, width, 53);
        Image(rect, color);
        Text(Stretch(rect, "Heading"), title, font, 32).fontStyle = FontStyles.Bold;
    }

    private void BuildSkillDetails(Transform parent, TMP_FontAsset font)
    {
        skillDetailsRoot = Stretch(parent, "SkillDetails").gameObject;
        Image((RectTransform)skillDetailsRoot.transform, new Color(0, 0, 0, .72f), true);
        var body = Rect(skillDetailsRoot.transform, "Body", 310, 8, 380, 484);
        Image(body, Navy, true);
        skillDetailsInput = body.gameObject.AddComponent<CanvasGroup>();
        skillCard = new LevelUpSelectionPanel.Card(Rect(body, "SkillCard", 72, 14, 856, 377), font, null,
            () => ShowNotice(skillCard.Data.Name, LevelUpSelectionPanel.DescribeDetails(skillCard.Data)));
        removalCount = Text(Rect(body, "RemovalCount", 72, 394, 856, 38), "", font, 19, Color.white);
        equipButton = Button(Rect(body, "Equip", 72, 439, 270, 48), "장착", font,
            new Color32(119, 238, 186, 255), ToggleSelectedSkill);
        equipLabel = equipButton.GetComponentInChildren<TMP_Text>();
        removeButton = Button(Rect(body, "Remove", 365, 439, 270, 48), "제거", font,
            new Color32(255, 116, 132, 255), RequestRemoval);
        Button(Rect(body, "Exit", 658, 439, 270, 48), "나가기", font,
            new Color32(221, 228, 231, 255), CloseSkillDetails);

        noticeRoot = Stretch(skillDetailsRoot.transform, "SkillNotice").gameObject;
        Image((RectTransform)noticeRoot.transform, new Color(0, 0, 0, .78f), true);
        var notice = Rect(noticeRoot.transform, "Panel", 270, 91, 460, 318);
        Image(notice, Navy, true);
        noticeTitle = Text(Rect(notice, "Title", 65, 25, 870, 66), "", font, 30, Color.white);
        noticeText = Text(Rect(notice, "Text", 70, 102, 860, 286), "", font, 22, Color.white);
        noticeCancel = Button(Rect(notice, "Cancel", 100, 410, 340, 60), "취소", font,
            new Color32(221, 228, 231, 255), CloseNotice);
        noticeConfirm = Button(Rect(notice, "Confirm", 560, 410, 340, 60), "확인", font,
            new Color32(113, 247, 255, 255), ConfirmNotice);
        noticeRoot.SetActive(false);
        skillDetailsRoot.SetActive(false);
    }

    private void ShowSkillDetails(Data.SkillData skill)
    {
        if (skill == null) return;
        selectedSkill = skill;
        skillCard.Show(CombatPopupController.CreateOwnedSkillCard(skill), false);
        RefreshSkillDetails();
        skillDetailsRoot.SetActive(true);
        mainInput.interactable = false;
        backButton.gameObject.SetActive(false);
        equipButton.Select();
    }

    private void RefreshSkillDetails()
    {
        if (selectedSkill == null) return;
        if (!loadout.Owns(selectedSkill.DataId))
        {
            CloseSkillDetails();
            return;
        }
        bool equipped = loadout.IsSkillEquipped(selectedSkill.DataId);
        equipLabel.text = equipped ? "장착 해제" : "장착";
        equipButton.interactable = equipped || CanEquip(selectedSkill, out _);
        removalCount.text = $"남은 제거 횟수 {loadout.RemainingSkillRemovals}/{PlayerLoadout.SkillRemovalLimit}";
    }

    private void ToggleSelectedSkill()
    {
        if (selectedSkill == null) return;
        int id = selectedSkill.DataId;
        bool canEquip = CanEquip(selectedSkill, out PlayerSkillButton button);
        if (loadout.IsSkillEquipped(id)) loadout.TryUnequip(button);
        else if (canEquip) loadout.TryEquip(button, id);
    }

    private void RequestRemoval()
    {
        if (selectedSkill == null) return;
        int id = selectedSkill.DataId;
        if (loadout.IsSkillEquipped(id))
            ShowNotice("스킬 제거", "장착을 해제한 뒤 제거할 수 있습니다.");
        else if (loadout.RemainingSkillRemovals == 0)
            ShowNotice("스킬 제거", "이번 판에 남은 제거 횟수가 없습니다.");
        else
            ShowNotice("스킬 제거", $"{selectedSkill.Name} 스킬을 제거할까요?\n이번 판의 레벨업 선택지에 다시 등장하지 않습니다.",
                () => loadout.TryRemoveSkillForRun(id));
    }

    private void ShowNotice(string title, string message, Action confirmed = null)
    {
        confirmRemoval = confirmed;
        noticeTitle.text = title;
        noticeText.text = message;
        noticeCancel.gameObject.SetActive(confirmed != null);
        noticeRoot.SetActive(true);
        skillDetailsInput.interactable = false;
        (confirmed != null ? noticeCancel : noticeConfirm).Select();
    }

    private void ConfirmNotice()
    {
        Action confirmed = confirmRemoval;
        CloseNotice();
        confirmed?.Invoke();
    }

    private void CloseNotice()
    {
        confirmRemoval = null;
        noticeRoot.SetActive(false);
        skillDetailsInput.interactable = true;
        if (skillDetailsRoot.activeInHierarchy) removeButton.Select();
    }

    private void CloseSkillDetails()
    {
        selectedSkill = null;
        skillDetailsRoot.SetActive(false);
        CloseNotice();
        mainInput.interactable = true;
        if (!OptionsVisible)
        {
            backButton.gameObject.SetActive(true);
            if (isActiveAndEnabled) backButton.Select();
        }
    }

    internal bool TryCloseOverlay()
    {
        if (noticeRoot != null && noticeRoot.activeSelf) CloseNotice();
        else if (skillDetailsRoot != null && skillDetailsRoot.activeSelf) CloseSkillDetails();
        else if (OptionsVisible) HideOptions();
        else return false;
        return true;
    }

    private void BuildOptions(Transform parent, TMP_FontAsset font)
    {
        optionsRoot = Stretch(parent, "AudioOptions").gameObject;
        Image((RectTransform)optionsRoot.transform, Navy, true);
        Text(Rect(optionsRoot.transform, "Title", 200, 35, 600, 55), "설정", font, 44, Color.white);
        master = VolumeRow("MasterVolume", "전체 음량", 125, font, out masterValue);
        bgm = VolumeRow("BgmVolume", "배경 음악", 205, font, out bgmValue);
        effect = VolumeRow("EffectVolume", "효과음", 285, font, out effectValue);
        master.onValueChanged.AddListener(value => { Managers.Sound.MasterVolume = value; masterValue.text = Percent(value); });
        bgm.onValueChanged.AddListener(value => { Managers.Sound.SetVolume(Define.ESound.Bgm, value); bgmValue.text = Percent(value); });
        effect.onValueChanged.AddListener(value => { Managers.Sound.SetVolume(Define.ESound.Effect, value); effectValue.text = Percent(value); });
        Button(Rect(optionsRoot.transform, "Screenshot", 30, 435, 200, 40), "스크린샷", font,
            new Color32(113, 247, 255, 255), GameScreenshot.Capture);
        Text(Rect(optionsRoot.transform, "ControlLayoutLabel", 145, 365, 185, 45), "조작 위치", font, 30, Color.white, TextAlignmentOptions.Left);
        swapControlsButton = Button(Rect(optionsRoot.transform, "SwapControls", 340, 365, 480, 45),
            "", font, new Color32(55, 232, 184, 255), SwapControls);
        swapControlsLabel = swapControlsButton.GetComponentInChildren<TMP_Text>();
        swapControlsLabel.fontSize = 24;
        Button(Rect(optionsRoot.transform, "BackToStatus", 810, 435, 155, 40), "뒤로가기", font,
            new Color32(255, 116, 132, 255), HideOptions);
        optionsRoot.SetActive(false);
    }

    private Slider VolumeRow(string name, string title, float y, TMP_FontAsset font, out TMP_Text valueLabel)
    {
        Text(Rect(optionsRoot.transform, name + "Label", 145, y, 185, 45), title, font, 30, Color.white, TextAlignmentOptions.Left);
        var rect = Rect(optionsRoot.transform, name, 340, y, 400, 45);
        var slider = rect.gameObject.AddComponent<Slider>();
        var track = Stretch(rect, "Track");
        track.anchorMin = new Vector2(0, .35f); track.anchorMax = new Vector2(1, .65f);
        Image(track, new Color32(74, 82, 103, 255), true);
        var fill = Image(Stretch(track, "Fill"), new Color32(55, 232, 184, 255));
        slider.fillRect = fill.rectTransform;
        var area = Stretch(rect, "HandleArea");
        area.offsetMin = new Vector2(8, 0); area.offsetMax = new Vector2(-8, 0);
        var handle = Image(Stretch(area, "Handle"), Color.white, true);
        handle.rectTransform.anchorMin = Vector2.zero;
        handle.rectTransform.anchorMax = new Vector2(0, 1);
        handle.rectTransform.sizeDelta = new Vector2(22, 0);
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = 0; slider.maxValue = 1;
        valueLabel = Text(Rect(optionsRoot.transform, name + "Value", 775, y, 100, 45), "", font, 30, Color.white);
        return slider;
    }

    private static string Percent(float value) => Mathf.RoundToInt(value * 100) + "%";
    private void RefreshControlLayout()
    {
        if (controlLayout == null)
            foreach (var candidate in FindObjectsByType<MobileControlLayout>(FindObjectsInactive.Include))
                if (candidate.gameObject.scene == gameObject.scene) { controlLayout = candidate; break; }
        swapControlsButton.interactable = controlLayout != null && controlLayout.isActiveAndEnabled;
        swapControlsLabel.text = controlLayout != null && controlLayout.ControlsSwapped
            ? "이동 왼쪽 · 버튼 오른쪽" : "버튼 왼쪽 · 이동 오른쪽";
    }

    private void SwapControls()
    {
        if (controlLayout == null) return;
        controlLayout.SetControlsSwapped(!controlLayout.ControlsSwapped);
        RefreshControlLayout();
    }

    public void ShowOptions()
    {
        if (optionsRoot == null) return;
        CloseSkillDetails();
        var sound = Managers.Sound;
        master.SetValueWithoutNotify(sound.MasterVolume); masterValue.text = Percent(master.value);
        bgm.SetValueWithoutNotify(sound.GetVolume(Define.ESound.Bgm)); bgmValue.text = Percent(bgm.value);
        effect.SetValueWithoutNotify(sound.GetVolume(Define.ESound.Effect)); effectValue.text = Percent(effect.value);
        RefreshControlLayout();
        mainRoot.SetActive(false);
        backButton.gameObject.SetActive(false);
        optionsRoot.SetActive(true);
        master.Select();
    }
    public void HideOptions()
    {
        if (optionsRoot == null) return;
        optionsRoot.SetActive(false);
        mainRoot.SetActive(true);
        backButton.gameObject.SetActive(true);
        backButton.Select();
    }

    public void Refresh()
    {
        if (mainRoot == null) return;
        RefreshStats();
        int lightSkillId = loadout?.GetEquippedSkillId(PlayerSkillButton.Light) ?? 0;
        int heavySkillId = loadout?.GetEquippedSkillId(PlayerSkillButton.Heavy) ?? 0;
        int tacticalSkillId = loadout?.GetEquippedSkillId(PlayerSkillButton.Tactical) ?? 0;
        for (int i = 0; i < attacks.Count; i++)
        {
            var skill = loadout?.GetAttackSkill(i);
            bool equipped = skill != null && (skill.DataId == lightSkillId || skill.DataId == heavySkillId);
            int level = skill != null ? loadout.GetAttackSkillStack(skill.DataId) : 0;
            ShowSkill(attacks[i], skill, level, i >= (loadout?.UnlockedAttackSlots ?? 6), equipped);
            attacks[i].SetInteractable(skill != null);
        }
        for (int i = 0; i < tacticals.Count; i++)
        {
            var skill = loadout?.GetTacticalSkill(i);
            bool equipped = skill != null && skill.DataId == tacticalSkillId;
            ShowSkill(tacticals[i], skill, skill != null ? 1 : 0, false, equipped);
            tacticals[i].SetInteractable(skill != null && skill.DataId >= 30000 && skill.DataId < 40000);
        }
        relicGrid.Refresh(loadout?.Relics);
        var augments = loadout?.Augments;
        augmentSection.SetActive(augments != null && augments.Count > 0);
        if (augmentSection.activeSelf) augmentGrid.Refresh(augments);
        RefreshSkillDetails();
    }

    private static void ShowSkill(Cell cell, Data.SkillData skill, int level, bool locked, bool equipped)
    {
        Color? rarityColor = null;
        bool utility = skill != null && skill.DataId >= 30000 && skill.DataId < 40000;
        Sprite elementIcon = null;
        if (skill != null && CombatSkillTable.TryGet(skill.DataId, out CombatSkillRecord record))
        {
            if (CombatSkillTable.TryGetRarity(record.GetRarityId(), out SkillRarityRecord rarity)
                && ColorUtility.TryParseHtmlString(rarity.ColorHex, out Color color))
                rarityColor = color;
            if (!utility) elementIcon = StatusPanelUI.ElementIcon(record.Element);
        }
        string keyword = skill != null && !utility ? CombatPopupController.SkillKeyword(skill.DataId) : null;
        cell.Show(skill?.Name, SkillIcon(skill), locked, equipped, level, rarityColor, utility, elementIcon, keyword);
    }

    private static bool CanEquip(Data.SkillData skill, out PlayerSkillButton button)
    {
        button = PlayerSkillButton.Light;
        if (skill.DataId < 10000 || skill.DataId >= 40000) return false;
        if (skill.DataId < 20000) return true;
        if (skill.DataId >= 30000)
        {
            button = PlayerSkillButton.Tactical;
            return true;
        }
        button = PlayerSkillButton.Heavy;
        return CombatSkillTable.TryGet(skill.DataId, out CombatSkillRecord record)
            && LightSkillCatalog.TryCreateHeavy(record, out _);
    }
    private static Sprite SkillIcon(Data.SkillData skill) => skill != null
        ? SkillCardIcons.Get(skill.DataId, skill.IconLabel) : null;
    private void RefreshStats()
    {
        if (levelValue != null) levelValue.text = source != null ? $"Lv.{source.CurrentLevel}" : "Lv.—";
        foreach (var label in statValues) label.text = "—";
        if (source == null) return;
        statValues[0].text = $"{source.currentHealth:0.#} / {source.maxHealth:0.#}";
        var stats = source.StatCards;
        statValues[1].text = $"{stats.Value(PlayerStat.HP_Regen):P1}/초";
        statValues[2].text = $"{source.AttackDamage:0.##}";
        statValues[3].text = $"{source.MoveSpeed:0.##}";
        statValues[4].text = $"{source.Defense:0.##}";
        statValues[5].text = $"{source.CurrentMP:0.#} / {source.maxMP:0.#}";
        statValues[6].text = $"{source.MPRecovery:0.##}/초";
        statValues[7].text = $"{stats.Value(PlayerStat.Cooldown):P0}";
        statValues[8].text = $"{stats.Value(PlayerStat.Elm_All_ATK):P0}";
        statValues[9].text = $"+{stats.Value(PlayerStat.Projectile_Count):0}";
        statValues[10].text = $"{stats.Value(PlayerStat.Projectile_Size):P0}";
        statValues[11].text = source.HasShield ? $"{source.CurrentShield:0.#} / {source.MaxShield:0.#}" : "0";
        statValues[12].text = $"{stats.Value(PlayerStat.Skill_Range):P0}";
        statValues[13].text = $"×{stats.Value(PlayerStat.XP_Gain, 1f):0.##}";
        statValues[14].text = $"{source.PickupDistance:0.##}";
    }
    private void OnResourceChanged(float current, float maximum) => RefreshStats();
    private void Subscribe()
    {
        if (subscribed || source == null) return;
        source.HealthChanged += OnResourceChanged;
        source.MPChanged += OnResourceChanged;
        source.EXPChanged += OnResourceChanged;
        source.ShieldChanged += OnResourceChanged;
        loadout.Changed += Refresh;
        subscribed = true;
    }
    private void Unsubscribe()
    {
        if (!subscribed) return;
        if (source != null)
        {
            source.HealthChanged -= OnResourceChanged;
            source.MPChanged -= OnResourceChanged;
            source.EXPChanged -= OnResourceChanged;
            source.ShieldChanged -= OnResourceChanged;
        }
        if (loadout != null) loadout.Changed -= Refresh;
        subscribed = false;
    }
    private void OnEnable() { Subscribe(); if (mainRoot != null) Canvas.ForceUpdateCanvases(); Refresh(); }
    private void OnDisable()
    {
        Unsubscribe();
        if (skillDetailsRoot != null) CloseSkillDetails();
    }
    private void OnDestroy()
    {
        Unsubscribe();
        if (skillLevelMaterial != null) Destroy(skillLevelMaterial);
    }
    private void LateUpdate()
    {
        if (contentRoot == null) return;
        relicGrid.Layout();
        if (augmentSection.activeInHierarchy) augmentGrid.Layout();
    }
}
