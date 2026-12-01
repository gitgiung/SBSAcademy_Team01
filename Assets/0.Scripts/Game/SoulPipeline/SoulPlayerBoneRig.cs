using Unity.Collections;
using UnityEngine;

/// <summary>
/// 2D 뼈대 리깅. 대기 스프라이트 한 장을 픽셀 격자 메시로 만들고 뼈 11개로 대기·걷기·공격을 만든다.
/// 레이아웃이 없으면 정면(Idle/south_01) 튜닝을 쓴다. 지팡이 그림은 지우고 ArmL 손 소켓에 3D 지팡이를 붙인다.
/// 다른 방향은 <see cref="SoulPlayerBoneLayout"/>의 관절로 같은 메시를 만든다. 원본 그림·meta는 수정하지 않는다.
/// </summary>
public sealed class SoulPlayerBoneRig : MonoBehaviour
{
    public enum Motion { Idle, Walk, Attack }
    public enum Bone { Root, Hips, Spine, Head, Bow, HairL, HairR, ArmL, ArmR, LegL, LegR }

    public const int BoneCount = 11;
    public const float AttackCycleSeconds = 1.1f;
    const float FootRow = 57f;
    const float CenterColumn = 32f;
    const int SmoothPasses = 4;
    /// <summary>공격 휘두름 중 팔(몸통 메시)이 맡는 몫. 나머지는 3D 지팡이 소켓이 돈다.</summary>
    const float ArmShareOfSwing = 0.35f;
    // 화면 왼쪽(캐릭터 오른손) 지팡이 그립·끝. south_01 전용.
    static readonly Vector2 WandGripPixel = new Vector2(16f, 41f);
    static readonly Vector2 WandTipPixel = new Vector2(10f, 48f);

    static readonly Vector2[] Joints =
    {
        new Vector2(32, 57), new Vector2(32, 42), new Vector2(32, 34), new Vector2(32, 26), new Vector2(32, 10),
        new Vector2(19, 22), new Vector2(45, 22), new Vector2(24, 28), new Vector2(40, 28),
        new Vector2(27, 46), new Vector2(37, 46),
    };
    static readonly int[] Parents = { -1, 0, 1, 2, 3, 3, 3, 2, 2, 0, 0 };

    [SerializeField] private Motion motion = Motion.Idle;
    [Tooltip("이동량을 1픽셀 단위로 끊어 픽셀아트처럼 보이게 한다(회전은 그대로)")]
    [SerializeField] private bool pixelSnap = true;
    [Tooltip("스프라이트 지팡이를 지우고 손 소켓에 3D 지팡이를 붙인다")]
    [SerializeField] private bool attachWandProp = true;
    [Header("Walk (정면, 픽셀·도)")]
    [Tooltip("한 걸음 주기(초). 작을수록 빠름")]
    [SerializeField] private float walkCycleSeconds = 0.7f;
    [Tooltip("체중 좌우 이동(픽셀). 이전 소진폭=1")]
    [SerializeField] private float walkHipSwayPx = 1.5f;
    [Tooltip("발 디딜 때 몸 출렁임 깊이(픽셀). 이전 소진폭=1")]
    [SerializeField] private float walkHipBobPx = 1.25f;
    [Tooltip("체중 이동에 따른 엉덩이 기울기(도). 이전 소진폭=1")]
    [SerializeField] private float walkHipTiltDeg = 1.5f;
    [Tooltip("든 발의 들림 높이(픽셀). 이전 소진폭=2")]
    [SerializeField] private float walkFootLiftPx = 3f;
    [Tooltip("팔 앞뒤 상하 이동(픽셀). 이전 소진폭=1")]
    [SerializeField] private float walkArmBobPx = 1.25f;
    [Tooltip("발 디딜 때 팔이 바깥으로 벌어지는 각도(도). 이전 소진폭=6, 찌그러짐≈12")]
    [SerializeField] private float walkArmSpreadDeg = 7.5f;
    [Tooltip("체중 쪽으로 팔이 살짝 쏠리는 각도(도). 이전 소진폭=2")]
    [SerializeField] private float walkArmBiasDeg = 2.5f;
    [Tooltip("머리 좌우 기울기(도). 이전 소진폭=1")]
    [SerializeField] private float walkHeadTiltDeg = 1.5f;
    [Tooltip("리본·쌍갈래 지연 흔들림(도). 이전 소진폭=3, 찌그러짐≈7")]
    [SerializeField] private float walkHairLagDeg = 3.5f;

