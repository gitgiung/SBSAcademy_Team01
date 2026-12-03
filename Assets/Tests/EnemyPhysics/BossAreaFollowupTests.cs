#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class BossAreaFollowupTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private GameObject root;
    private GameObject target;
    private BossController boss;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Boss Area Followup Test");
        root.SetActive(false);
        target = new GameObject("Boss Target");
        boss = root.AddComponent<BossController>();
        SetField("health", root.GetComponent<EnemyHealth>());
        SetField("target", target.transform);
        SetField("closeRange", 4f);
        SetField("specialPatternDistance", 14.01f);
        SetPhase(2);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(target);
    }

    [Test]
    public void DistanceAloneNeverTriggersArea()
    {
        SetField("nextNormalPattern", BossPattern.Pattern2);
        Assert.AreEqual(BossPattern.Pattern3, SelectPattern(20f));
        Assert.AreEqual(BossPattern.None, SelectPattern(7f));
        Assert.AreEqual(BossPattern.Pattern2, SelectPattern(3f));
    }

    [TestCase(1, false, BossPattern.Pattern1)]
    [TestCase(2, true, BossPattern.Pattern1)]
    [TestCase(2, false, BossPattern.PhaseTwoArea)]
    public void AreaRequiresACompletedPhaseTwoComboWithoutDamageOrParry(
        int phase, bool dealtDamageOrWasParried, BossPattern expected)
    {
        SetPhase(phase);
        SetField("patternSelector", root.AddComponent<BossPatternRuleSelector>());
        SetField("normalComboDealtDamageOrWasParried", dealtDamageOrWasParried);
        CompleteCombo(true);
        Assert.AreEqual(expected, SelectPattern(3f));
        if (expected == BossPattern.PhaseTwoArea)
            Assert.AreEqual(expected, SelectPattern(20f));
    }

    [Test]
    public void MissedComboWaitsForAreaCooldown()
    {
        SetField("missedComboAreaPending", true);
        SetField("nextAreaPatternTime", float.PositiveInfinity);
        Assert.AreEqual(BossPattern.None, SelectPattern(20f));
        SetField("nextAreaPatternTime", 0f);
        Assert.AreEqual(BossPattern.PhaseTwoArea, SelectPattern(20f));
    }

    [Test]
    public void PhaseEntryAreaRunsWithoutCompletedCombo()
    {
        SetField("phaseEntryAreaPending", true);
        Assert.AreEqual(BossPattern.PhaseTwoArea, SelectPattern(7f));
        Assert.AreEqual(BossPattern.None, SelectPattern(7f));
    }

    [Test]
    public void MissingSwipeImpactDoesNotReserveArea()
    {
        CompleteCombo(false);
        Assert.AreEqual(BossPattern.None, SelectPattern(7f));
    }

    [Test]
    public void SlashChecksAllCollidersBeforeDeduplicatingReceiver()
    {
        var receiver = target.AddComponent<BossSlashTestReceiver>();
        AddCollider("Outside arc", new Vector3(0f, 1f, -1f));
        AddCollider("Inside arc", Vector3.right);
        SetField("body", root.GetComponent<Rigidbody2D>());
        Physics2D.SyncTransforms();

        typeof(BossController).GetMethod("PerformForwardSlash", PrivateInstance)
            .Invoke(boss, new object[] { Vector2.right, 2f });

        Assert.AreEqual(1, receiver.Hits);
    }

    [Test]
    public void DashStopsSafelyWhenTargetIsDestroyedDuringPhysicsWait()
    {
        SetField("body", root.GetComponent<Rigidbody2D>());
        SetField("follow", root.GetComponent<EnemyFollow>());
        target.transform.position = Vector3.right * 20f;
        var dash = (System.Collections.IEnumerator)typeof(BossController)
            .GetMethod("DashToTrackedTarget", PrivateInstance).Invoke(boss, null);
        Assert.IsTrue(dash.MoveNext());
        Object.DestroyImmediate(target);
        Assert.DoesNotThrow(() => Assert.IsFalse(dash.MoveNext()));
    }

    [Test]
    public void PhaseResetRestoresBaseMovementSpeed()
    {
        var follow = root.GetComponent<EnemyFollow>();
        follow.moveSpeed = 2f;
        root.GetComponent<EnemyHealth>().EnsureInitialized();
        typeof(BossController).GetMethod("Awake", PrivateInstance).Invoke(boss, null);
        typeof(BossController).GetMethod("UpdatePhase", PrivateInstance).Invoke(boss, null);
        SetPhase(2);
        follow.moveSpeed = 3f;
        root.GetComponent<EnemyHealth>().PrepareForSpawn(null);
        typeof(BossController).GetMethod("UpdatePhase", PrivateInstance).Invoke(boss, null);
        Assert.AreEqual(1, boss.CurrentPhase);
        Assert.AreEqual(2f, follow.moveSpeed);
    }

    [Test]
    public void AreaImplosionChargesDuringTelegraphAndExplodesAtDamage()
    {
        var go = new GameObject("Implosion Timing Test");
        go.SetActive(false);
        go.AddComponent<BossController>();
        var vfx = go.AddComponent<BossAttackHitVfx>();
        // 범위 머티리얼이 없으면 Awake가 오류 로그를 남기므로 테스트용 머티리얼을 넣습니다.
        var rangeMaterial = new Material(Shader.Find("Sprites/Default"));
        typeof(BossAttackHitVfx).GetField("rangeMaterial", PrivateInstance).SetValue(vfx, rangeMaterial);
        try
        {
            go.SetActive(true);
            Transform burstTransform = go.transform.Find("Boss Area Burst Test VFX");
            Assert.IsNotNull(burstTransform, "폭발 렌더러 필요");
            var burst = burstTransform.GetComponent<SpriteRenderer>();
            Assert.AreEqual(31f / 30f, vfx.AreaImplosionChargeSeconds, 1e-4f, "폭발 프레임 31 이전이 모으기 구간");

            // 예고 1.5초 중 처음 약 0.47초는 모으기 전이라 그림이 없습니다.
            vfx.ShowAreaImplosionCharge(4f, 1.5f);
            Assert.IsFalse(burst.enabled);

            // 피해까지 31프레임 남은 순간 모으기 첫 프레임, 직전에는 폭발 바로 앞 프레임입니다.
            vfx.ShowAreaImplosionCharge(4f, 31f / 30f);
            Assert.IsTrue(burst.enabled);
            Assert.AreEqual("Implosion_00", burst.sprite.name);
            vfx.ShowAreaImplosionCharge(4f, 0.5f); // 15프레임 남음
            Assert.AreEqual("Implosion_16", burst.sprite.name);
            vfx.ShowAreaImplosionCharge(4f, 0.01f);
            Assert.AreEqual("Implosion_30", burst.sprite.name);
            vfx.ShowAreaImplosionCharge(4f, -0.02f); // 마지막 프레임이 경계를 넘어도 폭발 전 프레임 유지
            Assert.AreEqual("Implosion_30", burst.sprite.name);

            // 모으는 동안 매 프레임 갱신(LateUpdate)이 그림을 지우지 않아야 합니다.
            typeof(BossAttackHitVfx).GetMethod("LateUpdate", PrivateInstance).Invoke(vfx, null);
            Assert.IsTrue(burst.enabled);

            // 피해 순간(ShowAreaBurst)에는 폭발 섬광 프레임부터 보입니다.
            vfx.ShowAreaBurst(4f);
            Assert.IsTrue(burst.enabled);
            Assert.AreEqual("Implosion_31", burst.sprite.name);
            vfx.CancelAreaImplosionCharge(); // 폭발 이후 취소 호출은 폭발을 지우지 않습니다.
            Assert.IsTrue(burst.enabled);

            // 피해 없이 중단되면 모으던 그림만 사라집니다.
            vfx.Hide();
            vfx.ShowAreaImplosionCharge(4f, 0.3f);
            Assert.IsTrue(burst.enabled);
            vfx.CancelAreaImplosionCharge();
            Assert.IsFalse(burst.enabled);
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rangeMaterial);
        }
    }

    private void CompleteCombo(bool allSwipesResolved)
    {
        var complete = typeof(BossController).GetMethod("CompleteNormalCombo", PrivateInstance);
        complete.Invoke(boss, new object[] { allSwipesResolved });
    }

    private void AddCollider(string name, Vector3 position)
    {
        var child = new GameObject(name);
        child.transform.SetParent(target.transform);
        child.transform.localPosition = position;
        child.AddComponent<CircleCollider2D>().radius = .25f;
    }


    private BossPattern SelectPattern(float distance)
    {
        return (BossPattern)typeof(BossController).GetMethod("SelectAvailablePattern", PrivateInstance)
            .Invoke(boss, new object[] { distance });
    }

    private void SetPhase(int phase)
    {
        typeof(BossController).GetProperty(nameof(BossController.CurrentPhase)).SetValue(boss, phase);
    }

    private void SetField(string name, object value)
    {
        typeof(BossController).GetField(name, PrivateInstance).SetValue(boss, value);
    }
}
public sealed class BossSlashTestReceiver : MonoBehaviour, IContactDamageReceiver
{
    public int Hits { get; private set; }

    public void TakeContactDamage(float damage, GameObject source) => Hits++;
}
#endif
