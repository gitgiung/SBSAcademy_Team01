using UnityEngine;

/// <summary>
/// 방향별 대기 스프라이트 한 장을 실루엣 뼈로 세워 대기·걷기·휘두르기를 만든다.
/// 원본 프레임 애니메이터는 호출측이 숨긴 채 그대로 돌리고, 이 컴포넌트는 보이는 메시만 바꾼다.
/// </summary>
[DisallowMultipleComponent]
public sealed class SoulActorBoneView : MonoBehaviour
{
    private readonly Transform[] roots = new Transform[SoulPlayerBoneLayout.Count];
    private readonly SoulPlayerBoneRig[] rigs = new SoulPlayerBoneRig[SoulPlayerBoneLayout.Count];
    private int shown = -1;

    public bool Active => shown >= 0 && rigs[shown] != null;
    public string DirectionName => Active ? rigs[shown].DirectionName : "";
    public SoulPlayerBoneRig.Motion CurrentMotion => Active ? rigs[shown].CurrentMotion : SoulPlayerBoneRig.Motion.Idle;

    /// <summary>스프라이트가 하나라도 있으면 붙인다. 불투명 픽셀이 없는 방향은 빠진다.</summary>
    public static SoulActorBoneView Attach(Transform host, Sprite[] sprites, float scale, float timeOffset)
    {
        if (host == null || sprites == null) return null;
        var view = host.GetComponent<SoulActorBoneView>();
        if (view != null) return view;
        view = host.gameObject.AddComponent<SoulActorBoneView>();
        int built = 0;
        for (int i = 0; i < SoulPlayerBoneLayout.Count && i < sprites.Length; i++)
        {
            Sprite sprite = sprites[i];
            if (sprite == null || !TryOpaqueBounds(sprite, out float minX, out float minY, out float maxX, out float maxY))
                continue;
            var layout = SoulPlayerBoneLayout.FromBounds(
                SoulPlayerBoneLayout.Names[i], minX, minY, maxX, maxY, LeadArm(i), Stride(i));
            var root = new GameObject("ActorBone_" + SoulPlayerBoneLayout.Names[i]).transform;
            root.SetParent(host, false);
            var rig = SoulPlayerBoneRig.Create(root, sprite, scale, layout);
            if (rig == null)
            {
                Destroy(root.gameObject);
                continue;
            }
            rig.FitPoseToHeight(maxY - minY);
            rig.MotionTimeOffset = timeOffset;
            rig.AttackDuration = SoulPlayerBoneRig.AttackCycleSeconds;
            view.roots[i] = root;
            view.rigs[i] = rig;
            built++;
        }
        if (built == 0)
        {
            Destroy(view);
            return null;
        }
        view.SetAllActive(false);
        return view;
    }

    public void SetAllActive(bool value)
    {
        for (int i = 0; i < roots.Length; i++)
            if (roots[i] != null) roots[i].gameObject.SetActive(value);
        if (!value) shown = -1;
    }

    /// <summary>이 방향 뼈를 바닥에 붙이고 동작을 맞춘다. 스프라이트가 없으면 false.</summary>
    public bool Present(int octant, Vector3 worldFeet, SoulPlayerBoneRig.Motion motion, float attackSeconds, bool hold)
    {
        if (octant < 0 || octant >= rigs.Length || rigs[octant] == null)
        {
            SetAllActive(false);
            return false;
        }
        if (shown != octant)
        {
            if (shown >= 0 && roots[shown] != null) roots[shown].gameObject.SetActive(false);
            shown = octant;
            roots[shown].gameObject.SetActive(true);
        }
        var rig = rigs[shown];
        rig.HoldPose = hold;
        if (!hold && rig.CurrentMotion != motion)
        {
            if (motion == SoulPlayerBoneRig.Motion.Attack)
                rig.AttackDuration = Mathf.Max(0.05f, attackSeconds);
            rig.CurrentMotion = motion;
        }
        Quaternion camRot = SoulSpriteBillboard.ViewRotation();
        roots[shown].SetPositionAndRotation(worldFeet + camRot * Vector3.up * rig.BottomBelowRoot, camRot);
        return true;
    }

    private void OnDestroy()
    {
        for (int i = 0; i < roots.Length; i++)
            if (roots[i] != null) Destroy(roots[i].gameObject);
    }

    static SoulPlayerBoneRig.Bone LeadArm(int octant)
    {
        return octant == 0 || octant == 1 || octant == 7
            ? SoulPlayerBoneRig.Bone.ArmR
            : SoulPlayerBoneRig.Bone.ArmL;
    }

    static float Stride(int octant)
    {
        if (octant == 2 || octant == SoulPlayerBoneLayout.SouthIndex) return 0f;
        return octant % 2 == 0 ? 2.5f : 1.5f;
    }

    static bool TryOpaqueBounds(Sprite sprite, out float minX, out float minY, out float maxX, out float maxY)
    {
        minX = minY = maxX = maxY = 0f;
        Texture2D source = sprite.texture;
        if (source == null) return false;
        Texture2D copy = CopyTexture(source);
        if (copy == null) return false;
        Color32[] pixels = copy.GetPixels32();
        int width = copy.width;
        int height = copy.height;
        Destroy(copy);

        int x0 = Mathf.RoundToInt(sprite.rect.x);
        int y0 = Mathf.RoundToInt(sprite.rect.y);
        int rectW = Mathf.RoundToInt(sprite.rect.width);
        int rectH = Mathf.RoundToInt(sprite.rect.height);
        bool any = false;
        for (int cy = 0; cy < rectH; cy++)
        for (int cx = 0; cx < rectW; cx++)
        {
            int col = x0 + cx;
            int row = y0 + cy;
            if (col < 0 || row < 0 || col >= width || row >= height) continue;
            if (pixels[row * width + col].a < 8) continue;
            float top = height - 1 - row;
            if (!any)
            {
                any = true;
                minX = maxX = col;
                minY = maxY = top;
            }
            else
            {
                if (col < minX) minX = col;
                if (col > maxX) maxX = col;
                if (top < minY) minY = top;
                if (top > maxY) maxY = top;
            }
        }
        return any && maxX > minX && maxY > minY;
    }

    static Texture2D CopyTexture(Texture2D source)
    {
        var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        Graphics.Blit(source, rt);
        RenderTexture.active = rt;
        var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = source.name + "_Bounds"
        };
        copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        copy.Apply(false, false);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return copy;
    }
}
