using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 冰冻地裂特效本体：在生成点一次性播放序列帧动画，
/// 并对范围内敌人/Boss 造成一次伤害 + 冰冻（停止移动）。
/// </summary>
public class FrostEruption : MonoBehaviour
{
    [Header("技能参数")]
    public int damage = 10;             // 伤害
    public float radius = 3f;           // 作用半径
    public float freezeTime = 2f;       // 普通敌人冰冻时长
    public float bossFreezeTime = 0.5f; // Boss 冰冻时长（较短，避免过强）
    public float frameDuration = 0.04f; // 每帧持续时间

    private Sprite[] frames;
    private SpriteRenderer sr;
    private int frameIndex;
    private float frameTimer;

    public void Init(Sprite[] spriteFrames, int dmg, float rad, float freeze)
    {
        frames = spriteFrames;
        damage = dmg;
        radius = rad;
        freezeTime = freeze;

        sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
        }
        sr.sortingLayerID = 1451194749; // Objects 层，和子弹一致
        sr.sortingOrder = 3;
        if (frames != null && frames.Length > 0)
        {
            sr.sprite = frames[0];
        }

        ApplyDamageAndFreeze();
    }

    // 一次性范围判定：命中范围内的所有敌人和 Boss
    private void ApplyDamageAndFreeze()
    {
        // 去重：同一敌人可能有多个碰撞体（含子对象），只结算一次
        HashSet<Component> hitTargets = new HashSet<Component>();
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
        foreach (Collider2D col in hits)
        {
            if (col == null)
            {
                continue;
            }

            EnemyLogic enemy = col.GetComponent<EnemyLogic>() ?? col.GetComponentInParent<EnemyLogic>();
            if (enemy != null && hitTargets.Add(enemy))
            {
                enemy.TakeDamage(damage);
                enemy.Freeze(freezeTime);
                continue;
            }

            BossLogic boss = col.GetComponent<BossLogic>() ?? col.GetComponentInParent<BossLogic>();
            if (boss != null && hitTargets.Add(boss))
            {
                boss.TakeDamage(damage);
                boss.Freeze(bossFreezeTime);
            }
        }
    }

    private void Update()
    {
        // 逐帧播放序列帧动画，播完销毁
        if (frames == null || frames.Length == 0)
        {
            Destroy(gameObject);
            return;
        }

        if (frames.Length > 1)
        {
            frameTimer += Time.deltaTime;
            if (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                frameIndex++;
                if (frameIndex >= frames.Length)
                {
                    Destroy(gameObject);
                    return;
                }
                sr.sprite = frames[frameIndex];
            }
        }
        else
        {
            Destroy(gameObject, frameDuration);
        }
    }
}
