using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 武器 Q 技能特效：运行时按网格切分 Resources/WeaponSkills 下的序列帧并播放。
/// 落雷已换成「雷暴电柱冲击环」序列帧（768x512，6x4 网格，前 16 格有效，尾部为空白消散帧）。
/// 特效出现的第一帧立即判定一次伤害；雷 / 冰普通品质单道、红色品质铺满全屏，均不显示范围提示圈。
/// </summary>
public class WeaponSkillEffect : MonoBehaviour
{
    public enum SkillKind
    {
        Lightning, // 落雷（单道）
        Water,     // 水花命中（单发）
        Ice        // 冰刺（单道）
    }

    [Header("序列帧")]
    public string resourceName;
    public int columns = 6;
    public int rows = 4;
    public int frameCount = 24;
    public float fps = 24f;
    public float pixelsPerUnit = 128f;
    public float effectScale = 1.6f;

    [Header("伤害")]
    public SkillKind kind;
    public int damage = 5;
    public float hitRadius = 1.8f;
    public int hitFrame = 12; //保留字段兼容已有配置；伤害判定已改为特效出现瞬间
    public int quality = 0;
    //单道技能由 SpawnSingle 统一判定伤害，特效本身只负责播放
    public bool dealDamage = true;

    private SpriteRenderer sr;
    private Sprite[] frames;
    private int frameIndex;
    private float frameTimer;

    //同一张序列帧只切一次，反复释放技能时不会重复创建 Sprite
    private static readonly Dictionary<string, Sprite[]> FrameCache = new Dictionary<string, Sprite[]>();

    //红色品质的全屏网格（Rifle 冰 / Submachine 雷专属终极形态）
    public const int RedGridCols = 9;
    public const int RedGridRows = 8;

    private struct Strike
    {
        public Vector3 position;
        public float radius;
    }

