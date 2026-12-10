using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyLogic : MonoBehaviour
{
    public float moveSpeed;
    public float rangeToChasePlayer;

    private Vector3 moveDirection;

    private Transform playerTrans;
    private Rigidbody2D rigi;
    private Animator ani;
    private SpriteRenderer sp;

    [Header("Զ�̹���")]
    public bool canShoot;
    public GameObject enemyBullet;
    public Transform firePoint;
    private float fireCounter;
    public float fireRate;
    public float fireRange;

    [Header("���")]
    public bool canRunAway;
    public float rangeToRunAway;

    [Header("����ƶ�")]
    public bool canWander;
    public float wanderLength, pauseLength;
    private float wanderCounter, pauseCounter;
    private Vector3 wanderDirection;

    [Header("Ѳ��")]
    public bool canPatrol;
    public Transform[] patrolPoint;
    private int currentPatrolPoint;

    public int health;
    private bool isDead;//是否已死亡，防止连发子弹的受击动画打断死亡动画
    public bool IsDead { get { return isDead; } }
    private bool lootDropped;//防止死亡动画事件与兜底销毁重复掉落/重复结算

    [Header("受击反馈")]
    public float hitFlashDuration = 0.18f;//受击闪红总时长
    public Color hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    public float knockbackForce = 4f;//受击击退力度
    public float knockbackDuration = 0.12f;

    private Color originalColor;
    private Coroutine hitFlashRoutine;
    private float knockbackCounter;
    private Vector2 knockbackDirection;

    //减速状态的冰霜标记（冰特效最后一帧，静态显示在敌人身上）
    private GameObject slowFrostMark;
    public bool canDropItem;
    public float itemDropPercent;
    public GameObject[] itemsToDrop;

    [Header("武器掉落")]
    public float weaponDropPercent = 2f;//爆出武器的概率（0-100），默认极低
    private static GameObject[] cachedWeaponPickups;//从 Resources 加载的武器拾取物（Rifle/Submachine）

    [Header("金币掉落")]
    public float extraCoinPercent = 25f;//额外爆第2个金币的概率（0-100），保底总是先掉1个
    private static GameObject cachedCoinPickup;//从 Resources 加载的金币预制体

    private void Start()
    {
        //每通过一个大关，怪物生命 +10；同关卡所有房间一致
        if (PlayerTracker.Instance != null)
        {
            health += PlayerTracker.Instance.LevelHealthBonus;
        }

        rigi = GetComponent<Rigidbody2D>();
        ani = GetComponent<Animator>();
        sp = GetComponentInChildren<SpriteRenderer>();
        originalColor = sp != null ? sp.color : Color.white;

        playerTrans = FindFirstObjectByType<PlayerLogic>().transform;

        if (canWander)
        {
            pauseCounter = Random.Range(pauseLength * .5f, pauseLength * 1.5f);
        }
    }

    //减速技能激活时，在敌人身上定格显示完整的冰霜雪花作为减速标记；结束时自动移除
    private void UpdateSlowFrostMark()
    {
        bool slowed = PlayerLogic.Instance != null && PlayerLogic.EnemySpeedMultiplier < 0.99f;
        if (slowed && slowFrostMark == null)
        {
            //冰特效定格在敌人身上：用完整雪花帧（23），不要用序列帧末尾已经消散成小点的帧
            slowFrostMark = CharacterSkillEffect.Spawn(
                "IcePulse", transform.position, 6, 7, 42, 128f, 1.6f,
                transform, new Vector3(0f, 0.1f, 0f), CharacterSkillEffect.PlayMode.LastFrame, 23).gameObject;
        }
        else if (!slowed && slowFrostMark != null)
        {
            ClearSlowFrostMark();
        }
    }

    private void ClearSlowFrostMark()
    {
        if (slowFrostMark != null)
        {
            Destroy(slowFrostMark);
            slowFrostMark = null;
        }
    }

    private void Update()
    {
        //死亡后停止移动，避免覆盖死亡时清零的速度
        if (isDead)
        {
            return;
        }

        UpdateSlowFrostMark();

        MoveDirection();
        if (sp.isVisible&& PlayerLogic.Instance.gameObject.activeInHierarchy)
        {

            if (Vector3.Distance(playerTrans.position, transform.position) < rangeToChasePlayer)
            {
                moveDirection = playerTrans.position - transform.position;
            }
            else
            {
                if (canWander)
                {
                    if (wanderCounter > 0)//�����ƶ�
                    {
                        wanderCounter -= Time.deltaTime;

                        moveDirection = wanderDirection;

                        if (wanderCounter <=0)
                        { 
                        pauseCounter= Random.Range(pauseLength * .5f, pauseLength * 1.5f);
                        }
                    }
                    if (pauseCounter > 0)
                    {
                        pauseCounter -= Time.deltaTime;

                        moveDirection = Vector3.zero;

                        if (pauseCounter <= 0)
                        {
                            wanderDirection = new Vector3(Random.Range(-1, 1), Random.Range(-1, 1), 0);

                            wanderCounter = Random.Range(wanderLength * 0.8f, wanderLength * 1.5f);
                        }

                    }
                }

                if (canPatrol)
                {
                    moveDirection = patrolPoint[currentPatrolPoint].position - transform.position;

                    if (Vector3.Distance(transform.position, patrolPoint[currentPatrolPoint].position) < .1f)
                    {
                        currentPatrolPoint++;//������һ��Ѳ�ߵ�
                        if (currentPatrolPoint >= patrolPoint.Length)
                        {
                            currentPatrolPoint = 0;
                        }
                    }
                }


                //moveDirection = Vector3.zero;
            }

            if (canRunAway && Vector3.Distance(playerTrans.position, transform.position) < rangeToRunAway)
            {
                AudioManager.Instance.PlaySFX(10);
                moveDirection = transform.position - playerTrans.position;
            }


        moveDirection.Normalize();

        //受击瞬间短暂击退，之后恢复常规追击
        if (knockbackCounter > 0)
        {
            knockbackCounter -= Time.deltaTime;
            rigi.velocity = knockbackDirection * knockbackForce;
        }
        else
        {
            //Jack 的 R 技能：全体敌人移速倍率（由 PlayerLogic 维护）
            rigi.velocity = moveDirection * moveSpeed * PlayerLogic.EnemySpeedMultiplier;
        }

        //���ö���
        if (moveDirection != Vector3.zero)
        {
            ani.SetBool("isMoving", true);
        }
        else
        {
            ani.SetBool("isMoving", false);
        }

        //���
        if (canShoot&&Vector3.Distance(playerTrans.position, transform.position)<fireRange)
        {
            Shoot();
        }
        }
    }
    public void TakeDamage(int damage)
    {
        //已经死亡后忽略后续命中：连发武器（如 Jack 的冲锋枪）子弹密集，
        //若继续触发 hurt 动画会不断打断死亡动画，导致怪要等松开鼠标才死
        if (isDead)
        {
            return;
        }

        health -= damage;
        AudioManager.Instance.PlaySFX(3);

        if (health <= 0)
        {
            //致命一击：先清掉可能残留的受击 trigger，否则状态机会优先跳回 hurt，
            //死亡动画被压制，表现就是"要松开鼠标（没有后续子弹）怪才死"
            isDead = true;
            ClearSlowFrostMark();
            //尸体不再造成接触伤害：死亡动画播放期间对象仍留在原地，
            //若继续判定接触伤害，玩家走到那块"空地"会被隐形扣血
            DamagePlayer[] contactDamages = GetComponentsInChildren<DamagePlayer>(true);
            for (int i = 0; i < contactDamages.Length; i++)
            {
                if (contactDamages[i] != null)
                {
                    contactDamages[i].enabled = false;
                }
            }
            ani.ResetTrigger("hurt");
            ani.SetTrigger("dead");
            if (rigi != null)
            {
                rigi.velocity = Vector2.zero;
            }

            //兜底：死亡动画的 Animation Event 一旦丢失（或动画被打断），Dead() 永远不会被调用，
            //敌人对象会一直留在 RoomCenter.enemies 里，导致打完怪门也不开。
            //这里延迟强制结算销毁，Dead() 内有防重复标记，不会重复掉落。
            Invoke("ForceDead", 1.2f);
        }
        else
        {
            ani.SetTrigger("hurt");
            PlayHitFeedback();
        }
    }

    //受击反馈：闪红两下 + 短暂击退，让命中更明显
    private void PlayHitFeedback()
    {
        //击碎/爆炸碎片特效，位置稍微上移，覆盖在敌人身上
        HitEffect.Spawn(transform.position + Vector3.up * 0.3f, hitFlashColor, 1f);

        if (sp != null)
        {
            if (hitFlashRoutine != null)
            {
                StopCoroutine(hitFlashRoutine);
                sp.color = originalColor;
            }
            hitFlashRoutine = StartCoroutine(HitFlash());
        }

        if (rigi != null && playerTrans != null)
        {
            Vector3 away = transform.position - playerTrans.position;
            knockbackDirection = new Vector2(away.x, away.y).normalized;
            if (knockbackDirection == Vector2.zero)
            {
                knockbackDirection = Vector2.left;
            }
            knockbackCounter = knockbackDuration;
        }
    }

    private IEnumerator HitFlash()
    {
        float half = Mathf.Max(0.02f, hitFlashDuration * 0.25f);
        for (int i = 0; i < 2; i++)
        {
            sp.color = hitFlashColor;
            yield return new WaitForSeconds(half);
            sp.color = originalColor;
            yield return new WaitForSeconds(half);
        }
        sp.color = originalColor;
        hitFlashRoutine = null;
    }
    public void Dead()
    {
        //动画事件与兜底 Invoke 都可能调用到这里，只结算一次
        if (lootDropped)
        {
            return;
        }
        lootDropped = true;

        //金币：每只怪保底掉 1 个，概率再额外掉 1 个
        if (cachedCoinPickup == null)
        {
            cachedCoinPickup = Resources.Load<GameObject>("CoinPickup");
        }
        if (cachedCoinPickup != null)
        {
            Instantiate(cachedCoinPickup, transform.position, transform.rotation);
            if (Random.Range(0f, 100f) < extraCoinPercent)
            {
                //第 2 个金币稍微错开位置，避免完全重叠
                Vector3 offset = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.4f, 0.4f), 0);
                Instantiate(cachedCoinPickup, transform.position + offset, transform.rotation);
            }
        }

        //其他物品（回血等）沿用原概率掉落；金币已改为保底掉落，这里跳过金币避免重复
        if (canDropItem && itemsToDrop != null && itemsToDrop.Length > 0)
        {
            float dropChance = Random.Range(0, 100);

            if (dropChance < itemDropPercent)
            {
                //只从非金币物品里随机（金币带 CoinPickup 组件）
                GameObject nonCoin = null;
                for (int tryCount = 0; tryCount < itemsToDrop.Length; tryCount++)
                {
                    GameObject candidate = itemsToDrop[Random.Range(0, itemsToDrop.Length)];
                    if (candidate != null && candidate.GetComponent<CoinPickup>() == null)
                    {
                        nonCoin = candidate;
                        break;
                    }
                }
                if (nonCoin != null)
                {
                    Instantiate(nonCoin, transform.position, transform.rotation);
                }
            }
        }

        //极低概率爆出武器（Rifle/Submachine），玩家靠近后按 E 拾取
        if (Random.Range(0f, 100f) < weaponDropPercent)
        {
            if (cachedWeaponPickups == null)
            {
                cachedWeaponPickups = new GameObject[]
                {
                    Resources.Load<GameObject>("WeaponPickup/Rifle"),
                    Resources.Load<GameObject>("WeaponPickup/Submachine")
                };
            }
            GameObject pickup = cachedWeaponPickups[Random.Range(0, cachedWeaponPickups.Length)];
            if (pickup != null)
            {
                Instantiate(pickup, transform.position, transform.rotation);
            }
        }

        Destroy(gameObject);

    }

    //兜底销毁：死亡动画事件没触发时，由 Invoke 调用，保证敌人一定离开房间怪物列表
    private void ForceDead()
    {
        Dead();
    }

    private void Shoot()
    {
        if (fireCounter > 0)
        {
            fireCounter -= Time.deltaTime;
        }
        else
        {
            Instantiate(enemyBullet, firePoint.position, firePoint.rotation);
            fireCounter = fireRate;
        }
    
    }
    private void MoveDirection()
    {
        if (PlayerLogic.Instance.transform.position.x > transform.position.x)
        {
            transform.localScale = Vector3.one;

        }
        else
        {
            transform.localScale = new Vector3(-1, 1, 1);
        }

    }
}
