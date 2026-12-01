using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class Player
{
    [Header("집중 마법 차징")]
    [SerializeField] private Button heavyAttackButton;
    [SerializeField] private PlayerHeavyChargeSettings heavyChargeSettings = new PlayerHeavyChargeSettings();
    private PlayerHeavyCharge heavyCharge;
    private LightSkillCast chargedSkill;
    private InputAction heavyInput;
    private int keyboardChargeId;
    private bool startingDefense;
    public bool IsHeavyCharging => heavyCharge != null && heavyCharge.IsCharging;
    public int HeavyChargeId => heavyCharge != null ? heavyCharge.CurrentId : 0;
    public int HeavyChargeStage => heavyCharge != null ? heavyCharge.Stage : 0;
    public float HeavyChargeMultiplier => heavyCharge != null ? heavyCharge.Multiplier : 1f;
    public float HeavyChargeProgress => heavyCharge != null ? heavyCharge.Progress : 0f;
    public bool CanMove => CanAcceptGameplayInput && !IsHeavyCharging;
    public HeavyChargeRelease LastHeavyCharge { get; private set; }
    public event Action<HeavyChargeRelease> HeavyChargeReleased;

    private bool HeavyContextValid() => isActiveAndEnabled && !hasDied && data != null && !data.IsDead
        && !IsInputLocked && !IsDashing && !defense.IsInDefenseMotion && !startingDash && !startingDefense && Time.timeScale > 0f;
    private Vector2 ReadAimDirection()
    {
        Vector2 aim = joystickController != null && joystickController.enabled
            ? joystickController.AimDirection : (moveInput != null ? moveInput.ReadValue<Vector2>() : Vector2.zero);
        return aim.sqrMagnitude > .0001f ? aim : (IsHeavyCharging ? heavyCharge.Direction : view.FacingDirection);
    }
    private void InitializeHeavyCharge()
    {
        heavyCharge = new PlayerHeavyCharge(data, HeavyContextValid);
        if (heavyAttackButton != null)
            Util.GetOrAddComponent<PlayerHeavyAttackButton>(heavyAttackButton.gameObject).Bind(this);
    }
    private void EnableHeavyInput()
    {
        if (heavyChargeSettings == null || !heavyChargeSettings.Configured) return;
        heavyInput = inputActions.FindAction("Player/HeavyAttack", false)?.Clone()
            ?? new InputAction("HeavyCharge", InputActionType.Button, "<Keyboard>/q");
        heavyInput.Enable();
    }
    public bool TryBeginHeavyCharge()
    {
        if (heavyCharge == null || !CanAcceptGameplayInput || !HeavyContextValid()
            || !view.CanPlayLightAttack("LightAttack")) return false;
        int skillId = data.Loadout.GetEquippedSkillId(PlayerSkillButton.Heavy);
        if (!CombatSkillTable.TryGet(skillId, out CombatSkillRecord record)
            || !LightSkillCatalog.TryCreateHeavy(record, out LightSkillCast skill)) return false;
        if (!heavyCharge.TryBegin(heavyChargeSettings, ReadAimDirection(), record))
        {
            if (!IsHeavyCharging && skill.MpCost > data.CurrentMP) resourceGaugePreview?.FlashInsufficientMp();
            return false;
        }
        chargedSkill = skill;
        joystickController?.StopMovement();
        view.SetMovementAnimation(heavyCharge.Direction, false, false, dashDuration);
        RefreshHeavyIndicator(); return true;
    }
    public bool TryReleaseHeavyCharge(int chargeId)
    {
        if (heavyCharge == null || chargeId == 0 || chargeId != HeavyChargeId) return false;
        if (Time.timeScale <= 0f) { CancelHeavyCharge(chargeId); return false; }
        heavyCharge.Tick(0f, ReadAimDirection());
        if (!heavyCharge.TryRelease(chargeId, out HeavyChargeRelease result)) { RefreshHeavyIndicator(); return false; }
        LightSkillCast skill = chargedSkill;
        chargedSkill = default;
        LastHeavyCharge = result; RefreshHeavyIndicator();
        if (!view.CanPlayLightAttack("LightAttack")) return false;
        if (!actions.TryBeginLightAttack(0f, out int actionId)) return false;
        float damage = data.ScaleAttackDamage(skill.Damage(data.AttackDamage), skill.Element) * result.Multiplier
            * data.Loadout.GetAttackSkillDamageMultiplier(skill.Id);
        BeginManualSkillAnimation(skill, result.Direction, damage, actionId);
        HeavyChargeReleased?.Invoke(result); return true;
    }
    public void CancelHeavyCharge(int chargeId)
    {
        if (chargeId == 0 || chargeId != HeavyChargeId) return;
        heavyCharge.Cancel(); chargedSkill = default; RefreshHeavyIndicator();
    }
    private void ResetHeavyCharge()
    {
        heavyCharge?.Cancel(); chargedSkill = default; keyboardChargeId = 0; RefreshHeavyIndicator();
    }
    private void CancelReleasedHeavyKey()
    {
        if (keyboardChargeId == 0 || heavyInput == null || heavyInput.IsPressed()) return;
        int id = keyboardChargeId;
        keyboardChargeId = 0;
        CancelHeavyCharge(id);
    }
    private void TickHeavyCharge()
    {
        if (heavyCharge == null) return;
        if (heavyInput != null && heavyInput.WasPressedThisFrame() && TryBeginHeavyCharge()) keyboardChargeId = HeavyChargeId;
        heavyCharge.Tick(Time.deltaTime, ReadAimDirection());
        if (keyboardChargeId != 0)
        {
            int id = keyboardChargeId;
            if (id != HeavyChargeId) keyboardChargeId = 0;
            else if (!heavyInput.IsPressed())
            {
                keyboardChargeId = 0;
                if (heavyInput.WasReleasedThisFrame()) TryReleaseHeavyCharge(id);
                else CancelHeavyCharge(id); // 정지 중 잃은 해제를 복귀 후 공격으로 예약하지 않습니다.
            }
        }
        if (IsHeavyCharging) view.SetMovementAnimation(heavyCharge.Direction, false, false, dashDuration);
        RefreshHeavyIndicator();
    }
    private void RefreshHeavyIndicator()
    {
        view?.SetHeavyChargeAnimation(IsHeavyCharging);
        view?.SetHeavyChargeIndicator(IsHeavyCharging,
            IsHeavyCharging ? heavyCharge.Direction : Vector2.zero, HeavyChargeProgress, HeavyChargeStage);
    }
    private void OnApplicationFocus(bool focused) { if (!focused) { ResetHeavyCharge(); ReleaseTouchGuard(); } }
    private void OnApplicationPause(bool paused) { if (paused) { ResetHeavyCharge(); ReleaseTouchGuard(); } }
}
