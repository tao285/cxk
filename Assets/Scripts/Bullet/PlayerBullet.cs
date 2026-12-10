using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    public float speed = 5.0f;

    protected Rigidbody2D rigi;
    public GameObject enemyHitEffect;

    public int damageToGive;

    protected Bounds roomBounds;
    protected bool roomBound;//是否已经记录发射时所在的房间

    protected virtual void Start()
    {
        rigi = GetComponent<Rigidbody2D>();
    }

    //对象池复用子弹时会重新启用，这里重置房间记录
    protected virtual void OnEnable()
    {
        roomBound = false;
    }

    //限制子弹只能待在发射时所在的房间内，不能穿墙或跨房间打
    protected bool CheckRoomBounds()
    {
        if (!roomBound)
        {
            if (RoomCenter.TryGetRoomBounds(transform.position, out roomBounds))
            {
                roomBound = true;
            }
            else if (!RoomCenter.HasActiveRooms)
            {
                //没有房间信息的场景（例如 Boss 场景）保持原有行为
                return true;
            }
            else
            {
                //玩家站在房间外（走廊）开枪：子弹只能在出生点附近，不能打进房间
                roomBounds = new Bounds(transform.position, new Vector3(1f, 1f, 0f));
                roomBound = true;
            }
        }

        if (!RoomCenter.ContainsXY(roomBounds, transform.position))
        {
            ObjectPool.Instance.PushObject(gameObject);
            return false;
        }
        return true;
    }

    protected virtual void FixedUpdate()
    {
        if (!CheckRoomBounds())
        {
            return;
        }
        rigi.velocity = transform.right * speed;
    }
    //protected virtual  void OnBecameInvisible()
    //{
    //    ObjectPool.Instnce.PushObject(gameObject);
    //}
    //玩家子弹和敌方攻击（敌弹）相撞时双方都穿过，不互相抵消
    public static bool IsEnemyAttack(Collider2D collision)
    {
        return collision != null && collision.GetComponent<EnemyBullet>() != null;
    }

    //碰撞到的是地面掉落物（金币/武器/药瓶）时子弹应穿过去，不被拦截
    public static bool IsPickup(Collider2D collision)
    {
        if (collision == null)
        {
            return false;
        }
        return collision.GetComponent<CoinPickup>() != null
            || collision.GetComponent<WeaponPickup>() != null
            || collision.GetComponent<HealthRecover>() != null;
    }

    protected virtual  void OnTriggerEnter2D(Collider2D collision)
    {
        //掉落物和敌方攻击都不挡子弹，直接穿过（不会被敌弹抵消）
        if (IsPickup(collision) || IsEnemyAttack(collision))
        {
            return;
        }
        //玩家子弹之间也不互相抵消
        if (collision.GetComponent<PlayerBullet>() != null)
        {
            return;
        }

        //Destroy(gameObject);
        ObjectPool.Instance.PushObject(gameObject);

        if (collision.tag=="Enemy")
        {
            //命中特效
            Instantiate(enemyHitEffect, transform.position, transform.rotation);

            //对敌人造成伤害
            collision.GetComponent<EnemyLogic>().TakeDamage(damageToGive);
            DamageNumber.Spawn(collision.transform.position + Vector3.up * 0.8f, damageToGive, 0);
        }
        if (collision.tag=="Boss")
        {
            Instantiate(enemyHitEffect, transform.position, transform.rotation);

            collision.GetComponent<BossLogic>().TakeDamage(damageToGive);
            DamageNumber.Spawn(collision.transform.position + Vector3.up * 0.8f, damageToGive, 0);
        }
    }
   
}
