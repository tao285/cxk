using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 陷阱伤害：第一次踩上去立即扣血；只要一直站在上面，每 repeatInterval 秒再扣一次。
/// 离开后状态清零，下次再踩上去又会立即扣血。
/// </summary>
public class DamagePlayer : MonoBehaviour
{
    public int damageCount = 1;
    //只有陷阱启用"首次立即 + 每 3 秒一次"，敌人接触伤害保持原来的逐帧判定
    public bool isTrap;
    public float repeatInterval = 3f;

    private bool playerOnTrap;
    private float trapTimer;
    //最近一次确实收到玩家 Stay 回调的时间，用于兜底清除残留的"仍在陷阱上"状态
    private float lastContactTime = -999f;

    private EnemyLogic cachedHostEnemy;
    private bool hostChecked;

    private void Update()
    {
        //玩家离开陷阱后若 Exit 回调丢失（组件禁用、对象销毁、玩家带多个碰撞体），
        //playerOnTrap 会残留，导致站在两排刺中间的空地仍被持续计时扣血。
        //物理帧间隔远小于 0.2s，所以正常站在刺上时不会被误清。
        if (playerOnTrap && Time.time - lastContactTime > 0.2f)
        {
            playerOnTrap = false;
            trapTimer = 0f;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        HandleEnter(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        HandleStay(collision);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        HandleExit(collision);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleEnter(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleStay(collision.collider);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        HandleExit(collision.collider);
    }

    //敌人死亡后会禁用自身的接触伤害组件；这里再兜一层，避免尸体残留继续扣血
    private bool HostDead()
    {
        if (!hostChecked)
        {
            hostChecked = true;
            cachedHostEnemy = GetComponentInParent<EnemyLogic>();
        }
        return cachedHostEnemy != null && cachedHostEnemy.IsDead;
    }

    private void HandleEnter(Collider2D collision)
    {
        if (collision == null || !collision.CompareTag("Player") || playerOnTrap || HostDead())
        {
            return;
        }
        playerOnTrap = true;
        trapTimer = 0f;
        lastContactTime = Time.time;
        if (PlayerHealthManager.Instance != null)
        {
            PlayerHealthManager.Instance.TakeDamage(damageCount);
        }
    }

    private void HandleStay(Collider2D collision)
    {
        if (collision == null || !collision.CompareTag("Player") || HostDead())
        {
            return;
        }

        lastContactTime = Time.time;

        //状态被误清（玩家有多个碰撞体时某个 Exit 抢先触发），但本帧确实还站在伤害区里：
        //只恢复状态与计时，不再瞬时扣血，避免多碰撞体导致连续立即掉血。
        if (!playerOnTrap)
        {
            playerOnTrap = true;
            trapTimer = 0f;
            return;
        }

        if (!isTrap)
        {
            //敌人接触伤害保持原来的逐帧判定，由玩家无敌时间限制频率
            if (PlayerHealthManager.Instance != null)
            {
                PlayerHealthManager.Instance.TakeDamage(damageCount);
            }
            return;
        }

        trapTimer += Time.deltaTime;
        if (trapTimer >= Mathf.Max(0.1f, repeatInterval))
        {
            trapTimer -= Mathf.Max(0.1f, repeatInterval);
            if (PlayerHealthManager.Instance != null)
            {
                PlayerHealthManager.Instance.TakeDamage(damageCount);
            }
        }
    }

    private void HandleExit(Collider2D collision)
    {
        if (collision == null || !collision.CompareTag("Player"))
        {
            return;
        }
        playerOnTrap = false;
        trapTimer = 0f;
        lastContactTime = -999f;
    }
}
