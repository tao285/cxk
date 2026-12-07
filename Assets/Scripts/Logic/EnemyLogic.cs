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

    [Header("远程攻击")]
    public bool canShoot;
    public GameObject enemyBullet;
    public Transform firePoint;
    private float fireCounter;
    public float fireRate;
    public float fireRange;

    [Header("躲避")]
    public bool canRunAway;
    public float rangeToRunAway;

    [Header("随机移动")]
    public bool canWander;
    public float wanderLength, pauseLength;
    private float wanderCounter, pauseCounter;
    private Vector3 wanderDirection;

    [Header("巡逻")]
    public bool canPatrol;
    public Transform[] patrolPoint;
    private int currentPatrolPoint;

    public int health;
    public bool canDropItem;
    public float itemDropPercent;
    public GameObject[] itemsToDrop;

    private void Start()
    {
        rigi = GetComponent<Rigidbody2D>();
        ani = GetComponent<Animator>();
        sp = GetComponentInChildren<SpriteRenderer>();

        playerTrans = FindFirstObjectByType<PlayerLogic>().transform;

        if (canWander)
        {
            pauseCounter = Random.Range(pauseLength * .5f, pauseLength * 1.5f);
        }
    }
    private void Update()
    {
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
                    if (wanderCounter > 0)//进行移动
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
                        currentPatrolPoint++;//到达下一个巡逻点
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

        rigi.velocity = moveDirection * moveSpeed;

        //调用动画
        if (moveDirection != Vector3.zero)
        {
            ani.SetBool("isMoving", true);
        }
        else
        {
            ani.SetBool("isMoving", false);
        }

        //射击
        if (canShoot&&Vector3.Distance(playerTrans.position, transform.position)<fireRange)
        {
            Shoot();
        }
        }
    }
    public void TakeDamage(int damage)
    {
        health -= damage;
        ani.SetTrigger("hurt");

        AudioManager.Instance.PlaySFX(3);

        if (health <= 0)
        {
            ani.SetTrigger("dead");
           
        }

    }
    public void Dead()
    {
        if (canDropItem)
        {
            float dropChance = Random.Range(0, 100);

            if (dropChance < itemDropPercent)
            {
                int randomItem = Random.Range(0, itemsToDrop.Length);

                Instantiate(itemsToDrop[randomItem], transform.position, transform.rotation);
            }
        }
        Destroy(gameObject);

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
