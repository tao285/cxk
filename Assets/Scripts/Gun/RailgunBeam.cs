using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 电磁炮贯穿光束本体：沿枪口方向飞行，逐帧播放 GIF 序列帧，
/// 对所有触碰到的 Enemy / Boss 造成固定伤害（每个目标只命中一次）。
/// </summary>
public class RailgunBeam : MonoBehaviour
{
    [Header("光束参数")]
    public int damage = 20;             // 伤害值
    public float speed = 18f;           // 飞行速度
    public float beamLength = 6f;       // 判定长度
    public float beamWidth = 0.6f;      // 判定宽度
    public float lifeTime = 1.2f;       // 存在时间（秒）
    public float frameDuration = 0.04f; // 每帧持续时间，与原 GIF 一致

    private Sprite[] frames;
    private SpriteRenderer sr;
    private int frameIndex;
    private float frameTimer;
    private float lifeTimer;
    private readonly HashSet<Collider2D> hitTargets = new HashSet<Collider2D>();
    private int enemyLayer;
    private int bossLayer;

    public void Init(Sprite[] spriteFrames, int dmg)
    {
        frames = spriteFrames;
        damage = dmg;
        sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
        }
        sr.sortingLayerID = 1451194749; // Objects 层，和子弹一致
        sr.sortingOrder = 2;
        if (frames != null && frames.Length > 0)
        {
            sr.sprite = frames[0];
        }
        enemyLayer = LayerMask.NameToLayer("Enemy");
        bossLayer = LayerMask.NameToLayer("Boss");
        lifeTimer = lifeTime;
    }

    private void Update()
    {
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

        // 沿枪口方向前进
        transform.position += transform.right * (speed * Time.deltaTime);

        // 贯穿判定：检测矩形范围内所有敌人/BOSS
        Collider2D[] hits = Physics2D.OverlapBoxAll(
            transform.position,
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
