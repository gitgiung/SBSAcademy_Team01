using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public sealed class EncounterTimerView : MonoBehaviour
{
    [SerializeField] private BossEncounterController encounter;
    [SerializeField] private TMP_Text label;

    [Header("보스 등장 예고")]
    [Tooltip("보스 등장 몇 초 전부터 숫자를 깜박일지(진행 시간 기준). 0이면 예고하지 않습니다. 기획 미정의 임시값입니다.")]
    [SerializeField, Min(0f)] private float bossWarningLeadSeconds = 10f;
    [Tooltip("예고 중 깜박일 때의 숫자 색입니다.")]
    [SerializeField] private Color bossWarningColor = new Color(1f, 0.23f, 0.23f, 1f);
    [Tooltip("경고 색과 원래 색이 바뀌는 간격(초, 진행 시간 기준)입니다.")]
    [SerializeField, Min(0.05f)] private float bossWarningBlinkInterval = 0.5f;

    [Header("보스 등장 직전 흔들림")]
    [Tooltip("보스 등장 몇 초 전부터 1초마다 한 번씩 크게 흔들지(진행 시간 기준). 0이면 흔들지 않습니다. 기획 미정의 임시값입니다.")]
    [SerializeField, Min(0f)] private float bossShakeLeadSeconds = 3f;
    [Tooltip("흔들림 최대 폭(UI 픽셀)입니다.")]
    [SerializeField, Min(0f)] private float bossShakeAmplitude = 14f;
    [Tooltip("한 번 흔들리는 시간(초)입니다. 1초보다 짧아야 다음 흔들림과 구분됩니다.")]
    [SerializeField, Range(0.05f, 1f)] private float bossShakeDuration = 0.4f;
    [Tooltip("흔들림 진동수(초당 왕복 수)입니다.")]
    [SerializeField, Min(0.1f)] private float bossShakeFrequency = 12f;
    [Tooltip("흔들릴 때 순간적으로 커지는 비율입니다. 0.15면 최대 115%입니다.")]
    [SerializeField, Min(0f)] private float bossShakePunchScale = 0.15f;

    private Color baseColor;
    private bool hasBaseColor;
    private RectTransform shakeTarget;
    private Vector2 appliedShakeOffset;
    private Vector3 baseScale;
    private bool hasBaseScale;

    /// <summary>보스 등장 예고 구간인지 여부입니다.</summary>
    public bool IsBossWarning { get; private set; }

    /// <summary>지금 프레임에 보스 등장 직전 흔들림이 적용 중인지 여부입니다.</summary>
    public bool IsBossShaking { get; private set; }

    private void Awake()
    {
        if (label == null) label = GetComponentInChildren<TMP_Text>(true);
        CaptureBaseColor();
    }

    private void OnEnable()
    {
        if (encounter != null) encounter.DisplayChanged += Render;
        Render();
    }

    private void Update()
    {
        RefreshBossWarning();
    }

    private void Render()
    {
        if (label == null || encounter == null) return;
        label.text = FormatTime(encounter.ElapsedTime);
        RefreshBossWarning();
    }

    private void CaptureBaseColor()
    {
        if (hasBaseColor || label == null) return;
        baseColor = label.color;
        hasBaseColor = true;
    }

    // 진행 시간 기준으로 깜박이므로 일시정지·레벨업 팝업 중에는 깜박임도 멈춥니다.
    private void RefreshBossWarning()
    {
        if (label == null) return;
        CaptureBaseColor();
        float remaining = encounter != null ? encounter.SecondsUntilNextBoss : float.PositiveInfinity;
        RefreshBossShake(remaining);
        IsBossWarning = bossWarningLeadSeconds > 0f && remaining > 0f && remaining <= bossWarningLeadSeconds;
        if (!IsBossWarning)
        {
            SetColor(baseColor);
            return;
        }

        float intoWarning = bossWarningLeadSeconds - remaining;
        bool showWarningColor = Mathf.FloorToInt(intoWarning / bossWarningBlinkInterval) % 2 == 0;
        SetColor(showWarningColor ? bossWarningColor : baseColor);
    }

    // 남은 시간이 Lead 이하가 된 순간부터 1초 주기의 앞부분 동안만 감쇠 진동합니다.
    // 진행 시간 기준이라 일시정지 중에는 같은 자세로 멈추고, 보스 등장 순간 원위치로 돌아옵니다.
    private void RefreshBossShake(float remaining)
    {
        if (shakeTarget == null) shakeTarget = transform as RectTransform;
        if (shakeTarget == null) return;
        if (!hasBaseScale)
        {
            baseScale = shakeTarget.localScale;
            hasBaseScale = true;
        }

        Vector2 offset = Vector2.zero;
        float scale = 1f;
        bool inLead = bossShakeLeadSeconds > 0f && remaining > 0f && remaining <= bossShakeLeadSeconds;
        if (inLead)
        {
            float t = Mathf.Repeat(bossShakeLeadSeconds - remaining, 1f);
            if (t < bossShakeDuration)
            {
                float decay = 1f - t / bossShakeDuration;
                float wave = Mathf.PI * 2f * bossShakeFrequency * t;
                offset = new Vector2(Mathf.Sin(wave), Mathf.Sin(wave * 1.37f + 1.1f) * 0.6f) * (bossShakeAmplitude * decay);
                scale = 1f + bossShakePunchScale * decay;
            }
        }

        IsBossShaking = offset != Vector2.zero || scale != 1f;
        ApplyShake(offset, scale);
    }

    // 다른 레이아웃 코드가 위치를 바꿔도 덮어쓰지 않도록 직전 오프셋만 되돌리고 새 오프셋을 더합니다.
    private void ApplyShake(Vector2 offset, float scale)
    {
        if (shakeTarget == null) return;
        if (offset != appliedShakeOffset)
        {
            shakeTarget.anchoredPosition += offset - appliedShakeOffset;
            appliedShakeOffset = offset;
        }
        if (hasBaseScale)
        {
            Vector3 target = baseScale * scale;
            if (shakeTarget.localScale != target) shakeTarget.localScale = target;
        }
    }

    private void SetColor(Color color)
    {
        if (label.color != color) label.color = color;
    }

    public static string FormatTime(float elapsed)
    {
        int seconds = Mathf.FloorToInt(Mathf.Max(0f, elapsed));
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }

    private void OnDisable()
    {
        if (encounter != null) encounter.DisplayChanged -= Render;
        IsBossWarning = false;
        IsBossShaking = false;
        ApplyShake(Vector2.zero, 1f);
        if (label != null && hasBaseColor) label.color = baseColor;
    }
}
