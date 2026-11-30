using UnityEngine;

/// <summary>
/// 방향별 대기 1장(Idle/*_01)에 심는 뼈 위치. 픽셀 좌표는 텍스처 왼쪽 위가 0이다.
/// South는 손 소켓·부위 사각형이 따로 튜닝되어 있어 이 표를 쓰지 않는다.
/// 나머지 7방향은 그 그림의 불투명 박스에 정면과 같은 신체 비율을 올려 관절을 잡는다.
/// 지팡이는 그림에 그대로 두고, 바깥쪽 띠를 지팡이 팔에 묶어 휘두른다.
/// </summary>
public sealed class SoulPlayerBoneLayout
{
    public const int Count = 8;
    public const int SouthIndex = 6;

    public static readonly string[] Names =
    {
        "East", "NorthEast", "North", "NorthWest", "West", "SouthWest", "South", "SouthEast"
    };

    public string Name { get; private set; }
    public Vector2[] Joints { get; private set; }
    public float CenterColumn { get; private set; }
    public float FootRow { get; private set; }
    public SoulPlayerBoneRig.Bone WandArm { get; private set; }
    public float LegStridePx { get; private set; }
    /// <summary>정면 튜닝은 1. 키가 다른 그림은 키/56 으로 부위 경계를 늘린다.</summary>
    public float PixelScale { get; private set; } = 1f;
    public bool AttachWand => false;

    /// <summary>South(6)는 null. 호출측이 기존 정면 리그를 만든다.</summary>
    public static SoulPlayerBoneLayout For(int octant)
    {
        switch (octant)
        {
            case 0: return Make("East", 26f, 59f, SoulPlayerBoneRig.Bone.ArmR, 2.5f,
                J(26, 59), J(26, 44), J(26, 36), J(26, 28), J(26, 12), J(16, 24), J(35, 24), J(20, 30), J(31, 30), J(22, 48), J(29, 48));
            case 1: return Make("NorthEast", 30f, 59f, SoulPlayerBoneRig.Bone.ArmR, 1.5f,
                J(30, 59), J(30, 44), J(30, 36), J(30, 28), J(30, 12), J(18, 24), J(43, 24), J(23, 30), J(38, 30), J(26, 48), J(35, 48));
            case 2: return Make("North", 32f, 56f, SoulPlayerBoneRig.Bone.ArmL, 0f,
                J(32, 56), J(32, 41), J(32, 33), J(32, 25), J(32, 9), J(23, 21), J(40, 21), J(26, 27), J(37, 27), J(28, 45), J(35, 45));
            case 3: return Make("NorthWest", 32f, 57f, SoulPlayerBoneRig.Bone.ArmL, 1.5f,
                J(32, 57), J(32, 42), J(32, 34), J(32, 26), J(32, 10), J(23, 22), J(42, 22), J(26, 28), J(38, 28), J(29, 46), J(36, 46));
            case 4: return Make("West", 36f, 57f, SoulPlayerBoneRig.Bone.ArmL, 2.5f,
                J(36, 57), J(36, 42), J(36, 34), J(36, 26), J(36, 10), J(27, 22), J(44, 22), J(30, 28), J(41, 28), J(32, 46), J(39, 46));
            case 5: return Make("SouthWest", 32f, 59f, SoulPlayerBoneRig.Bone.ArmL, 1.5f,
                J(32, 59), J(32, 44), J(32, 36), J(32, 28), J(32, 12), J(20, 24), J(45, 24), J(25, 30), J(40, 30), J(28, 48), J(37, 48));
            case 7: return Make("SouthEast", 26f, 58f, SoulPlayerBoneRig.Bone.ArmL, 1.5f,
                J(26, 58), J(26, 43), J(26, 35), J(26, 27), J(26, 11), J(16, 23), J(36, 23), J(20, 29), J(32, 29), J(22, 47), J(30, 47));
            default: return null;
        }
    }

    static Vector2 J(float x, float y) => new Vector2(x, y);

