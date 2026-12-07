using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 电磁炮贯穿光束本体：一端始终锚定在枪口，方向完全跟随枪口（与子弹一致），
/// 光束原地播放序列帧并持续判定，不整体飞行。
/// 对所有触碰到的 Enemy / Boss 造成固定伤害（每个目标只命中一次）。
/// </summary>
public class RailgunBeam : MonoBehaviour
{
    [Header("光束参数")]
    public int damage = 20;             // 伤害值
    public float beamLength = 6f;       // 光束长度（同时作为判定长度）
    public float beamWidth = 0.6f;      // 判定宽度
    public float lifeTime = 1.2f;       // 存在时间（秒）
    public float frameDuration = 0.04f; // 每帧持续时间，与原 GIF 一致

    // 序列帧为 128px 宽、spritePixelsToUnits=16，原始世界宽度 = 8
    private const float SPRITE_WORLD_WIDTH = 8f;

    private Sprite[] frames;
    private SpriteRenderer sr;
    private Transform anchor;           // 枪口，光束起点持续跟随它
    private int frameIndex;
    private float frameTimer;
    private float lifeTimer;
    private readonly HashSet<Collider2D> hitTargets = new HashSet<Collider2D>();
    private int enemyLayer;
    private int bossLayer;

    public void Init(Sprite[] spriteFrames, int dmg, Transform muzzle)
    {
        frames = spriteFrames;
        damage = dmg;
        anchor = muzzle;

        // 子物体承载 sprite：沿本地 +X 偏移半个长度，使光束的起点（左端）正好落在枪口
        GameObject spriteObj = new GameObject("BeamSprite");
        spriteObj.transform.SetParent(transform, false);
        spriteObj.transform.localPosition = new Vector3(beamLength / 2f, 0f, 0f);
        // 缩放到与判定长度一致，让可见光束和判定范围重合
        spriteObj.transform.localScale = new Vector3(beamLength / SPRITE_WORLD_WIDTH, 1f, 1f);

        sr = spriteObj.AddComponent<SpriteRenderer>();
        sr.sortingLayerID = 1451194749; // Objects 层，和子弹一致
        sr.sortingOrder = 2;
        if (frames != null && frames.Length > 0)
        {
            sr.sprite = frames[0];
        }

        enemyLayer = LayerMask.NameToLayer("Enemy");
        bossLayer = LayerMask.NameToLayer("Boss");
        lifeTimer = lifeTime;
        SyncToAnchor();
    }

    // 起点贴住枪口，方向完全跟随枪口
    private void SyncToAnchor()
    {
        if (anchor == null) // 角色切换导致枪口被销毁时，保持最后位置不再跟随
        {
            return;
        }

        transform.position = anchor.position;
        transform.rotation = anchor.rotation;
        // 角色面朝左时枪口带 (-1,-1,1) 翻转，翻回 sprite 避免上下颠倒
        sr.flipY = anchor.lossyScale.x < 0f;
    }

    private void Update()
    {
        SyncToAnchor();

        // 逐帧播放序列帧动画
        if (frames != null && frames.Length > 1)
        {
            frameTimer += Time.deltaTime;
            if (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                frameIndex = (frameIndex + 1) % frames.Length;
                sr.sprite = frames[frameIndex];
            }
        }

        // 判定盒中心 = 枪口 + 半条光束，覆盖从枪口到光束末端，一端始终锚在枪口
        Vector2 center = (Vector2)transform.position + (Vector2)transform.right * (beamLength / 2f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(
            center,
            new Vector2(beamLength, beamWidth),
            transform.eulerAngles.z);

        foreach (Collider2D col in hits)
        {
            if (col == null || hitTargets.Contains(col))
            {
                continue;
            }

            if (col.gameObject.layer == enemyLayer)
            {
                EnemyLogic enemy = col.GetComponent<EnemyLogic>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage);
                    hitTargets.Add(col);
                }
            }
            else if (col.gameObject.layer == bossLayer)
            {
                BossLogic boss = col.GetComponent<BossLogic>();
                if (boss != null)
                {
                    boss.TakeDamage(damage);
                    hitTargets.Add(col);
                }
            }
        }

        // 生命周期结束自动销毁
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0)
        {
            Destroy(gameObject);
        }
    }
}
