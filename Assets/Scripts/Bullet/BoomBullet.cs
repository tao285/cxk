using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoomBullet :PlayerBullet
{
    //爆炸产生新的子弹
    public GameObject smallBullet;
    public float explodeRadius;
    public int bulletNum;

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        ObjectPool.Instance.PushObject(gameObject);

        if (collision.tag=="Boss"||collision.tag == "Enemy"||collision.gameObject.layer==LayerMask.NameToLayer("TileMapWall"))//同时检测墙壁
        {
            //生成特效
            Instantiate(enemyHitEffect, transform.position, transform.rotation);

            Explode();
        }
    }
    private void Explode()
    {
        //生成小子弹

        for (int i = 0; i < bulletNum; i++)
        {
            GameObject gb= ObjectPool.Instance.GetObject(smallBullet);

            gb.transform.position = transform.position;
            gb.transform.rotation = transform.rotation;
        }

        //范围内产生伤害

        Collider2D[] hitColliders=Physics2D.OverlapCircleAll(transform.position, explodeRadius);

        foreach (var hit in hitColliders)
        {
            if (hit.CompareTag("Enemy"))
            {
                hit.GetComponent<EnemyLogic>().TakeDamage(damageToGive);
            }
        }
    
    }
}
