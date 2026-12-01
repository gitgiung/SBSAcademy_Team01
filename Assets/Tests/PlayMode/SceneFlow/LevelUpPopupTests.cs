using System;
using System.Collections;
using System.Reflection;
using TMPro;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class LevelUpPopupTests
{
    [UnityTest]
    public IEnumerator MainScenePauseButtonOpensSkillTabAndPausesCombat()
    {
        float previousScale = Time.timeScale;
        Scene initialScene = SceneManager.GetActiveScene();
        yield return SceneManager.LoadSceneAsync("MainScene", LoadSceneMode.Additive);
        Scene scene = SceneManager.GetSceneByName("MainScene");
        try
        {
            Assert.That(SceneManager.SetActiveScene(scene), Is.True);
            yield return null;
            var pause = GameObject.Find("PauseButton");
            Assert.That(pause, Is.Not.Null);
            ExecuteEvents.Execute(pause, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            var menu = GameObject.Find("StatusContent");
            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.transform.Find("Skills").gameObject.activeInHierarchy, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
        }
        finally
        {
            SceneManager.SetActiveScene(initialScene);
            SceneManager.UnloadSceneAsync(scene);
            Time.timeScale = previousScale;
        }
    }

    [Test]
    public void StatusTabsAndSkillCardRequireUnequipAndConfirmationBeforeRemoval()
    {
        var popup = new GameObject("CombatPausePopup", typeof(RectTransform), typeof(Canvas));
        var player = new GameObject("SkillMenuTestPlayer");
        player.SetActive(false);
        try
        {
            var data = player.AddComponent(RuntimeType("PlayerData"));
            object loadout = data.GetType().GetProperty("Loadout").GetValue(data);
            Assert.That(Call(loadout, "TryAddAttackSkill", OwnedSkill(10001)), Is.True);
            Assert.That(Call(loadout, "TryAddTacticalSkill", OwnedSkill(30001)), Is.True);
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(popup.transform, false);
            var back = new GameObject("Back", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            back.transform.SetParent(popup.transform, false);
            var panel = popup.AddComponent(RuntimeType("PlayerStatusPanel"));
            Call(panel, "Initialize", content, back, data, null);

            Transform menu = content.Find("StatusContent");
            Assert.That(menu.Find("Skills").gameObject.activeSelf, Is.True);
            Click(menu, "StatsTab");
            Assert.That(menu.Find("Stats").gameObject.activeSelf, Is.True);
            Click(menu, "RelicsTab");
            Assert.That(menu.Find("Relics").gameObject.activeSelf, Is.True);
            Click(menu, "SkillsTab");
            Assert.That(menu.Find("Skills/AttackSlot0/ElementBadge").GetComponent<Image>().enabled, Is.True);
            Assert.That(menu.Find("Skills/TacticalSlot0/ElementBadge").GetComponent<Image>().enabled, Is.False);
            Assert.That(Label(menu, "Skills/AttackSlot0/Keyword/Label"), Is.EqualTo("일반"));
            foreach (string path in new[] { "Skills/AttackSlot0", "Skills/TacticalSlot0" })
            {
                Transform slot = menu.Find(path);
                Assert.That(slot.Find("Name"), Is.Null);
                var level = slot.Find("SkillLevel").GetComponent<TMP_Text>();
                Assert.That(level.text, Is.EqualTo("Lv.1"));
                Assert.That(level.alignment, Is.EqualTo(TextAlignmentOptions.BottomLeft));
                Assert.That(level.color, Is.EqualTo(Color.white));
                Assert.That(level.outlineColor, Is.EqualTo((Color32)Color.black));
                Assert.That(level.outlineWidth, Is.GreaterThan(0f));
            }
            Assert.That(Label(menu, "Skills/AttackSlot6/Locked"), Is.EqualTo("잠김"));

            Click(menu, "Skills/AttackSlot0");
            Transform details = content.Find("SkillDetails");
            Assert.That(details.gameObject.activeSelf, Is.True);
            Assert.That(back.gameObject.activeSelf, Is.False);
            Assert.That(Label(details, "Body/Equip/Label"), Is.EqualTo("장착 해제"));
            Assert.That(Label(details, "Body/RemovalCount"), Does.EndWith("3/3"));
            Click(details, "Body/Remove");
            Assert.That(Label(details, "SkillNotice/Panel/Text"), Does.Contain("장착을 해제"));
            Click(details, "SkillNotice/Panel/Confirm");
            Assert.That(Call(loadout, "GetAttackSkillStack", 10001), Is.EqualTo(1));

            Click(details, "Body/Equip");
            Assert.That(Label(details, "Body/Equip/Label"), Is.EqualTo("장착"));
            Click(details, "Body/Remove");
            Click(details, "SkillNotice/Panel/Cancel");
            Assert.That(Call(loadout, "GetAttackSkillStack", 10001), Is.EqualTo(1));
            Assert.That(Label(details, "Body/RemovalCount"), Does.EndWith("3/3"));
            Click(details, "Body/Remove");
            Click(details, "SkillNotice/Panel/Confirm");
            Assert.That(details.gameObject.activeSelf, Is.False);
            Assert.That(Call(loadout, "GetAttackSkillStack", 10001), Is.Zero);
            Assert.That(back.gameObject.activeSelf, Is.True);

            Click(menu, "Skills/TacticalSlot0");
            Assert.That(details.Find("Body/SkillCard").gameObject.activeInHierarchy, Is.True);
            Assert.That(Label(details, "Body/RemovalCount"), Does.EndWith("2/3"));
            Click(details, "Body/Exit");
            Assert.That(details.gameObject.activeSelf, Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(popup);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }

    [Test]
    public void LevelUpDrawsExcludeRemovedAttacksAndTacticsForTheRun()
    {
        object loadout = Activator.CreateInstance(RuntimeType("PlayerLoadout"));
        Type buttonType = RuntimeType("PlayerSkillButton");
        Assert.That(Call(loadout, "TryAddAttackSkill", OwnedSkill(10001)), Is.True);
        Assert.That(Call(loadout, "TryAddTacticalSkill", OwnedSkill(30001)), Is.True);
        Assert.That(Call(loadout, "TryUnequip", Enum.Parse(buttonType, "Light")), Is.True);
        Assert.That(Call(loadout, "TryUnequip", Enum.Parse(buttonType, "Tactical")), Is.True);
        Assert.That(Call(loadout, "TryRemoveSkillForRun", 10001), Is.True);
        Assert.That(Call(loadout, "TryRemoveSkillForRun", 30001), Is.True);
        object table = Activator.CreateInstance(RuntimeType("CombatSkillTableFile"));
        var skills = (IList)table.GetType().GetField("skills").GetValue(table);
        var rarities = (IList)table.GetType().GetField("rarities").GetValue(table);
        rarities.Add(Create("SkillRarityRecord", ("Id", "Common"), ("Weight", 1f)));
        foreach (int id in new[] { 10001, 10002, 30001, 30002 })
            skills.Add(Create("CombatSkillRecord", ("Id", id), ("Rarity", "Common"), ("EffectType", "Heal")));

        var attackDraw = RuntimeType("LevelUpSkillReward").GetMethod("DrawChoices");
        var tacticalDraw = RuntimeType("CombatPopupController").GetMethod("DrawTacticalChoices", BindingFlags.NonPublic | BindingFlags.Static);
        foreach (var (method, keptId) in new[] { (attackDraw, 10002), (tacticalDraw, 30002) })
        {
            var draws = (IList)method.Invoke(null, new object[] { table, loadout, 4, new Func<double>(() => 0) });
            Assert.That(draws.Count, Is.EqualTo(1));
            Assert.That(draws[0].GetType().GetField("Id").GetValue(draws[0]), Is.EqualTo(keptId));
        }
    }

    private static Type RuntimeType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    private static object Call(object target, string name, params object[] args)
        => target.GetType().GetMethod(name).Invoke(target, args);

    private static object Create(string type, params (string field, object value)[] fields)
    {
        object result = Activator.CreateInstance(RuntimeType(type));
        foreach (var (field, value) in fields) result.GetType().GetField(field).SetValue(result, value);
        return result;
    }

    private static object OwnedSkill(int id) => Create("Data.SkillData", ("DataId", id), ("Name", $"Skill {id}"));
    private static void Click(Transform root, string path) => root.Find(path).GetComponent<Button>().onClick.Invoke();
    private static string Label(Transform root, string path) => root.Find(path).GetComponent<TMP_Text>().text;

    [UnityTest]
    public IEnumerator ChoicesPreparedWhileHiddenDealWhenPopupOpens()
    {
        var popup = new GameObject("CombatLevelUpPopup", typeof(RectTransform), typeof(Canvas));
        float previousTimeScale = Time.timeScale;
        try
        {
            popup.SetActive(false);
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(popup.transform, false);
            var panel = popup.AddComponent(Type.GetType("LevelUpSelectionPanel, Assembly-CSharp", true));
            panel.GetType().GetMethod("Initialize").Invoke(panel, new object[] { content, null });
            Type cardType = Type.GetType("LevelUpCardData, Assembly-CSharp", true);
            Array choices = Array.CreateInstance(cardType, 2);
            for (int i = 0; i < choices.Length; i++)
                choices.SetValue(Activator.CreateInstance(cardType), i);

            int selected = -1;
            Time.timeScale = 0f;
            panel.GetType().GetMethod("SetChoices").Invoke(panel, new object[]
            {
                choices, new Action<int>(index => selected = index), 1, new Action<int>(_ => { }), -1
            });
            LogAssert.NoUnexpectedReceived();

            var card = content.Find("LevelUpSelection/Choice0").GetComponent<Button>();
            var reroll = content.Find("LevelUpSelection/Reroll0").GetComponent<Button>();
            popup.SetActive(true);
            Assert.That(card.interactable, Is.False);
            Assert.That(reroll.interactable, Is.False);

            float deadline = Time.realtimeSinceStartup + 3f;
            while (!card.interactable && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(card.interactable, Is.True);
            Assert.That(reroll.interactable, Is.True);
            card.onClick.Invoke();
            Assert.That(selected, Is.Zero);
        }
        finally
        {
            Time.timeScale = previousTimeScale;
            UnityEngine.Object.Destroy(popup);
        }
    }
}