    Transform[] bones;
    Vector3[] restPositions;
    SkinnedMeshRenderer skinned;
    Mesh mesh;
    Material material;
    Texture2D ownedTexture;
    Texture2D wandTexture;
    Material wandMaterial;
    Transform handSocket;
    Transform wandRoot;
    Transform wandTip;
    float pixelSize;
    int columns;
    int rows;
    int firstColumn;
    int firstRow;
    float startTime;
    int erasedWandPixels;
    float attackDuration = AttackCycleSeconds;
    float originColumn = CenterColumn;
    float originRow = FootRow;
    Vector2 gripPixel = WandGripPixel;
    Vector2 tipPixel = WandTipPixel;
    Bone wandArm = Bone.ArmL;
    float legStridePx;
    float poseScale = 1f;
    float motionTimeOffset;
    bool holdPose;
    SoulPlayerBoneLayout layout;

    public Motion CurrentMotion { get => motion; set { motion = value; startTime = Time.time; } }
    public bool PixelSnap { get => pixelSnap; set => pixelSnap = value; }
    public Transform[] Bones => bones;
    public SkinnedMeshRenderer Skinned => skinned;
    public Mesh SourceMesh => mesh;
    public float PixelSize => pixelSize;
    public Transform HandSocket => handSocket;
    public Transform WandRoot => wandRoot;
    public Transform WandTip => wandTip;
    public int ErasedWandPixels => erasedWandPixels;
    /// <summary>공격 한 번(AttackCycleSeconds 분량의 동작)을 실제로 재생하는 시간(초). 본게임 휘두르기 길이에 맞출 때 쓴다.</summary>
    public float AttackDuration { get => attackDuration; set => attackDuration = Mathf.Max(0.05f, value); }
    /// <summary>발 위치(Root 뼈대)에서 그림 맨 아래까지 내려간 거리(유닛). 원본 스프라이트처럼 바닥에 맞출 때 올려 준다.</summary>
    public float BottomBelowRoot => Mathf.Max(0f, (firstRow + rows - originRow) * pixelSize);
    /// <summary>이 리그가 만든 방향. 정면 튜닝은 South.</summary>
    public string DirectionName => layout == null ? "South" : layout.Name;
    /// <summary>보스·잡몹처럼 그 그림의 머리·허리로 관절을 잡았는지.</summary>
    public bool UsesSilhouette => layout != null && layout.Silhouette;
    /// <summary>머리 관절이 몸 맨 위에서 얼마나 아래인지. 0이면 정수리, 1이면 발.</summary>
    public float HeadFromTopShare
    {
        get
        {
            if (layout == null || layout.BodyHeight <= 1f) return 1f;
            return (layout.Joints[(int)Bone.Head].y - layout.BodyTop) / layout.BodyHeight;
        }
    }
    /// <summary>같은 동작이라도 개체마다 박자가 어긋나게 한다.</summary>
    public float MotionTimeOffset { get => motionTimeOffset; set => motionTimeOffset = value; }
    /// <summary>참이면 마지막 자세를 유지한다. 사망 정지에 쓴다.</summary>
    public bool HoldPose { get => holdPose; set => holdPose = value; }

    public static SoulPlayerBoneRig Create(Transform parent, Sprite sprite, float scale, bool attachWand = true)
    {
        if (sprite == null) return null;
        var go = new GameObject("BoneRigBody");
        go.transform.SetParent(parent, false);
        var rig = go.AddComponent<SoulPlayerBoneRig>();
        rig.attachWandProp = attachWand;
        rig.Build(sprite, scale);
        return rig;
    }

