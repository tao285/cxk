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

    public int currentHealth;

    public GameObject deathEffect;
    public GameObject levelExit;

    [Header("冰冻状态")]
    private float frozenCounter;   // 剩余冰冻时间
    private SpriteRenderer sp;     // 用于冻结染色
    private Color originalColor;

    /// <summary>被冰冻：停止移动和射击，并染成冰蓝色</summary>
    public void Freeze(float duration)
    {
        frozenCounter = Mathf.Max(frozenCounter, duration);
        if (sp == null)
        {
            sp = GetComponentInChildren<SpriteRenderer>();
        }
        if (sp != null)
        {
            originalColor = sp.color;
            sp.color = new Color(0.55f, 0.85f, 1f, 1f);
        }
    }

  

    private void Start()
    {
        actions = sequences[currentSequence].actions;
        actionCounter = actions[currentAction].actionLength;
        rigi = GetComponent<Rigidbody2D>();
        ani = GetComponent<Animator>();

        UILogic.Instance.bossHealthSlider.maxValue = currentHealth;
        UILogic.Instance.bossHealthSlider.value = currentHealth;
    }
    private void Update()
    {
        // 冰冻状态：停止移动和射击，倒计时结束后恢复颜色
        if (frozenCounter > 0)
        {
            frozenCounter -= Time.deltaTime;
            if (rigi != null)
            {
                rigi.velocity = Vector2.zero;
            }
            if (frozenCounter <= 0 && sp != null)
            {
                sp.color = originalColor;
            }
            return;
        }

        MoveDirection();
        if (actionCounter > 0)//事件正在发生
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
                ani.SetBool("track", true);//触发追踪动画
            }

            rigi.velocity = moveDirection * actions[currentAction].moveSpeed;

            if (actions[currentAction].canShoot)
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

    public void TakeDamage(int damageAmount)
    {
        AudioManager.Instance.PlaySFX(11);
        currentHealth -= damageAmount;
        ani.SetTrigger("hurt");

        if (currentHealth <= 0)
        {
            ani.SetTrigger("dead");
        }
        else
        {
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
    public void DealyDead()
    {
        gameObject.SetActive(false);
        UILogic.Instance.bossHealthSlider.gameObject.SetActive(false);

        Instantiate(deathEffect, transform.position, transform.rotation);

        if (Vector3.Distance(PlayerLogic.Instance.transform.position, levelExit.transform.position) < 3f)
        {
            levelExit.transform.position += new Vector3(5f, 0, 0);//出口位置改变
        }

        levelExit.SetActive(true);
    }
}
[System.Serializable]
public class BossAction
{
    [Header("Boss Action")]
    public float actionLength;//动作的时间长度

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
    [Header("序列")]
    public BossAction[] actions;
    public int lastSequenceHealth;

}

