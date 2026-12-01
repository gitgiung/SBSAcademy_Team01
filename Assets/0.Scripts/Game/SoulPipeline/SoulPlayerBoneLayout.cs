using UnityEngine;

/// <summary>
/// 방향별 대기 1장(Idle/*_01)에 심는 뼈 위치. 픽셀 좌표는 텍스처 왼쪽 위가 0이다.
/// South는 손 소켓·부위 사각형이 따로 튜닝되어 있어 이 표를 쓰지 않는다.
/// 플레이어 7방향은 그 그림의 불투명 박스에 정면과 같은 신체 비율을 올린다.
/// 보스·잡몹은 마법소녀 비율 대신 그 장 실루엣(머리·허리·팔)으로 관절을 잡는다.
/// 별이 몸에서 떨어진 East·NorthEast·SouthWest만 손 소켓 칸을 가진다. 나머지는 그린 지팡이를 팔이 움직인다.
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
    /// <summary>Idle PNG에서 잰 손 소켓. 보스·잡몹과, 별이 몸에 붙은 방향은 없다.</summary>
    public bool HasWandSocket { get; private set; }
    public Vector2 WandGrip { get; private set; }
    public Vector2 WandTip { get; private set; }
    public int EraseMinX { get; private set; }
    public int EraseMinY { get; private set; }
    public int EraseMaxX { get; private set; }
    public int EraseMaxY { get; private set; }
    /// <summary>별 칸 밖에 남은 자루 픽셀. x,y가 번갈아 있다. 분홍 옷은 지우지 않는다.</summary>
    public int[] ExtraErase { get; private set; }
    /// <summary>보스·잡몹. 허리 너비 밖의 팔만 팔 뼈에 두고 배는 몸통에 남긴다.</summary>
    public bool Silhouette { get; private set; }
    public float BodyTop { get; private set; }
    public float BodyHeight { get; private set; }
    public float TorsoHalf { get; private set; }

    /// <summary>South(6)는 null. 호출측이 기존 정면 리그를 만든다.</summary>
    public static SoulPlayerBoneLayout For(int octant)
    {
        switch (octant)
        {
            case 0: return Make("East", 26f, 59f, SoulPlayerBoneRig.Bone.ArmR, 2.5f,
                J(26, 59), J(26, 44), J(26, 36), J(26, 28), J(26, 12), J(16, 24), J(35, 24), J(20, 30), J(31, 30), J(22, 48), J(29, 48))
                .WithWand(new Vector2(30.5f, 42.5f), new Vector2(36.5f, 48.5f), 34, 46, 39, 51,
                    31, 43, 32, 43, 31, 45, 32, 45, 33, 44, 33, 45, 30, 45, 31, 46);
            case 1: return Make("NorthEast", 30f, 59f, SoulPlayerBoneRig.Bone.ArmR, 1.5f,
                J(30, 59), J(30, 44), J(30, 36), J(30, 28), J(30, 12), J(18, 24), J(43, 24), J(23, 30), J(38, 30), J(26, 48), J(35, 48))
                .WithWand(new Vector2(43f, 44.5f), new Vector2(49f, 50.5f), 47, 48, 51, 53,
                    41, 44, 42, 44);
            case 2: return Make("North", 32f, 56f, SoulPlayerBoneRig.Bone.ArmL, 0f,
                J(32, 56), J(32, 41), J(32, 33), J(32, 25), J(32, 9), J(23, 21), J(40, 21), J(26, 27), J(37, 27), J(28, 45), J(35, 45));
            case 3: return Make("NorthWest", 32f, 57f, SoulPlayerBoneRig.Bone.ArmL, 1.5f,
                J(32, 57), J(32, 42), J(32, 34), J(32, 26), J(32, 10), J(23, 22), J(42, 22), J(26, 28), J(38, 28), J(29, 46), J(36, 46));
            case 4: return Make("West", 36f, 57f, SoulPlayerBoneRig.Bone.ArmL, 2.5f,
                J(36, 57), J(36, 42), J(36, 34), J(36, 26), J(36, 10), J(27, 22), J(44, 22), J(30, 28), J(41, 28), J(32, 46), J(39, 46));
            case 5: return Make("SouthWest", 32f, 59f, SoulPlayerBoneRig.Bone.ArmL, 1.5f,
                J(32, 59), J(32, 44), J(32, 36), J(32, 28), J(32, 12), J(20, 24), J(45, 24), J(25, 30), J(40, 30), J(28, 48), J(37, 48))
                .WithWand(new Vector2(19.6f, 40.2f), new Vector2(13.6f, 46.2f), 10, 43, 17, 49);
            case 7: return Make("SouthEast", 26f, 58f, SoulPlayerBoneRig.Bone.ArmL, 1.5f,
                J(26, 58), J(26, 43), J(26, 35), J(26, 27), J(26, 11), J(16, 23), J(36, 23), J(20, 29), J(32, 29), J(22, 47), J(30, 47));
            default: return null;
        }
    }

    static Vector2 J(float x, float y) => new Vector2(x, y);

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

    SoulPlayerBoneLayout WithWand(Vector2 grip, Vector2 tip, int minX, int minY, int maxX, int maxY, params int[] extraErase)
    {
        HasWandSocket = true;
        WandGrip = grip;
        WandTip = tip;
        EraseMinX = minX;
        EraseMinY = minY;
        EraseMaxX = maxX;
        EraseMaxY = maxY;
        ExtraErase = extraErase != null && extraErase.Length >= 2 ? extraErase : null;
        return this;
    }

    /// <summary>복사된 텍스처(아래가 y=0)와 스프라이트 칸으로 머리·허리·팔을 잡는다. 픽셀이 없으면 null.</summary>
    public static SoulPlayerBoneLayout FromCopiedTexture(string name, Color32[] pixels, int width, int height, Rect rect, SoulPlayerBoneRig.Bone wandArm, float stride)
    {
        if (pixels == null || width < 2 || height < 2) return null;
        int x0 = Mathf.RoundToInt(rect.x);
        int y0 = Mathf.RoundToInt(rect.y);
        int rectW = Mathf.RoundToInt(rect.width);
        int rectH = Mathf.RoundToInt(rect.height);
        var left = new int[height];
        var right = new int[height];
        for (int i = 0; i < height; i++) left[i] = -1;
        int top = height;
        int bot = -1;
        for (int cy = 0; cy < rectH; cy++)
        for (int cx = 0; cx < rectW; cx++)
        {
            int col = x0 + cx;
            int row = y0 + cy;
            if (col < 0 || row < 0 || col >= width || row >= height) continue;
            if (pixels[row * width + col].a <= 40) continue;
            int y = height - 1 - row;
            if (left[y] < 0 || col < left[y]) left[y] = col;
            if (col > right[y]) right[y] = col;
            if (y < top) top = y;
            if (y > bot) bot = y;
        }
        int bodyH = bot - top;
        if (bodyH < 8) return null;

        int RowWidth(int y) => right[y] - left[y];
        int shoulder = -1;
        int shoulderW = -1;
        for (int y = top + Mathf.RoundToInt(0.30f * bodyH); y <= top + Mathf.RoundToInt(0.52f * bodyH); y++)
        {
            if (y < 0 || y >= height || left[y] < 0) continue;
            int w = RowWidth(y);
            if (w > shoulderW) { shoulderW = w; shoulder = y; }
        }
        if (shoulder < 0) return null;

        int armEnd = shoulder + Mathf.Max(2, Mathf.RoundToInt(0.12f * bodyH));
        for (int y = shoulder + 1; y <= top + Mathf.RoundToInt(0.70f * bodyH) && y < height; y++)
        {
            if (left[y] < 0) continue;
            if (shoulderW - RowWidth(y) >= 10) { armEnd = y; break; }
        }

        int hipStart = Mathf.Max(armEnd + 2, top + Mathf.RoundToInt(0.62f * bodyH));
        int hipEnd = Mathf.Min(bot - 4, top + Mathf.RoundToInt(0.82f * bodyH));
        int hip = -1;
        int hipW = int.MaxValue;
        for (int y = hipStart; y <= hipEnd; y++)
        {
            if (y < 0 || y >= height || left[y] < 0) continue;
            int w = RowWidth(y);
            if (w < hipW) { hipW = w; hip = y; }
        }
        if (hip < 0)
        {
            hip = Mathf.Clamp(top + Mathf.RoundToInt(0.72f * bodyH), 0, height - 1);
            while (hip > top && left[hip] < 0) hip--;
            if (left[hip] < 0) return null;
            hipW = RowWidth(hip);
        }

        float centerX = (left[hip] + right[hip]) * 0.5f;
        float half = Mathf.Max(4f, hipW * 0.5f * 1.35f);
        float sx = 0f, sy = 0f;
        int count = 0;
        int hairLeft = width;
        int hairRight = 0;
        int headLimit = top + Mathf.RoundToInt(0.22f * bodyH);
        for (int y = top; y <= headLimit && y < height; y++)
        {
            if (left[y] < 0) continue;
            if (left[y] < hairLeft) hairLeft = left[y];
            if (right[y] > hairRight) hairRight = right[y];
            for (int x = left[y]; x <= right[y]; x++)
            {
                int unityY = height - 1 - y;
                if (pixels[unityY * width + x].a <= 40) continue;
                sx += x;
                sy += y;
                count++;
            }
        }
        if (count < 4) return null;
        float headX = sx / count;
        float headY = sy / count;
        // 관절은 주먹 끝이 아니라 몸통과 팔이 만나는 어깨에 둔다. 주먹이 어깨를 축으로 돈다.
        int armLx = Mathf.Clamp(Mathf.RoundToInt(centerX - half), 0, width - 1);
        int armRx = Mathf.Clamp(Mathf.RoundToInt(centerX + half), 0, width - 1);
        float legY = (hip + bot) * 0.5f;
        var layout = Make(name, centerX, bot, wandArm, stride,
            new Vector2(centerX, bot),
            new Vector2(centerX, hip),
            new Vector2(centerX, (headY + hip) * 0.5f),
            new Vector2(headX, headY),
            new Vector2(headX, top + 1f),
            new Vector2(hairLeft + 1f, headY),
            new Vector2(hairRight - 1f, headY),
            new Vector2(armLx, shoulder),
            new Vector2(armRx, shoulder),
            new Vector2(centerX - half * 0.4f, legY),
            new Vector2(centerX + half * 0.4f, legY));
        layout.Silhouette = true;
        layout.BodyTop = top;
        layout.BodyHeight = bodyH;
        layout.TorsoHalf = half;
        layout.PixelScale = Mathf.Max(0.75f, bodyH / 56f);
        return layout;
    }

    /// <summary>텍스처 픽셀 → 뼈. 머리는 가운데, 지팡이 팔은 머리카락 바깥 띠, 다리는 엉덩이 아래.</summary>
    public SoulPlayerBoneRig.Bone Pick(int x, int y)
    {
        if (Silhouette) return PickSilhouette(x, y);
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
        // 소매만 팔이다. 그 아래 치마까지 팔에 넣으면 공격 때 몸통이 따라 늘어난다.
        float armLow = Mathf.Max(armL.y, armR.y) + 16f * unit;
        if (y >= sleeveY && y <= armLow && wandRight && x >= hairR.x) return SoulPlayerBoneRig.Bone.ArmR;
        if (y >= sleeveY && y <= armLow && !wandRight && x <= hairL.x) return SoulPlayerBoneRig.Bone.ArmL;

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

    /// <summary>허리보다 바깥으로 나온 픽셀만 팔이다. 배·가슴은 몸통에 남긴다.</summary>
    SoulPlayerBoneRig.Bone PickSilhouette(int x, int y)
    {
        float unit = Mathf.Max(0.75f, PixelScale);
        var bow = Joints[(int)SoulPlayerBoneRig.Bone.Bow];
        var hairL = Joints[(int)SoulPlayerBoneRig.Bone.HairL];
        var hairR = Joints[(int)SoulPlayerBoneRig.Bone.HairR];
        var armL = Joints[(int)SoulPlayerBoneRig.Bone.ArmL];
        var hips = Joints[(int)SoulPlayerBoneRig.Bone.Hips];
        var spine = Joints[(int)SoulPlayerBoneRig.Bone.Spine];
        var legL = Joints[(int)SoulPlayerBoneRig.Bone.LegL];
        var legR = Joints[(int)SoulPlayerBoneRig.Bone.LegR];
        float left = CenterColumn - TorsoHalf;
        float right = CenterColumn + TorsoHalf;

        if (y <= bow.y + 2f * unit)
        {
            if (x < hairL.x) return SoulPlayerBoneRig.Bone.HairL;
            if (x > hairR.x) return SoulPlayerBoneRig.Bone.HairR;
            return SoulPlayerBoneRig.Bone.Head;
        }
        if (y < armL.y - unit)
        {
            if (x < hairL.x) return SoulPlayerBoneRig.Bone.HairL;
            if (x > hairR.x) return SoulPlayerBoneRig.Bone.HairR;
            return SoulPlayerBoneRig.Bone.Head;
        }
        if (y >= hips.y)
        {
            if (x < left && Dist(x, y, armL) + 4f < Dist(x, y, legL)) return SoulPlayerBoneRig.Bone.ArmL;
            if (x > right && Dist(x, y, Joints[(int)SoulPlayerBoneRig.Bone.ArmR]) + 4f < Dist(x, y, legR)) return SoulPlayerBoneRig.Bone.ArmR;
            return x < CenterColumn ? SoulPlayerBoneRig.Bone.LegL : SoulPlayerBoneRig.Bone.LegR;
        }
        if (x < left) return SoulPlayerBoneRig.Bone.ArmL;
        if (x > right) return SoulPlayerBoneRig.Bone.ArmR;
        if (y >= (hips.y + spine.y) * 0.5f) return SoulPlayerBoneRig.Bone.Hips;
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