    /// <summary>불투명 박스(텍스처 왼쪽 위가 0)로 관절을 만든다. 키 56px 인 정면 비율을 그 그림 높이에 맞춘다.</summary>
    public static SoulPlayerBoneLayout FromBounds(string name, float minX, float minY, float maxX, float maxY, SoulPlayerBoneRig.Bone wandArm, float stride)
    {
        float cx = Mathf.Round((minX + maxX) * 0.5f);
        float foot = Mathf.Round(maxY);
        float half = Mathf.Max(8f, (maxX - minX) * 0.5f);
        float widthScale = half / 22f;
        float height = Mathf.Max(8f, maxY - minY);
        float k = height / 56f;
        float maxAbove = Mathf.Max(4f, foot - minY);
        float Above(float pixels) => Mathf.Min(pixels * k, maxAbove);
        Vector2 P(float dx, float above) => new Vector2(Mathf.Round(cx + dx * widthScale), Mathf.Round(foot - above));
        var layout = Make(name, cx, foot, wandArm, stride,
            P(0f, 0f), P(0f, Above(15f)), P(0f, Above(23f)), P(0f, Above(31f)), P(0f, Above(47f)),
            P(-13f, Above(35f)), P(13f, Above(35f)), P(-8f, Above(29f)), P(8f, Above(29f)), P(-5f, Above(11f)), P(5f, Above(11f)));
        layout.PixelScale = Mathf.Max(0.75f, k);
        return layout;
    }

    static SoulPlayerBoneLayout Make(string name, float center, float foot, SoulPlayerBoneRig.Bone wandArm, float stride, params Vector2[] joints)
    {
        return new SoulPlayerBoneLayout
        {
            Name = name,
            CenterColumn = center,
            FootRow = foot,
            WandArm = wandArm,
            LegStridePx = stride,
            Joints = joints
        };
    }

    /// <summary>텍스처 픽셀 → 뼈. 머리는 가운데, 지팡이 팔은 머리카락 바깥 띠, 다리는 엉덩이 아래.</summary>
    public SoulPlayerBoneRig.Bone Pick(int x, int y)
    {
        var hips = Joints[(int)SoulPlayerBoneRig.Bone.Hips];
        var head = Joints[(int)SoulPlayerBoneRig.Bone.Head];
        var bow = Joints[(int)SoulPlayerBoneRig.Bone.Bow];
        var hairL = Joints[(int)SoulPlayerBoneRig.Bone.HairL];
        var hairR = Joints[(int)SoulPlayerBoneRig.Bone.HairR];
        var armL = Joints[(int)SoulPlayerBoneRig.Bone.ArmL];
        var armR = Joints[(int)SoulPlayerBoneRig.Bone.ArmR];

        float unit = Mathf.Max(0.75f, PixelScale);
        if (y <= bow.y + 3f * unit) return SoulPlayerBoneRig.Bone.Bow;
        if (y <= head.y + 6f * unit && x > hairL.x && x < hairR.x) return SoulPlayerBoneRig.Bone.Head;

        bool wandRight = WandArm == SoulPlayerBoneRig.Bone.ArmR;
        float sleeveY = (wandRight ? armR.y : armL.y) - 2f * unit;
        if (y >= sleeveY && wandRight && x >= hairR.x) return SoulPlayerBoneRig.Bone.ArmR;
        if (y >= sleeveY && !wandRight && x <= hairL.x) return SoulPlayerBoneRig.Bone.ArmL;

        if (y < armL.y && (x <= hairL.x || x >= hairR.x))
            return x <= CenterColumn ? SoulPlayerBoneRig.Bone.HairL : SoulPlayerBoneRig.Bone.HairR;

        float armReach = 8f * unit;
        if (Near(x, y, armL, armReach) && Dist(x, y, armL) <= Dist(x, y, armR)) return SoulPlayerBoneRig.Bone.ArmL;
        if (Near(x, y, armR, armReach)) return SoulPlayerBoneRig.Bone.ArmR;

        float legY = (hips.y + FootRow) * 0.5f;
        if (y >= legY) return x < CenterColumn ? SoulPlayerBoneRig.Bone.LegL : SoulPlayerBoneRig.Bone.LegR;
        if (y >= hips.y) return SoulPlayerBoneRig.Bone.Hips;
        return SoulPlayerBoneRig.Bone.Spine;
    }

    static bool Near(int x, int y, Vector2 joint, float radius) => Dist(x, y, joint) <= radius;
    static float Dist(int x, int y, Vector2 joint)
    {
        float dx = x - joint.x;
        float dy = y - joint.y;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }
}