    /// <summary>방향별 대기 1장. South 레이아웃은 받지 않는다.</summary>
    public static SoulPlayerBoneRig Create(Transform parent, Sprite sprite, float scale, SoulPlayerBoneLayout directionLayout)
    {
        if (sprite == null || directionLayout == null) return null;
        var go = new GameObject("BoneRigBody");
        go.transform.SetParent(parent, false);
        var rig = go.AddComponent<SoulPlayerBoneRig>();
        rig.layout = directionLayout;
        rig.attachWandProp = false;
        rig.wandArm = directionLayout.WandArm;
        rig.legStridePx = directionLayout.LegStridePx;
        rig.Build(sprite, scale);
        return rig;
    }

    /// <summary>걸음·숨쉬기의 픽셀 이동을 그림 키에 맞춘다. 56px(정면 대기)이면 1배. 각도는 그대로다.</summary>
    public void FitPoseToHeight(float heightPixels)
    {
        float k = Mathf.Clamp(heightPixels / 56f, 0.75f, 6f);
        poseScale = k;
        walkHipSwayPx *= k;
        walkHipBobPx *= k;
        walkFootLiftPx *= k;
        walkArmBobPx *= k;
        legStridePx *= k;
    }

    /// <summary>그림 픽셀(위가 0) 모서리 좌표의 정점 번호. 영역 밖이면 -1.</summary>
    public int VertexAt(int column, int row)
    {
        int cx = column - firstColumn;
        int cy = row - firstRow;
        if (cx < 0 || cy < 0 || cx > columns || cy > rows) return -1;
        return cy * (columns + 1) + cx;
    }