    //普通品质固定 1 道，范围成长由 Gun.skillRadius 控制（每级 +0.2）；红色铺满可视区域。
    //两种品质都不再生成范围提示圈。

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
        }
        sr.sortingLayerName = "Objects";
        sr.sortingOrder = 30;
    }

    private void Start()
    {
        transform.localScale = Vector3.one * Mathf.Max(0.1f, effectScale);
        LoadFrames();

        //特效刚出现的第一帧就判定伤害；单道技能由 SpawnSingle 统一判定，这里跳过
        if (dealDamage && frames != null && frames.Length > 0)
        {
            ApplyDamage();
        }
    }

    private void LoadFrames()
    {
        string key = resourceName + "_" + columns + "_" + rows + "_" + frameCount + "_" + pixelsPerUnit;
        Sprite[] cached;
        if (FrameCache.TryGetValue(key, out cached))
        {
            frames = cached;
            sr.sprite = frames[0];
            return;
        }

        Texture2D texture = Resources.Load<Texture2D>("WeaponSkills/" + resourceName);
        if (texture == null)
        {
            Debug.LogError("找不到武器技能序列帧：Resources/WeaponSkills/" + resourceName);
            enabled = false;
            return;
        }

        texture.filterMode = FilterMode.Point;
        int cols = Mathf.Max(1, columns);
        int rowsCount = Mathf.Max(1, rows);
        float frameWidth = texture.width / (float)cols;
        float frameHeight = texture.height / (float)rowsCount;
        int total = Mathf.Clamp(frameCount, 1, cols * rowsCount);

        frames = new Sprite[total];
        for (int i = 0; i < total; i++)
        {
            int row = i / cols;
            int col = i % cols;
            Rect rect = new Rect(col * frameWidth, (rowsCount - 1 - row) * frameHeight, frameWidth, frameHeight);
            frames[i] = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }

        FrameCache[key] = frames;
        sr.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0)
        {
            return;
        }

        frameTimer += Time.deltaTime;
        float interval = 1f / Mathf.Max(1f, fps);
        while (frameTimer >= interval)
        {
            frameTimer -= interval;
            frameIndex++;
            if (frameIndex >= frames.Length)
            {
                Destroy(gameObject);
                return;
            }
            sr.sprite = frames[frameIndex];
        }
    }

    private void ApplyDamage()
    {
        //红色品质为巨额伤害，不设上限；其余品质沿用 1~15
        int finalDamage = quality >= 4 ? Mathf.Max(1, damage) : Mathf.Clamp(damage, 1, 15);

        //伤害范围取「特效实际显示尺寸」与「技能半径直径」的较大值：
        //Pistol 的 skillRadius 随品质变大时，判定范围也跟着变大，而不只是视觉放大
        float minSide = Mathf.Max(0.2f, hitRadius) * 2f;
        Vector2 hitSize;
        if (sr != null && sr.sprite != null)
        {
            Vector2 spriteSize = sr.sprite.bounds.size;
            Vector3 scale = transform.lossyScale;
            hitSize = new Vector2(
                Mathf.Max(spriteSize.x * Mathf.Abs(scale.x), minSide),
                Mathf.Max(spriteSize.y * Mathf.Abs(scale.y), minSide));
        }
        else
        {
            hitSize = Vector2.one * minSide;
        }

        HashSet<int> damaged = new HashSet<int>();
        Collider2D[] hits = Physics2D.OverlapBoxAll(transform.position, hitSize, 0f);
        for (int i = 0; i < hits.Length; i++)
        {
            DamageCollider(hits[i], finalDamage, quality, damaged);
        }
    }

    //统一的命中处理：只对敌人/Boss 生效，按目标实例去重，一轮技能里同一目标只受一次伤害
    private static void DamageCollider(Collider2D hit, int finalDamage, int quality, HashSet<int> damaged)
    {
        if (hit == null)
        {
            return;
        }

        if (hit.CompareTag("Enemy"))
        {
            EnemyLogic enemy = hit.GetComponent<EnemyLogic>();
            if (enemy == null || !damaged.Add(enemy.GetInstanceID()))
            {
                return;
            }
            enemy.TakeDamage(finalDamage);
            DamageNumber.Spawn(hit.transform.position + Vector3.up * 0.8f, finalDamage, quality);
        }
        else if (hit.CompareTag("Boss"))
        {
            BossLogic boss = hit.GetComponent<BossLogic>();
            if (boss == null || !damaged.Add(boss.GetInstanceID()))
            {
                return;
            }
            boss.TakeDamage(finalDamage);
            DamageNumber.Spawn(hit.transform.position + Vector3.up * 0.8f, finalDamage, quality);
        }
    }

    /// <summary>生成一个武器技能特效。</summary>
    public static WeaponSkillEffect Spawn(
        SkillKind kind,
        Vector3 position,
        int damage,
        float hitRadius,
        int hitFrame,
        float effectScale,
        int quality = 0,
        bool dealDamage = true)
    {
        string resourceName;
        int rows;
        int frameCount;
        switch (kind)
        {
            case SkillKind.Lightning:
                resourceName = "LightningStrike";
                rows = 4;
                //新序列帧只有前 16 格有内容，后 8 格是空白，不再播放尾部空帧
                frameCount = 16;
                break;
            case SkillKind.Ice:
                resourceName = "IceEruption";
                rows = 7;
                frameCount = 42;
                break;
            default:
                resourceName = "WaterHit";
                rows = 4;
                frameCount = 24;
                break;
        }

        GameObject effectObject = new GameObject("WeaponSkill_" + resourceName);
        effectObject.transform.position = position;

        WeaponSkillEffect effect = effectObject.AddComponent<WeaponSkillEffect>();
        effect.kind = kind;
        effect.resourceName = resourceName;
        effect.columns = 6;
        effect.rows = rows;
        effect.frameCount = frameCount;
        effect.fps = 24f;
        effect.damage = Mathf.Max(1, damage);
        effect.hitRadius = Mathf.Max(0.2f, hitRadius);
        effect.hitFrame = Mathf.Clamp(hitFrame, 0, frameCount - 1);
        effect.effectScale = Mathf.Max(0.1f, effectScale);
        effect.quality = Mathf.Clamp(quality, 0, 4);
        effect.dealDamage = dealDamage;
        return effect;
    }

    /// <summary>
    /// 雷 / 冰技能：普通品质 1 道落在鼠标位置；红色品质 9x8 网格铺满整个可视区域。
    /// 都不显示范围提示圈；显示尺寸与判定圆严格一致，整次技能只判定一次伤害。
    /// </summary>
    public static void SpawnSingle(SkillKind kind, Vector3 center, int damage, float radius, int hitFrame, int quality)
    {
        int q = Mathf.Clamp(quality, 0, 4);
        bool red = q >= 4;
        int finalDamage = red ? Mathf.Max(1, damage) : Mathf.Clamp(damage, 1, 15);
        List<Strike> strikes = new List<Strike>();

        if (red)
        {
            //红色：按相机可视区域铺 9x8 道，圆半径大于格子保证无缝覆盖整个屏幕
            Bounds screen = GetScreenBounds();
            float cellW = screen.size.x / RedGridCols;
            float cellH = screen.size.y / RedGridRows;
            float fullRadius = Mathf.Max(cellW, cellH) * 0.8f;
            for (int row = 0; row < RedGridRows; row++)
            {
                for (int col = 0; col < RedGridCols; col++)
                {
                    Vector3 p = new Vector3(
                        screen.min.x + (col + 0.5f) * cellW,
                        screen.min.y + (row + 0.5f) * cellH,
                        0f);
                    strikes.Add(new Strike { position = p, radius = fullRadius });
                }
            }
        }
        else
        {
            //普通品质：1 道，范围成长由 Gun.skillRadius 控制（每级 +0.2）
            strikes.Add(new Strike { position = center, radius = Mathf.Max(0.4f, radius) });
        }

        //纯视觉技能特效（无范围提示圈）；特效缩放 2*radius，显示尺寸与判定圆直径一致
        for (int i = 0; i < strikes.Count; i++)
        {
            Spawn(kind, strikes[i].position, finalDamage, strikes[i].radius,
                  hitFrame, strikes[i].radius * 2f, q, false);
        }

        //所有判定圆取并集统一判定，同一目标只受一次伤害、只飘一个数字
        HashSet<int> damaged = new HashSet<int>();
        for (int i = 0; i < strikes.Count; i++)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(strikes[i].position, strikes[i].radius);
            for (int j = 0; j < hits.Length; j++)
            {
                DamageCollider(hits[j], finalDamage, q, damaged);
            }
        }
    }

    //当前相机可视区域的世界坐标包围盒（红色全屏网格用，正交/透视都支持）
    private static Bounds GetScreenBounds()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            return new Bounds(Vector3.zero, new Vector3(60f, 60f, 0f));
        }

        if (cam.orthographic)
        {
            float h = cam.orthographicSize * 2f;
            float w = h * Mathf.Max(0.1f, cam.aspect);
            return new Bounds(new Vector3(cam.transform.position.x, cam.transform.position.y, 0f),
                              new Vector3(w, h, 0f));
        }

        float z = -cam.transform.position.z;
        Vector3[] corners =
        {
            cam.ScreenToWorldPoint(new Vector3(0f, 0f, z)),
            cam.ScreenToWorldPoint(new Vector3(cam.pixelWidth, 0f, z)),
            cam.ScreenToWorldPoint(new Vector3(0f, cam.pixelHeight, z)),
            cam.ScreenToWorldPoint(new Vector3(cam.pixelWidth, cam.pixelHeight, z))
        };
        Bounds b = new Bounds(corners[0], Vector3.zero);
        for (int i = 1; i < corners.Length; i++)
        {
            b.Encapsulate(corners[i]);
        }
        b.center = new Vector3(b.center.x, b.center.y, 0f);
        return b;
    }
}
