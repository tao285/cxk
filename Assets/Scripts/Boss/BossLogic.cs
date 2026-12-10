using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossLogic : MonoBehaviour
{
    [HideInInspector]public BossAction[] actions;
    public BossSequence[] sequences;
    private int currentAction,currentSequence;

    private float actionCounter;
    private float shootCounter;

    private Rigidbody2D rigi;
    private Animator ani;
    private Vector2 moveDirection;

    [Header("受击反馈")]
    public float hitFlashDuration = 0.18f;
    public Color hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    private SpriteRenderer sp;
    private Color originalColor;
    private Coroutine hitFlashRoutine;

    public int currentHealth;
    private bool isDead;//是否已死亡，防止连发子弹的受击动画打断死亡动画

    public GameObject deathEffect;
    public GameObject levelExit;

    [Header("Boss Skills")]
    public Transform skillSpawnPoint;
    public float maxHealth;
    public float globalSkillLockTime = 1.2f;
    public float fireballCooldownTime = 3f;
    public float waveCooldownTime = 4f;
    public float ultimateCooldownTime = 6f;

    [Header("开场延迟")]
    public float startAttackDelay = 2f;
    private float startAttackTimer;
    private DamagePlayer contactDamage;

    private float globalSkillLock;
    private float skillCastingTime;
    private float fireballCooldown;
    private float waveCooldown;
    private float ultimateCooldown;
    private bool halfHealthReached;
    private int nextSkillIndex;


    private void Start()
    {
        //Boss 也是怪物，同样按已通过的大关数加血（在设置血条之前）
        if (PlayerTracker.Instance != null)
        {
            currentHealth += PlayerTracker.Instance.LevelHealthBonus;
        }

        actions = sequences[currentSequence].actions;
        actionCounter = actions[currentAction].actionLength;
        rigi = GetComponent<Rigidbody2D>();
        ani = GetComponent<Animator>();
        sp = GetComponentInChildren<SpriteRenderer>();
        originalColor = sp != null ? sp.color : Color.white;

        UILogic.Instance.bossHealthSlider.maxValue = currentHealth;
        UILogic.Instance.bossHealthSlider.value = currentHealth;

        maxHealth = currentHealth;
        fireballCooldown = 0f;
        waveCooldown = 0f;
        ultimateCooldown = 0f;
        globalSkillLock = 0f;
        skillCastingTime = 0f;
        halfHealthReached = false;
        nextSkillIndex = 0;

        startAttackTimer = startAttackDelay;
        contactDamage = GetComponent<DamagePlayer>();
        if (contactDamage != null && startAttackTimer > 0f)
        {
            contactDamage.enabled = false;
        }
    }
    private void Update()
    {
        //进入 Boss 房后先待机 2 秒：不追击、不射击、不放技能，接触伤害也暂时关闭
        if (startAttackTimer > 0f)
        {
            startAttackTimer -= Time.deltaTime;
            if (rigi != null)
            {
                rigi.velocity = Vector2.zero;
            }
            if (ani != null)
            {
                ani.SetBool("track", false);
            }
            if (startAttackTimer <= 0f && contactDamage != null)
            {
                contactDamage.enabled = true;
            }
            return;
        }
        if (skillCastingTime > 0)
        {
            skillCastingTime -= Time.deltaTime;
        }
        if (globalSkillLock > 0)
        {
            globalSkillLock -= Time.deltaTime;
        }
        UpdateBossSkills();

        MoveDirection();
        if (actionCounter > 0)//�¼����ڷ���
        {
            moveDirection = Vector2.zero;
            actionCounter -= Time.deltaTime;
         
            if (actions[currentAction].canMove)
            {
                if (actions[currentAction].canChasePlayer)
                {
                    moveDirection = (PlayerLogic.Instance.transform.position - transform.position).normalized;
                }
                else if (actions[currentAction].canMovePoints && Vector3.Distance(transform.position, actions[currentAction].moveToPoint.position) > .5f)
                {
                    moveDirection = (actions[currentAction].moveToPoint.position - transform.position).normalized;

                }
            }
            else
            {
                ani.SetBool("track", true);//����׷�ٶ���
            }

            rigi.velocity = moveDirection * actions[currentAction].moveSpeed * PlayerLogic.EnemySpeedMultiplier;

            if (actions[currentAction].canShoot && skillCastingTime <= 0)
            {
                shootCounter -= Time.deltaTime;
                if (shootCounter <= 0)
                {                   
                        //Instantiate(bullet, firePoint.position, firePoint.rotation);
                        GameObject gb = ObjectPool.Instance.GetObject(actions[currentAction].itemToShoot);
                        gb.transform.position = actions[currentAction].shootPoint.position;
                        gb.transform.rotation = actions[currentAction].shootPoint.rotation;

                        shootCounter = actions[currentAction].shootCoolTime;
                                      
                }

            }
        }
        else
        {
            ani.SetBool("track", false);
            currentAction++;
            if (currentAction >= actions.Length)
            {
                currentAction = 0;
            }
            actionCounter = actions[currentAction].actionLength;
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

    //两个小技能开局可用，大技能半血解锁；三者各有冷却，并由全局锁错开释放。
    private void UpdateBossSkills()
    {
        if (isDead || PlayerLogic.Instance == null)
        {
            return;
        }

        if (fireballCooldown > 0)
        {
            fireballCooldown -= Time.deltaTime;
        }
        if (waveCooldown > 0)
        {
            waveCooldown -= Time.deltaTime;
        }
        if (ultimateCooldown > 0)
        {
            ultimateCooldown -= Time.deltaTime;
        }

        //首次打到半血：解锁大技能并掉落 3 瓶每瓶 +1 血的药水
        if (!halfHealthReached && maxHealth > 0 && currentHealth <= maxHealth * 0.5f)
        {
            halfHealthReached = true;
            DropHalfHealthPotions();
        }

        if (globalSkillLock > 0 || skillCastingTime > 0)
        {
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            int index = (nextSkillIndex + i) % 3;
            bool canCast = false;
            if (index == 0)
            {
                canCast = fireballCooldown <= 0;
            }
            else if (index == 1)
            {
                canCast = waveCooldown <= 0;
            }
            else
            {
                canCast = halfHealthReached && ultimateCooldown <= 0;
            }

            if (!canCast)
            {
                continue;
            }

            CastSkill(index);
            nextSkillIndex = (index + 1) % 3;
            break;
        }
    }

    private void CastSkill(int index)
    {
        Vector3 spawnPos = skillSpawnPoint != null
            ? skillSpawnPoint.position
            : transform.position + new Vector3(0f, 0f, 0f);
        Vector2 toPlayer = (Vector2)PlayerLogic.Instance.transform.position - (Vector2)spawnPos;
        if (toPlayer.sqrMagnitude < 0.0001f)
        {
            toPlayer = Vector2.right;
        }
        else
        {
            toPlayer.Normalize();
        }

        if (index == 0)
        {
            //火球凝聚发射：追踪飞行，伤害 1，特效放大
            BossSkillEffect.Spawn(
                "FireballCast", spawnPos, BossSkillEffect.SkillKind.Projectile,
                6, 7, 42, 24f, 1, toPlayer, 6f, 0.45f, 0, true, 2f);
            fireballCooldown = fireballCooldownTime;
            globalSkillLock = Mathf.Max(globalSkillLockTime, 0.9f);
            skillCastingTime = Mathf.Max(skillCastingTime, 0.5f);
        }
        else if (index == 1)
        {
            //火浪：直线推进，伤害 2，特效放大
            Vector2 waveDir = new Vector2(Mathf.Sign(toPlayer.x), 0f);
            if (waveDir.x == 0f)
            {
                waveDir = Vector2.right;
            }
            BossSkillEffect.Spawn(
                "FireWave", spawnPos, BossSkillEffect.SkillKind.Wave,
                6, 10, 60, 30f, 2, waveDir, 5f, 0.7f, 0, false, 2f);
            waveCooldown = waveCooldownTime;
            globalSkillLock = Mathf.Max(globalSkillLockTime, 1.1f);
            skillCastingTime = Mathf.Max(skillCastingTime, 0.7f);
        }
        else
        {
            //火焰能量聚集：半血解锁，改为陨石从天而降；落地后大范围爆炸，伤害 3（数值上限）
            //陨石下落阶段不造成伤害，只有爆炸瞬间命中范围内的玩家才扣血
            Vector2 meteorTarget = PlayerLogic.Instance.transform.position;
            Vector3 meteorStart = new Vector3(meteorTarget.x, meteorTarget.y + 7f, 0f);
            BossSkillEffect.Spawn(
                "FlameGather", meteorStart, BossSkillEffect.SkillKind.Meteor,
                6, 10, 60, 30f, 3, Vector2.zero, 0f, 3.5f, 35, false, 1.5f, meteorTarget);
            ultimateCooldown = ultimateCooldownTime;
            globalSkillLock = Mathf.Max(globalSkillLockTime, 2.2f);
            skillCastingTime = Mathf.Max(skillCastingTime, 2.4f);
        }
    }

    private void DropHalfHealthPotions()
    {
        Sprite[] potionSprites = Resources.LoadAll<Sprite>("Art/Objects/Pickups/PotionS_Blue");
        Sprite potionSprite = potionSprites != null && potionSprites.Length > 0
            ? potionSprites[0]
            : Resources.Load<Sprite>("Art/Objects/Pickups/PotionS_Blue");

        for (int i = 0; i < 3; i++)
        {
            GameObject potion = new GameObject("BossHalfHealthPotion");
            potion.layer = 10;
            potion.transform.position = transform.position + new Vector3((i - 1) * 0.8f, -0.6f, 0f);

            SpriteRenderer renderer = potion.AddComponent<SpriteRenderer>();
            renderer.sprite = potionSprite;
            renderer.sortingLayerName = "Objects";
            renderer.sortingOrder = 10;

            BoxCollider2D collider = potion.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.56f, 0.81f);

            HealthRecover recover = potion.AddComponent<HealthRecover>();
            recover.healthAmount = 1;
            recover.waitToCollected = 0.5f;
        }
    }

    public void TakeDamage(int damageAmount)
    {
        //已经死亡后忽略后续命中，避免连发的 hurt 动画打断死亡动画
        if (isDead)
        {
            return;
        }

        AudioManager.Instance.PlaySFX(11);
        currentHealth -= damageAmount;

        if (currentHealth <= 0)
        {
            //致命一击：清掉残留的受击 trigger，确保立即进入死亡动画
            isDead = true;
            ani.ResetTrigger("hurt");
            ani.SetTrigger("dead");
            if (rigi != null)
            {
                rigi.velocity = Vector2.zero;
            }
        }
        else
        {
            ani.SetTrigger("hurt");
            PlayHitFlash();
            if (currentHealth <= sequences[currentSequence].lastSequenceHealth&&currentSequence<sequences.Length-1)
            {
                currentSequence++;
                actions = sequences[currentSequence].actions;
                currentAction = 0;
                actionCounter = actions[currentAction].actionLength;
            }
        
        }
        UILogic.Instance.bossHealthSlider.value = currentHealth;
    }

    //受击反馈：闪红两下，让命中更明显
    private void PlayHitFlash()
    {
        //Boss 体型更大，碎片爆炸也放大
        HitEffect.Spawn(transform.position + Vector3.up * 0.5f, hitFlashColor, 2f);

        if (sp == null)
        {
            return;
        }
        if (hitFlashRoutine != null)
        {
            StopCoroutine(hitFlashRoutine);
            sp.color = originalColor;
        }
        hitFlashRoutine = StartCoroutine(HitFlash());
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

    public void DealyDead()
    {
        gameObject.SetActive(false);
        UILogic.Instance.bossHealthSlider.gameObject.SetActive(false);

        Instantiate(deathEffect, transform.position, transform.rotation);

        if (Vector3.Distance(PlayerLogic.Instance.transform.position, levelExit.transform.position) < 3f)
        {
            levelExit.transform.position += new Vector3(5f, 0, 0);//����λ�øı�
        }

        levelExit.SetActive(true);
    }
}
[System.Serializable]
public class BossAction
{
    [Header("Boss Action")]
    public float actionLength;//������ʱ�䳤��

    public bool canMove;
    public bool canChasePlayer;
    public bool canMovePoints;

    public float moveSpeed;
    public Transform moveToPoint;

    public bool canShoot;
    public Transform shootPoint;
    public float shootCoolTime;
    public GameObject itemToShoot;



}
[System.Serializable]
public class BossSequence
{
    [Header("����")]
    public BossAction[] actions;
    public int lastSequenceHealth;

}