    void Build(Sprite sprite, float scale)
    {
        originColumn = layout == null ? CenterColumn : layout.CenterColumn;
        originRow = layout == null ? FootRow : layout.FootRow;
        pixelSize = scale / sprite.pixelsPerUnit;
        Texture2D source = sprite.texture;
        Rect rect = sprite.rect;
        columns = Mathf.RoundToInt(rect.width);
        rows = Mathf.RoundToInt(rect.height);
        firstColumn = Mathf.RoundToInt(rect.x);
        firstRow = source.height - Mathf.RoundToInt(rect.yMax);

        bones = new Transform[BoneCount];
        restPositions = new Vector3[BoneCount];
        for (int i = 0; i < BoneCount; i++)
        {
            var bone = new GameObject("Bone_" + (Bone)i).transform;
            bone.SetParent(i == 0 ? transform : bones[Parents[i]], false);
            Vector2 joint = layout == null ? Joints[i] : layout.Joints[i];
            Vector2 parentJoint = i == 0 ? Vector2.zero : (layout == null ? Joints[Parents[i]] : layout.Joints[Parents[i]]);
            Vector3 local = Local(joint) - (i == 0 ? Vector3.zero : Local(parentJoint));
            bone.localPosition = local;
            bones[i] = bone;
            restPositions[i] = local;
        }

        // 정면은 고정 칸. East·NorthEast·SouthWest는 Idle PNG에서 잰 별 칸만 지운다.
        // 압축된 GPU 색은 별 기준(r>235) 아래로 내려가 런타임 검색이 별을 놓친다.
        Texture2D pendingErase = null;
        int pendingCount = 0;
        if (layout != null && layout.HasWandSocket)
        {
            pendingErase = CopyTexture(source);
            pendingCount = EraseWandPixels(pendingErase, firstColumn, firstRow, columns, rows,
                layout.EraseMinX, layout.EraseMinY, layout.EraseMaxX, layout.EraseMaxY);
            pendingCount += EraseListedPixels(pendingErase, layout.ExtraErase, firstColumn, firstRow, columns, rows);
            if (pendingCount > 0)
            {
                gripPixel = layout.WandGrip;
                tipPixel = layout.WandTip;
                attachWandProp = true;
                wandArm = tipPixel.x >= originColumn ? Bone.ArmR : Bone.ArmL;
            }
            else if (pendingErase != null)
            {
                Destroy(pendingErase);
                pendingErase = null;
            }
        }

        // 정면은 ArmL 고정 좌표. 다른 방향은 별을 지운 뒤에만 그 팔에 소켓을 단다.
        if (attachWandProp)
        {
            Bone arm = layout == null ? Bone.ArmL : wandArm;
            Vector2 armJoint = layout == null ? Joints[(int)Bone.ArmL] : layout.Joints[(int)arm];
            handSocket = new GameObject("HandSocket").transform;
            handSocket.SetParent(bones[(int)arm], false);
            handSocket.localPosition = Local(gripPixel) - Local(armJoint);
            handSocket.localRotation = Quaternion.identity;
        }

        int vertexCount = (columns + 1) * (rows + 1);
        var vertices = new Vector3[vertexCount];
        var uvs = new Vector2[vertexCount];
        var colors = new Color32[vertexCount];
        Texture2D drawTexture = source;
        if (attachWandProp)
        {
            if (pendingErase != null)
            {
                ownedTexture = pendingErase;
                erasedWandPixels = pendingCount;
            }
            else
            {
                ownedTexture = CopyTexture(source);
                erasedWandPixels = EraseWandPixels(ownedTexture, firstColumn, firstRow, columns, rows);
            }
            drawTexture = ownedTexture;
        }

        for (int cy = 0; cy <= rows; cy++)
        for (int cx = 0; cx <= columns; cx++)
        {
            int col = firstColumn + cx;
            int row = firstRow + cy;
            int v = cy * (columns + 1) + cx;
            vertices[v] = Local(new Vector2(col, row));
            uvs[v] = new Vector2((float)col / drawTexture.width, (float)(drawTexture.height - row) / drawTexture.height);
            colors[v] = new Color32(255, 255, 255, 255);
        }

        var triangles = new int[columns * rows * 6];
        int t = 0;
        for (int cy = 0; cy < rows; cy++)
        for (int cx = 0; cx < columns; cx++)
        {
            int topLeft = cy * (columns + 1) + cx;
            int topRight = topLeft + 1;
            int bottomLeft = topLeft + columns + 1;
            int bottomRight = bottomLeft + 1;
            triangles[t++] = bottomLeft; triangles[t++] = topLeft; triangles[t++] = topRight;
            triangles[t++] = bottomLeft; triangles[t++] = topRight; triangles[t++] = bottomRight;
        }

        float[,] weights = BuildWeights(vertexCount);

        mesh = new Mesh { name = "SoulPlayerBoneRig" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors32 = colors;
        mesh.triangles = triangles;
        ApplyBoneWeights(mesh, weights, vertexCount);
        var bindposes = new Matrix4x4[BoneCount];
        for (int i = 0; i < BoneCount; i++)
            bindposes[i] = bones[i].worldToLocalMatrix * transform.localToWorldMatrix;
        mesh.bindposes = bindposes;
        mesh.RecalculateBounds();

        material = new Material(Shader.Find("Sprites/Default")) { mainTexture = drawTexture };
        skinned = gameObject.AddComponent<SkinnedMeshRenderer>();
        skinned.bones = bones;
        skinned.rootBone = bones[0];
        skinned.sharedMesh = mesh;
        skinned.sharedMaterial = material;
        skinned.quality = SkinQuality.Bone4;
        skinned.updateWhenOffscreen = true;
        skinned.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        skinned.receiveShadows = false;

        if (attachWandProp)
            CreateWandProp();
        startTime = Time.time;
    }

    void CreateWandProp()
    {
        Vector3 tipLocal = Local(tipPixel) - Local(gripPixel);
        float length = tipLocal.magnitude;
        const int shaftWidth = 3;
        const int handlePixels = 2;
        int lengthPixels = Mathf.Max(6, Mathf.RoundToInt(length / pixelSize));
        int textureHeight = lengthPixels + handlePixels + 1;

        wandRoot = new GameObject("AttachedWand").transform;
        wandRoot.SetParent(handSocket, false);
        wandRoot.localPosition = Vector3.zero;
        wandRoot.localRotation = Quaternion.FromToRotation(Vector3.up, tipLocal.normalized);

        // 몸 그림과 같은 픽셀 격자로 보이도록 점 필터 스프라이트처럼 그린 지팡이.
        wandTexture = BuildWandTexture(shaftWidth, textureHeight);
        wandMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = wandTexture };

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "WandPixels";
        Object.Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(wandRoot, false);
        float height = textureHeight * pixelSize;
        quad.transform.localScale = new Vector3(shaftWidth * pixelSize, height, 1f);
        quad.transform.localPosition = new Vector3(0f, height * 0.5f - handlePixels * pixelSize, -0.15f);
        var renderer = quad.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = wandMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingOrder = 20;

        wandTip = new GameObject("WandTipPoint").transform;
        wandTip.SetParent(wandRoot, false);
        wandTip.localPosition = new Vector3(0f, length, -0.15f);
    }

