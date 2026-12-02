using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>전투 피해량을 표시하고 씬 안에서 숫자 오브젝트를 재사용합니다.</summary>
[DisallowMultipleComponent]
public sealed class DamageNumberDisplay : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Camera targetCamera;
    [SerializeField] private Color enemyColor = Color.white;
    [SerializeField] private Color playerColor = new Color(1f, .25f, .25f);
    [SerializeField, Min(.1f)] private float lifetime = 1f;
    [SerializeField] private NumberAnimation animationStyle = NumberAnimation.ArcBounce;
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, .7f, 0f);
    [SerializeField, Range(1, 100)] private int maxNumbers = 48;

    [Header("숫자 크기 (피해량 구간별)")]
    [Tooltip("이 피해량 미만은 작은 크기로 표시합니다.")]
    [SerializeField, Min(0f)] private float mediumDamageThreshold = 32f;
    [Tooltip("이 피해량 이상은 큰 크기로 표시합니다. 중간 기준보다 작으면 중간 기준으로 맞춥니다.")]
    [SerializeField, Min(0f)] private float largeDamageThreshold = 62f;
    [Tooltip("중간 기준 미만 피해량의 글자 크기")]
    [SerializeField, Min(1f)] private float smallFontSize = 52.5f;
    [Tooltip("중간 기준 이상, 큰 기준 미만 피해량의 글자 크기")]
    [SerializeField, Min(1f)] private float mediumFontSize = 67.5f;
    [Tooltip("큰 기준 이상 피해량의 글자 크기")]
    [SerializeField, Min(1f)] private float largeFontSize = 82.5f;

    private readonly System.Random arcRandom = new System.Random();
    private readonly List<Number> numbers = new List<Number>();
    private readonly Stack<Number> availableNumbers = new Stack<Number>();
    private Canvas canvas;
    private RectTransform canvasRect;
    private bool warnedMissingCamera;
    private bool suppressed;

    private enum NumberAnimation
    {
        ArcBounce = 0,
        PunchScale = 1
    }

    private sealed class Number
    {
        internal TextMeshProUGUI text;
        internal Material outlineMaterial;
        internal Vector3 worldPosition;
        internal Color color;
        internal float age;
        internal int arcDirection;
    }

    private void OnEnable()
    {
        EnemyHealth.DamageAppliedWithElement += OnEnemyDamage;
        Player.DamageApplied += OnPlayerDamage;
    }

    private void OnEnemyDamage(EnemyHealth enemy, float damage, string element)
    {
        if (enemy != null && enemy.gameObject.scene == gameObject.scene)
            Show(damage, enemy.transform.position, EnemyDamageColor(element));
    }

    private Color EnemyDamageColor(string element)
    {
        return element switch
        {
            "ELEM_FIRE" => new Color32(255, 74, 74, 255),
            "ELEM_WATER" => new Color32(71, 145, 255, 255),
            "ELEM_ICE" => new Color32(140, 219, 255, 255),
            "ELEM_WIND" => new Color32(184, 242, 179, 255),
            "ELEM_EARTH" => new Color32(184, 140, 82, 255),
            "ELEM_LIGHTNING" => new Color32(255, 235, 89, 255),
            "ELEM_ENERGY" => new Color32(184, 102, 255, 255),
            _ => enemyColor
        };
    }

    private void OnPlayerDamage(Player player, float damage)
    {
        if (player != null && player.gameObject.scene == gameObject.scene)
            Show(damage, player.transform.position, playerColor);
    }

    public void SuppressAndClear()
    {
        suppressed = true;
        while (numbers.Count > 0) ReturnNumberAt(0);
    }

    private void Show(float damage, Vector3 position, Color color)
    {
        if (suppressed || !isActiveAndEnabled || damage <= 0f || float.IsNaN(damage) || float.IsInfinity(damage)) return;
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null)
        {
            if (!warnedMissingCamera) Debug.LogWarning("DamageNumberDisplay: Target Camera 또는 MainCamera 태그를 확인하세요.", this);
            warnedMissingCamera = true;
            return;
        }
        if (canvas == null) BuildCanvas();
        if (font == null)
        {
            Debug.LogWarning("DamageNumberDisplay: Font에 TMP Font Asset을 지정하세요.", this);
            return;
        }
        while (numbers.Count >= Mathf.Max(1, maxNumbers)) ReturnNumberAt(0);
        Number number = availableNumbers.Count > 0 ? availableNumbers.Pop() : CreateNumber();
        number.worldPosition = position + worldOffset;
        number.color = color;
        number.age = 0f;
        number.arcDirection = arcRandom.Next(2) == 0 ? -1 : 1;

        TextMeshProUGUI label = number.text;
        label.text = damage.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        label.fontSize = FontSizeFor(damage);
        label.transform.SetAsLastSibling();
        Position(number);
        label.gameObject.SetActive(true);
        numbers.Add(number);
    }

    private float FontSizeFor(float damage)
    {
        float largeThreshold = Mathf.Max(mediumDamageThreshold, largeDamageThreshold);
        if (damage < mediumDamageThreshold) return smallFontSize;
        return damage < largeThreshold ? mediumFontSize : largeFontSize;
    }

    private void OnValidate()
    {
        if (largeDamageThreshold < mediumDamageThreshold) largeDamageThreshold = mediumDamageThreshold;
    }

    private Number CreateNumber()
    {
        var label = new GameObject("DamageNumber", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(canvasRect, false);
        label.font = font;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        // 폭이 넓은 폰트나 큰 피해량에서도 숫자가 두 줄로 나뉘지 않게 합니다.
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        label.outlineColor = Color.black;
        label.outlineWidth = .375f;
        label.rectTransform.sizeDelta = new Vector2(240f, 80f);
        Material outlineMaterial = label.fontMaterial;
        outlineMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
        label.UpdateMeshPadding();
        return new Number { text = label, outlineMaterial = outlineMaterial };
    }

    private void BuildCanvas()
    {
        font = font != null ? font : TMP_Settings.defaultFontAsset;
        if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        var root = new GameObject("DamageNumbers", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // 게임오버·승리·일시정지 등 기존 Overlay UI(Order 0)보다 뒤에 표시합니다.
        canvas.sortingOrder = -1;
        canvasRect = (RectTransform)root.transform;
        var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;
        Canvas.ForceUpdateCanvases();
    }

    private void LateUpdate()
    {
        if (numbers.Count == 0) return;
        if (targetCamera == null) targetCamera = Camera.main;
        for (int i = numbers.Count - 1; i >= 0; i--)
        {
            Number number = numbers[i];
            number.age += Time.deltaTime;
            if (number.age >= Mathf.Max(.1f, lifetime)) { ReturnNumberAt(i); continue; }
            Position(number);
        }
    }

    private void Position(Number number)
    {
        if (targetCamera == null) { number.text.enabled = false; return; }
        Vector3 screen = targetCamera.WorldToScreenPoint(number.worldPosition);
        number.text.enabled = screen.z > 0f;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
        float progress = Mathf.Clamp01(number.age / Mathf.Max(.1f, lifetime));
        RectTransform rect = number.text.rectTransform;
        if (animationStyle == NumberAnimation.PunchScale)
        {
            const float peakTime = .25f;
            float scale = progress <= peakTime
                ? Mathf.SmoothStep(.5f, 1.5f, progress / peakTime)
                : Mathf.SmoothStep(1.5f, .5f, (progress - peakTime) / (1f - peakTime));
            rect.anchoredPosition = local;
            rect.localScale = Vector3.one * scale;
        }
        else
        {
            const float travelDistance = 72f;
            const float arcHeight = 72f;
            const float landingDrop = 28f;
            float height = 4f * arcHeight * progress * (1f - progress) - landingDrop * progress;
            rect.anchoredPosition = local + new Vector2(number.arcDirection * travelDistance * progress, height);
            rect.localScale = Vector3.one;
        }

        Color color = number.color;
        color.a *= 1f - progress;
        number.text.color = color;
    }

    private void ReturnNumberAt(int index)
    {
        Number number = numbers[index];
        numbers.RemoveAt(index);
        number.text.gameObject.SetActive(false);
        availableNumbers.Push(number);
    }

    [ContextMenu("샘플 숫자 표시 (Play 중)")]
    private void Preview()
    {
        if (!Application.isPlaying) return;
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null) return;

        PreviewDamage(.33f, null);
        PreviewDamage(.5f, "ELEM_FIRE");
        PreviewDamage(.67f, "ELEM_WATER");
    }

    private void PreviewDamage(float viewportX, string element)
    {
        Vector3 viewportPoint = new Vector3(viewportX, .5f, targetCamera.nearClipPlane + 1f);
        Vector3 position = targetCamera.ViewportToWorldPoint(viewportPoint) - worldOffset;
        Show(123.4f, position, EnemyDamageColor(element));
    }

    private void OnDisable()
    {
        EnemyHealth.DamageAppliedWithElement -= OnEnemyDamage;
        Player.DamageApplied -= OnPlayerDamage;
        foreach (Number number in numbers) Destroy(number.outlineMaterial);
        foreach (Number number in availableNumbers) Destroy(number.outlineMaterial);
        numbers.Clear();
        availableNumbers.Clear();
        if (canvas != null) { canvas.gameObject.SetActive(false); Destroy(canvas.gameObject); }
        canvas = null;
        canvasRect = null;
    }
}
