using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoomBullet :PlayerBullet
{
    //��ը�����µ��ӵ�
    public GameObject smallBullet;
    public float explodeRadius;
    public int bulletNum;

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        //掉落物、敌方攻击和其他玩家子弹都不挡子弹，直接穿过
        if (IsPickup(collision) || IsEnemyAttack(collision) || collision.GetComponent<PlayerBullet>() != null)
        {
            return;
        }

        ObjectPool.Instance.PushObject(gameObject);

        if (collision.tag=="Boss"||collision.tag == "Enemy"||collision.gameObject.layer==LayerMask.NameToLayer("TileMapWall"))//ͬʱ���ǽ��
        {
            //������Ч
            Instantiate(enemyHitEffect, transform.position, transform.rotation);

            Explode();
        }
    }
    private void Explode()
    {
        //����С�ӵ�

        for (int i = 0; i < bulletNum; i++)
        {
            GameObject gb= ObjectPool.Instance.GetObject(smallBullet);

            gb.transform.position = transform.position;
            gb.transform.rotation = transform.rotation;

            //分裂子弹伤害固定为1（对象池复用，显式赋值避免沿用上一次的伤害）
            PlayerBullet splitBullet = gb.GetComponent<PlayerBullet>();
            if (splitBullet != null)
            {
                splitBullet.damageToGive = 1;
            }
        }

        //��Χ�ڲ����˺�

        Collider2D[] hitColliders=Physics2D.OverlapCircleAll(transform.position, explodeRadius);

        foreach (var hit in hitColliders)
        {
            //爆炸伤害同样限制在本房间内，不隔墙伤到隔壁房间的敌人
            if (hit.CompareTag("Enemy") && (!roomBound || RoomCenter.ContainsXY(roomBounds, hit.transform.position)))
            {
                hit.GetComponent<EnemyLogic>().TakeDamage(damageToGive);
            }
        }
    
    }
}