    /// <summary>폭 3픽셀 자루(윤곽 어두움·가운데 갈색)와 맨 위 3×3 금색 별 끝. 아래가 손잡이 쪽.</summary>
    static Texture2D BuildWandTexture(int width, int height)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "SoulWandPixels"
        };
        Color32 clear = new Color32(0, 0, 0, 0);
        Color32 outline = new Color32(0x3b, 0x20, 0x25, 255);
        Color32 wood = new Color32(0xb8, 0x7a, 0x3c, 255);
        Color32 gold = new Color32(0xfb, 0xbd, 0x63, 255);
        Color32 cream = new Color32(0xfd, 0xec, 0xab, 255);
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Color32 c;
            if (y >= height - 3)
                c = (x == 1 && y == height - 2) ? cream : gold;
            else
                c = x == 1 ? wood : outline;
            pixels[y * width + x] = c;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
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
            name = source.name + "_NoWand"
        };
        copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        copy.Apply(false, false);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return copy;
    }

    /// <summary>south_01 왼쪽 아래의 갈색 손잡이·노란 별 끝을 지운다. 분홍 옷·머리는 건드리지 않는다.</summary>
    public static int EraseWandPixels(Texture2D texture, int firstColumn, int firstRow, int columns, int rows)
        => EraseWandPixels(texture, firstColumn, firstRow, columns, rows, 8, 45, 13, 50);

    /// <summary>지정한 칸 안의 지팡이 색만 지운다. 분홍 옷·머리는 남긴다.</summary>
    public static int EraseWandPixels(Texture2D texture, int firstColumn, int firstRow, int columns, int rows, int minX, int minY, int maxX, int maxY)
    {
        int erased = 0;
        var pixels = texture.GetPixels32();
        int w = texture.width;
        int h = texture.height;
        for (int cy = 0; cy < rows; cy++)
        for (int cx = 0; cx < columns; cx++)
        {
            int col = firstColumn + cx;
            int row = firstRow + cy;
            if (col < minX || col > maxX || row < minY || row > maxY) continue;
            // ReadPixels 결과는 아래가 y=0.
            int texY = h - 1 - row;
            int i = texY * w + col;
            Color32 c = pixels[i];
            if (c.a < 8) continue;
            if (!LooksLikeWand(c)) continue;
            pixels[i] = new Color32(0, 0, 0, 0);
            erased++;
        }
        // 한 번 더: 지팡이 영역에서 이미 지운 이웃에 붙은 잔여 픽셀 제거.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int cy = 0; cy < rows; cy++)
            for (int cx = 0; cx < columns; cx++)
            {
                int col = firstColumn + cx;
                int row = firstRow + cy;
                if (col < minX || col > maxX || row < minY || row > maxY) continue;
                int texY = h - 1 - row;
                int i = texY * w + col;
                if (pixels[i].a < 8 || !LooksLikeWand(pixels[i])) continue;
                bool nearCleared = false;
                for (int oy = -1; oy <= 1 && !nearCleared; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int nx = col + ox, ny = row + oy;
                    if (nx < firstColumn || ny < firstRow || nx >= firstColumn + columns || ny >= firstRow + rows) continue;
                    int ni = (h - 1 - ny) * w + nx;
                    if (pixels[ni].a < 8) { nearCleared = true; break; }
                }
                if (!nearCleared) continue;
                pixels[i] = new Color32(0, 0, 0, 0);
                erased++;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return erased;
    }

    static bool LooksLikeWand(Color32 c)
    {
        bool pink = c.r > 190 && c.g < 140 && c.b > 100;
        return !pink;
    }

    /// <summary>별 칸 밖에 남은 자루만 지운다. 칸 안의 분홍 옷은 남긴다.</summary>
    static int EraseListedPixels(Texture2D texture, int[] points, int firstColumn, int firstRow, int columns, int rows)
    {
        if (texture == null || points == null || points.Length < 2) return 0;
        var pixels = texture.GetPixels32();
        int w = texture.width;
        int h = texture.height;
        int erased = 0;
        for (int i = 0; i + 1 < points.Length; i += 2)
        {
            int col = points[i];
            int row = points[i + 1];
            if (col < firstColumn || row < firstRow || col >= firstColumn + columns || row >= firstRow + rows) continue;
            int texY = h - 1 - row;
            int index = texY * w + col;
            if (index < 0 || index >= pixels.Length) continue;
            if (pixels[index].a < 8 || !LooksLikeWand(pixels[index])) continue;
            pixels[index] = new Color32(0, 0, 0, 0);
            erased++;
        }
        if (erased > 0)
        {
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }
        return erased;
    }

    Vector3 Local(Vector2 pixel) => new Vector3((pixel.x - originColumn) * pixelSize, (originRow - pixel.y) * pixelSize, 0f);

    /// <summary>픽셀마다 부위를 정해 정점(모서리)에 나누고, 이웃 평균으로 경계를 부드럽게 해 찢어짐을 막는다.</summary>
    float[,] BuildWeights(int vertexCount)
    {
        var weights = new float[vertexCount, BoneCount];
        for (int cy = 0; cy < rows; cy++)
        for (int cx = 0; cx < columns; cx++)
        {
            int px = firstColumn + cx;
            int py = firstRow + cy;
            int bone = layout == null ? (int)Region(px, py) : (int)layout.Pick(px, py);
            int topLeft = cy * (columns + 1) + cx;
            weights[topLeft, bone] += 1f;
            weights[topLeft + 1, bone] += 1f;
            weights[topLeft + columns + 1, bone] += 1f;
            weights[topLeft + columns + 2, bone] += 1f;
        }
        Normalize(weights, vertexCount);

        var next = new float[vertexCount, BoneCount];
        for (int pass = 0; pass < SmoothPasses; pass++)
        {
            for (int cy = 0; cy <= rows; cy++)
            for (int cx = 0; cx <= columns; cx++)
            {
                int v = cy * (columns + 1) + cx;
                int count = 0;
                var sum = new float[BoneCount];
                AddNeighbor(weights, sum, cx - 1, cy, ref count);
                AddNeighbor(weights, sum, cx + 1, cy, ref count);
                AddNeighbor(weights, sum, cx, cy - 1, ref count);
                AddNeighbor(weights, sum, cx, cy + 1, ref count);
                for (int b = 0; b < BoneCount; b++)
                    next[v, b] = 0.5f * weights[v, b] + 0.5f * sum[b] / count;
            }
            (weights, next) = (next, weights);
        }
        return weights;
    }

    void AddNeighbor(float[,] weights, float[] sum, int cx, int cy, ref int count)
    {
        if (cx < 0 || cy < 0 || cx > columns || cy > rows) return;
        int v = cy * (columns + 1) + cx;
        for (int b = 0; b < BoneCount; b++) sum[b] += weights[v, b];
        count++;
    }

    static void Normalize(float[,] weights, int vertexCount)
    {
        for (int v = 0; v < vertexCount; v++)
        {
            float total = 0f;
            for (int b = 0; b < BoneCount; b++) total += weights[v, b];
            if (total <= 0f) { weights[v, (int)Bone.Hips] = 1f; continue; }
            for (int b = 0; b < BoneCount; b++) weights[v, b] /= total;
        }
    }

    /// <summary>정점마다 큰 순서로 최대 4개 뼈대만 남겨 다시 합 1로 맞춘다.</summary>
    static void ApplyBoneWeights(Mesh target, float[,] weights, int vertexCount)
    {
        var perVertex = new NativeArray<byte>(vertexCount, Allocator.Temp);
        var list = new System.Collections.Generic.List<BoneWeight1>(vertexCount * 4);
        var order = new int[BoneCount];
        for (int v = 0; v < vertexCount; v++)
        {
            for (int b = 0; b < BoneCount; b++) order[b] = b;
            System.Array.Sort(order, (a, c) => weights[v, c].CompareTo(weights[v, a]));
            int keep = 0;
            float total = 0f;
            for (; keep < 4 && weights[v, order[keep]] > 0.001f; keep++) total += weights[v, order[keep]];
            for (int k = 0; k < keep; k++)
                list.Add(new BoneWeight1 { boneIndex = order[k], weight = weights[v, order[k]] / total });
            perVertex[v] = (byte)keep;
        }
        var all = new NativeArray<BoneWeight1>(list.ToArray(), Allocator.Temp);
        target.SetBoneWeights(perVertex, all);
        perVertex.Dispose();
        all.Dispose();
    }

    /// <summary>원본 픽셀 좌표(왼쪽 위 0) → 담당 뼈대. 쌍갈래 머리·소매·다리를 손으로 나눈 값이다.</summary>
    public static Bone Region(int x, int y)
    {
        if (y >= 46 && x >= 20 && x <= 44) return x < 32 ? Bone.LegL : Bone.LegR;
        if ((x <= 16 && y >= 43) || (x >= 15 && x <= 17 && y >= 40) || (x >= 17 && x <= 23 && y >= 34 && y <= 42) || (x >= 20 && x <= 26 && y >= 26 && y < 34))
            return Bone.ArmL;
        if ((x >= 37 && x <= 42 && y >= 26 && y < 34) || (x >= 42 && x <= 48 && y >= 34 && y <= 42))
            return Bone.ArmR;
        if (y <= 11 && x >= 19 && x <= 45) return Bone.Bow;
        if (y <= 25 && x >= 17 && x <= 47) return Bone.Head;
        if (x <= 17 || (x <= 20 && y >= 12)) return Bone.HairL;
        if (x >= 47 || (x >= 44 && y >= 12)) return Bone.HairR;
        if (y >= 36) return Bone.Hips;
        return Bone.Spine;
    }

    void LateUpdate()
    {
        transform.rotation = SoulSpriteBillboard.ViewRotation();
        if (holdPose) return;
        float elapsed = Time.time - startTime + motionTimeOffset;
        if (motion == Motion.Attack) elapsed *= AttackCycleSeconds / attackDuration;
        Pose(motion, elapsed);
    }

    /// <summary>시간 t의 자세. 단위는 원본 픽셀·도(degree). 다리는 Root 자식이라 몸이 출렁여도 발이 바닥에 남는다.</summary>
    public void Pose(Motion pose, float t)
    {
        ResetPose();
        switch (pose)
        {
            case Motion.Idle:
            {
                float w = t * Mathf.PI * 2f / 1.2f;
                Move(Bone.Hips, 0f, -(0.5f - 0.5f * Mathf.Cos(w)) * poseScale);
                Turn(Bone.Head, 1.5f * Mathf.Sin(w - 0.6f));
                Turn(Bone.Bow, 4f * Mathf.Sin(w - 1.1f));
                Turn(Bone.HairL, 3f * Mathf.Sin(w - 1.3f));
                Turn(Bone.HairR, -3f * Mathf.Sin(w - 1.5f));
                Turn(Bone.ArmL, 2.5f * Mathf.Sin(w - 0.5f));
                Turn(Bone.ArmR, -2.5f * Mathf.Sin(w - 0.5f));
                break;
            }
            case Motion.Walk:
            {
                // 정면 걷기: 큰 회전 대신 체중 이동·발걸음·팔·머리카락 지연 흔들림.
                // 기본값은 이전 소진폭(팔6°·머리1°)과 찌그러짐(팔12°·머리7°) 사이. Inspector Walk 항목으로 조정.
                float cycle = Mathf.Max(0.05f, walkCycleSeconds);
                float p = t * Mathf.PI * 2f / cycle;
                float s = Mathf.Sin(p);
                float step = 0.5f - 0.5f * Mathf.Cos(2f * p);
                Move(Bone.Hips, walkHipSwayPx * s, -walkHipBobPx * step);
                Turn(Bone.Hips, walkHipTiltDeg * s);
                Move(Bone.LegL, -legStridePx * s, walkFootLiftPx * Mathf.Max(0f, s));
                Move(Bone.LegR, legStridePx * s, walkFootLiftPx * Mathf.Max(0f, -s));
                Move(Bone.ArmL, 0f, walkArmBobPx * s);
                Move(Bone.ArmR, 0f, -walkArmBobPx * s);
                // 발을 디딜 때(step 최대) 두 팔이 바깥으로 벌어지고, 체중 이동 쪽으로 살짝 쏠린다.
                Turn(Bone.ArmL, -walkArmSpreadDeg * step - walkArmBiasDeg * s);
                Turn(Bone.ArmR, walkArmSpreadDeg * step - walkArmBiasDeg * s);
                Turn(Bone.Head, -walkHeadTiltDeg * s);
                Turn(Bone.Bow, walkHairLagDeg * Mathf.Sin(p - 0.9f));
                Turn(Bone.HairL, walkHairLagDeg * Mathf.Sin(p - 1.1f));
                Turn(Bone.HairR, walkHairLagDeg * Mathf.Sin(p - 1.3f));
                break;
            }
            case Motion.Attack:
            {
                float a = Mathf.Repeat(t, AttackCycleSeconds);
                float arm = AttackArmAngle(a);
                // 지팡이 소켓이 있으면 팔 메시는 조금만 돌린다. 보스·잡몹은 소켓이 없어 팔 전체가 올라간다.
                float armShare = attachWandProp ? ArmShareOfSwing : 1f;
                Turn(wandArm, arm * armShare);
                if (attachWandProp) TurnWand(arm * (1f - ArmShareOfSwing));
                Turn(Bone.Spine, arm * 0.06f);
                Move(Bone.Hips, arm * 0.02f, 0f);
                Turn(Bone.Head, arm * 0.03f);
                float lag = AttackArmAngle(Mathf.Max(0f, a - 0.08f));
                Turn(Bone.HairL, -lag * 0.12f);
                Turn(Bone.HairR, -lag * 0.12f);
                Turn(Bone.Bow, -lag * 0.08f);
                break;
            }
        }
    }

    /// <summary>바인드 자세(원본 그림 그대로).</summary>
    public void ResetPose()
    {
        for (int i = 0; i < BoneCount; i++)
        {
            bones[i].localPosition = restPositions[i];
            bones[i].localRotation = Quaternion.identity;
        }
        if (handSocket != null) handSocket.localRotation = Quaternion.identity;
    }

    /// <summary>지팡이 팔: 바깥으로 들어올림(-55°) → 몸 안쪽으로 휘두름(+45°) → 유지 → 복귀.</summary>
    public static float AttackArmAngle(float a)
    {
        if (a < 0.25f) return -55f * Mathf.SmoothStep(0f, 1f, a / 0.25f);
        if (a < 0.4f) return Mathf.Lerp(-55f, 45f, Mathf.SmoothStep(0f, 1f, (a - 0.25f) / 0.15f));
        if (a < 0.55f) return 45f;
        if (a < 0.9f) return Mathf.Lerp(45f, 0f, Mathf.SmoothStep(0f, 1f, (a - 0.55f) / 0.35f));
        return 0f;
    }

    void Move(Bone bone, float dxPixels, float dyPixels)
    {
        if (pixelSnap)
        {
            dxPixels = Mathf.Round(dxPixels);
            dyPixels = Mathf.Round(dyPixels);
        }
        bones[(int)bone].localPosition += new Vector3(dxPixels * pixelSize, dyPixels * pixelSize, 0f);
    }

    void Turn(Bone bone, float degrees) => bones[(int)bone].localRotation *= Quaternion.Euler(0f, 0f, degrees);

    void TurnWand(float degrees)
    {
        if (handSocket != null) handSocket.localRotation *= Quaternion.Euler(0f, 0f, degrees);
    }

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
        if (material != null) Destroy(material);
        if (ownedTexture != null) Destroy(ownedTexture);
        if (wandTexture != null) Destroy(wandTexture);
        if (wandMaterial != null) Destroy(wandMaterial);
    }
}
