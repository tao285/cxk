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
    public float invincTimeLength = 1.0f;


    protected override void Awake()
    {
        base.Awake();
    }
    private void Start()
    {
        maxHealth = PlayerTracker.Instance.maxHealth;
        currentHealth = PlayerTracker.Instance.currentHealth;

        //currentHealth = maxHealth;
        UILogic.Instance.healthSlider.maxValue = maxHealth;
        UILogic.Instance.healthSlider.value = currentHealth;
        UILogic.Instance.hpText.text = currentHealth.ToString() + "/" + maxHealth.ToString();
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
            currentHealth -= damage;
            AudioManager.Instance.PlaySFX(9);

            invincCounter = invincTimeLength;

            UILogic.Instance.healthSlider.value = currentHealth;
            UILogic.Instance.hpText.text = currentHealth.ToString() + "/" + maxHealth.ToString();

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
    public void MakeInvincible(int length)//想要的无敌时间长度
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
        UILogic.Instance.healthSlider.value = currentHealth;
        UILogic.Instance.hpText.text = currentHealth.ToString() + "/" + maxHealth.ToString();
    }

    public void IncreaseMaxHealth(int amount)
    {
        maxHealth += amount;
        currentHealth = maxHealth;

        UILogic.Instance.healthSlider.maxValue = maxHealth;
        UILogic.Instance.healthSlider.value = currentHealth;
        UILogic.Instance.hpText.text = currentHealth.ToString() + "/" + maxHealth.ToString();

    }
}
