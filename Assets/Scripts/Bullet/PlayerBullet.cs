using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    public float speed = 5.0f;

    protected Rigidbody2D rigi;
    public GameObject enemyHitEffect;

    public int damageToGive;

    protected virtual  void Start()
    {
        rigi = GetComponent<Rigidbody2D>();
    }
    protected virtual void FixedUpdate()
    {
        rigi.velocity = transform.right * speed;
    }
    //protected virtual  void OnBecameInvisible()
    //{
    //    ObjectPool.Instnce.PushObject(gameObject);
    //}
    protected virtual  void OnTriggerEnter2D(Collider2D collision)
    {
        //Destroy(gameObject);
        ObjectPool.Instance.PushObject(gameObject);

        if (collision.tag=="Enemy")
        {
            //生成特效
            Instantiate(enemyHitEffect, transform.position, transform.rotation);

            //对敌人造成伤害
            collision.GetComponent<EnemyLogic>().TakeDamage(damageToGive);
        }
        if (collision.tag=="Boss")
        {
            Instantiate(enemyHitEffect, transform.position, transform.rotation);

            collision.GetComponent<BossLogic>().TakeDamage(damageToGive);
        }
    }
   
}
