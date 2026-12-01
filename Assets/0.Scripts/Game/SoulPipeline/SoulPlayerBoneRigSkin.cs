using UnityEngine;

/// <summary>
/// SoulArena 플레이어의 대기·걷기·가벼운 공격을 방향별 대기 스프라이트 한 장의 2D 뼈대로 보여 준다.
/// 이동·패링·피격·대시 판정은 SoulPipelineAvatar가 그대로 소유하고 이 컴포넌트는 표시만 바꾼다.
/// 정면·동쪽·북동·남서는 손 소켓 지팡이. 별이 몸에 붙은 방향은 그린 지팡이를 팔이 움직인다.
/// 대시·패링은 실루엣이 달라 원본 프레임 애니메이션을 쓴다. 그 잔상도 원본 스프라이트를 복사한다.
/// F5: 뼈대/원본 표시 전환(비교용).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SoulPlayerSpriteSkin))]
public sealed class SoulPlayerBoneRigSkin : MonoBehaviour
{
    public const string RootName = "BoneRigRoot";
    public const KeyCode ToggleKey = KeyCode.F5;
    // 원본 LightAttack 클립 길이(12fps 9프레임 = 0.75초).
    public const float LightAttackSeconds = 0.75f;

    private SoulPlayerSpriteSkin skin;
    private SoulPipelineAvatar avatar;
    private readonly Transform[] roots = new Transform[SoulPlayerBoneLayout.Count];
    private readonly SoulPlayerBoneRig[] rigs = new SoulPlayerBoneRig[SoulPlayerBoneLayout.Count];
    private SoulPlayerBoneRig southRig;
    private int shown = -1;
    private bool userEnabled = true;
    private bool active;
    private float swingLeft;
    private bool motionSet;

    public SoulPlayerBoneRig Rig => shown >= 0 ? rigs[shown] : southRig;
    public SoulPlayerBoneRig RigAt(int octant) => octant >= 0 && octant < rigs.Length ? rigs[octant] : null;
    /// <summary>지금 뼈대가 화면에 보이는지(방향 원본이 있고, 대시·패링이 아님).</summary>
    public bool Active => active;
    public bool UserEnabled { get => userEnabled; set => userEnabled = value; }

    /// <summary>플레이어 스킨 위에 뼈대 표시를 얹는다. 정면 스프라이트가 없으면 원본만 쓰고 null.</summary>
    public static SoulPlayerBoneRigSkin Apply(SoulPlayerSpriteSkin target)
    {
        if (target == null) return null;
        var existing = target.GetComponent<SoulPlayerBoneRigSkin>();
        if (existing != null) return existing;
        var added = target.gameObject.AddComponent<SoulPlayerBoneRigSkin>();
        return added != null && added.southRig != null ? added : null;
    }

    private void Awake()
    {
        skin = GetComponent<SoulPlayerSpriteSkin>();
        avatar = GetComponent<SoulPipelineAvatar>();
        var set = Resources.Load<SoulArenaSpriteSet>(SoulArenaSpriteSet.ResourcePath);
        if (skin == null || set == null || set.RigSprite(SoulPlayerBoneLayout.SouthIndex) == null)
        {
            Debug.LogWarning("[SoulPipeline] 뼈대 플레이어 생략: SoulArenaSpriteSet의 정면 대기 스프라이트 또는 스프라이트 스킨 없음 → 원본 스프라이트 유지", this);
            Destroy(this);
            return;
        }

        for (int i = 0; i < SoulPlayerBoneLayout.Count; i++)
        {
            Sprite sprite = set.RigSprite(i);
            if (sprite == null) continue;
            var root = new GameObject(RootName + "_" + SoulPlayerBoneLayout.Names[i]).transform;
            root.SetParent(transform, false);
            var direction = SoulPlayerBoneLayout.For(i);
            rigs[i] = direction == null
                ? SoulPlayerBoneRig.Create(root, sprite, SoulPlayerSpriteSkin.MainPlayerScale)
                : SoulPlayerBoneRig.Create(root, sprite, SoulPlayerSpriteSkin.MainPlayerScale, direction);
            if (rigs[i] == null)
            {
                Destroy(root.gameObject);
                continue;
            }
            rigs[i].AttackDuration = LightAttackSeconds;
            roots[i] = root;
            root.gameObject.SetActive(true);
        }

        southRig = rigs[SoulPlayerBoneLayout.SouthIndex];
        if (southRig == null)
        {
            Destroy(this);
            return;
        }

        // 비활성 자식은 렌더러 수집에서 빠지므로, 틴트 대상에 넣은 뒤 숨긴다.
        GetComponent<SoulPlayerParryFlash>()?.Rebind();
        for (int i = 0; i < roots.Length; i++)
            if (roots[i] != null) roots[i].gameObject.SetActive(false);

        if (avatar != null) avatar.LightSwung += OnLightSwung;
    }

    private void OnDestroy()
    {
        if (avatar != null) avatar.LightSwung -= OnLightSwung;
        if (skin != null && skin.BodyRenderer != null) skin.BodyRenderer.enabled = true;
        for (int i = 0; i < roots.Length; i++)
            if (roots[i] != null) Destroy(roots[i].gameObject);
    }

    private void Update()
    {
        if (Input.GetKeyDown(ToggleKey)) userEnabled = !userEnabled;
        if (swingLeft > 0f) swingLeft -= Time.deltaTime;
    }

    private void LateUpdate()
    {
        if (southRig == null || skin == null || skin.BodyRenderer == null) return;

        int index = SoulSpriteBillboard.OctantIndex(skin.Facing);
        bool dashing = avatar != null && avatar.IsDashing;
        bool parrying = avatar != null && avatar.IsParrying;
        bool wanted = userEnabled && rigs[index] != null && !dashing && !parrying;

        if (!wanted)
        {
            HideShown();
            active = false;
            skin.BodyRenderer.enabled = true;
            return;
        }

        if (shown != index)
        {
            HideShown();
            shown = index;
            roots[shown].gameObject.SetActive(true);
            motionSet = false;
        }
        active = true;
        skin.BodyRenderer.enabled = false;

        var rig = rigs[shown];
        Quaternion camRot = SoulSpriteBillboard.ViewRotation();
        roots[shown].SetPositionAndRotation(transform.position + camRot * Vector3.up * rig.BottomBelowRoot, camRot);

        var motion = swingLeft > 0f ? SoulPlayerBoneRig.Motion.Attack
            : avatar != null && avatar.IsMoving ? SoulPlayerBoneRig.Motion.Walk
            : SoulPlayerBoneRig.Motion.Idle;
        if (!motionSet || rig.CurrentMotion != motion)
        {
            rig.CurrentMotion = motion;
            motionSet = true;
        }
    }

    private void HideShown()
    {
        if (shown < 0) return;
        if (roots[shown] != null) roots[shown].gameObject.SetActive(false);
        shown = -1;
        motionSet = false;
    }

    private void OnLightSwung()
    {
        swingLeft = LightAttackSeconds;
        if (active && shown >= 0 && rigs[shown] != null)
        {
            rigs[shown].CurrentMotion = SoulPlayerBoneRig.Motion.Attack;
            motionSet = true;
        }
    }
}
