using UnityEngine;

/// <summary>
/// SoulArena가 빌려 쓰는 Main 2D 아트 참조. 원본 컨트롤러가 Resources 밖에 있어
/// 이 에셋(Resources/SoulPipeline/SoulArenaSpriteSet)이 직렬화 참조로 연결한다.
/// </summary>
[CreateAssetMenu(menuName = "Soul Pipeline/Arena Sprite Set", fileName = "SoulArenaSpriteSet")]
public sealed class SoulArenaSpriteSet : ScriptableObject
{
    public const string ResourcePath = "SoulPipeline/SoulArenaSpriteSet";

    [Tooltip("MainScene BeastZombie의 Animator Controller")]
    [SerializeField] private RuntimeAnimatorController bossController;
    [Tooltip("MainScene BeastZombie Transform 스케일")]
    [SerializeField] private float bossScale = 4f;

    [Tooltip("MainScene 일반 좀비(Enemy 프리팹)의 Animator Controller")]
    [SerializeField] private RuntimeAnimatorController zombieController;
    [Tooltip("MainScene Enemy Transform 스케일")]
    [SerializeField] private float zombieScale = 3f;

    [Tooltip("2D 뼈대 리깅 시험판 원본: MainScene 플레이어 정면 대기(Idle/south_01)")]
    [SerializeField] private Sprite rigPrototypeSprite;

    [Tooltip("방향별 뼈대 원본 대기 1장. 순서 East, NorthEast, North, NorthWest, West, SouthWest, South, SouthEast")]
    [SerializeField] private Sprite[] rigDirectionSprites;

    [Tooltip("보스 뼈대 원본. 방향별 Idle 0번. 순서 East … SouthEast")]
    [SerializeField] private Sprite[] bossRigSprites;

    [Tooltip("잡몹 뼈대 원본. 방향별 ZombieIdle 첫 프레임. 순서 East … SouthEast")]
    [SerializeField] private Sprite[] zombieRigSprites;

    public RuntimeAnimatorController BossController => bossController;
    public Sprite RigPrototypeSprite => rigPrototypeSprite;

    /// <summary>8방향 인덱스(0=East … 6=South)의 대기 1장. 비어 있으면 South만 시험판 스프라이트로 대체.</summary>
    public Sprite RigSprite(int octant)
    {
        if (rigDirectionSprites != null && octant >= 0 && octant < rigDirectionSprites.Length && rigDirectionSprites[octant] != null)
            return rigDirectionSprites[octant];
        return octant == SoulPlayerBoneLayout.SouthIndex ? rigPrototypeSprite : null;
    }

    public Sprite BossRigSprite(int octant) => SpriteAt(bossRigSprites, octant);
    public Sprite ZombieRigSprite(int octant) => SpriteAt(zombieRigSprites, octant);

    public Sprite[] CopyBossRigSprites() => CopyEight(bossRigSprites);
    public Sprite[] CopyZombieRigSprites() => CopyEight(zombieRigSprites);

    static Sprite SpriteAt(Sprite[] sprites, int octant)
    {
        if (sprites == null || octant < 0 || octant >= sprites.Length) return null;
        return sprites[octant];
    }

    static Sprite[] CopyEight(Sprite[] sprites)
    {
        var copy = new Sprite[SoulPlayerBoneLayout.Count];
        if (sprites == null) return copy;
        for (int i = 0; i < copy.Length && i < sprites.Length; i++) copy[i] = sprites[i];
        return copy;
    }
    public float BossScale => bossScale;
    public RuntimeAnimatorController ZombieController => zombieController;
    public float ZombieScale => zombieScale;
}
