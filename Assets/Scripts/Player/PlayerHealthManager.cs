using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealthManager : Singleton<PlayerHealthManager>
{
    //public static PlayerHealthManager instance { private set; get; }
    public int currentHealth;
    public int maxHealth;

    [Header("无敌状态")]
    private float invincCounter;
    public float invincTimeLength = 1.5f;


    protected override void Awake()
    {
        base.Awake();
    }
    private void Start()
    {
        maxHealth = PlayerTracker.Instance.maxHealth;
        currentHealth = PlayerTracker.Instance.currentHealth;

        //currentHealth = maxHealth;
        RefreshHealthUI();
    }
    private void Update()
    {
        if (invincCounter > 0)
        {
            invincCounter -= Time.deltaTime;
            if (invincCounter <= 0 && PlayerLogic.Instance != null)
            {
                PlayerLogic.Instance.spriteR.color = new Color(PlayerLogic.Instance.spriteR.color.r, PlayerLogic.Instance.spriteR.color.g, PlayerLogic.Instance.spriteR.color.b, 1);
            }

        }
    }
    public void TakeDamage(int damage)
    {       

        if (invincCounter <= 0)
        {
            //商店护盾道具：本次伤害有 damageDodgeChance 概率完全不掉血（不消耗 Bob 的 R 技能护盾）
            //先于护盾判定，触发时视为"没挨打"，并给一次短暂无敌，避免同一段接触伤害反复掷骰
            float dodgeChance = PlayerTracker.DamageDodgeChance;
            if (dodgeChance > 0f && Random.value < dodgeChance)
            {
                invincCounter = invincTimeLength;
                AudioManager.Instance.PlaySFX(6);
                if (PlayerLogic.Instance != null)
                {
                    DamageNumber.SpawnText(PlayerLogic.Instance.transform.position + new Vector3(0f, 1f, 0f),
                        "闪避!", new Color(0.55f, 0.9f, 1f));
                    PlayerLogic.Instance.spriteR.color = new Color(PlayerLogic.Instance.spriteR.color.r,
                        PlayerLogic.Instance.spriteR.color.g, PlayerLogic.Instance.spriteR.color.b, .5f);
                }
                return;
            }

            //Bob 的 R 技能护盾：伤害先由护盾吸收，护盾没破前不扣血
            if (PlayerLogic.Instance != null && PlayerLogic.Instance.AbsorbDamageWithShield(damage))
            {
                invincCounter = invincTimeLength;//护盾吸收后同样给短暂无敌，避免每帧连扣瞬间破盾
                AudioManager.Instance.PlaySFX(3);
                RefreshHealthUI();
                return;
            }

            currentHealth -= damage;
            AudioManager.Instance.PlaySFX(9);

            invincCounter = invincTimeLength;

            RefreshHealthUI();

            //将玩家半隐身
            PlayerLogic.Instance.spriteR.color = new Color(PlayerLogic.Instance.spriteR.color.r, PlayerLogic.Instance.spriteR.color.g, PlayerLogic.Instance.spriteR.color.b, .5f);
            PlayerLogic.Instance.ani.Play("hurt");
            if (currentHealth <= 0)
            {
                AudioManager.Instance.PlaySFX(8);
                //FindFirstObjectByType<PlayerLogic>().gameObject.SetActive(false);
                PlayerLogic.Instance.gameObject.SetActive(false);
                UILogic.Instance.deathScreen.gameObject.SetActive(true);

                AudioManager.Instance.GameOver();
            }
        }
       
    }
    public void MakeInvincible(float length)//想要的无敌时间长度
    {
        invincCounter = length;
        PlayerLogic.Instance.spriteR.color = new Color(PlayerLogic.Instance.spriteR.color.r, PlayerLogic.Instance.spriteR.color.g, PlayerLogic.Instance.spriteR.color.b, .5f);
    }

    public void HealPlayer(int amount)//治疗玩家
    {
        currentHealth += amount;

        if (currentHealth >= maxHealth)
        {
            currentHealth = maxHealth;
        }
        RefreshHealthUI();
    }

    public void IncreaseMaxHealth(int amount, bool healToFull = true)
    {
        maxHealth += amount;
        if (healToFull)
        {
            currentHealth = maxHealth;
        }

        RefreshHealthUI();
    }

    private void RefreshHealthUI()
    {
        if (UILogic.Instance != null)
        {
            UILogic.Instance.RefreshHealthBar();
        }
    }
}
