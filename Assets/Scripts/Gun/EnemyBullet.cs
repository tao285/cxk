using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    [SerializeField]
    private float speed = 6.0f;

    private Vector3 direction;
    public int damageToGive;

    private Bounds roomBounds;
    private bool roomBound;//发射时所在的房间

    private void Start()
    {
        if (PlayerLogic.Instance != null)
        {
            direction = PlayerLogic.Instance.transform.position - transform.position;
        }


        direction.Normalize();

        //记录发射时所在的房间，之后不能飞出这个房间
        roomBound = RoomCenter.TryGetRoomBounds(transform.position, out roomBounds);
    }
    private void Update()
    {
        transform.position += direction * speed * Time.deltaTime;

        //飞出发射房间就销毁，不能隔着房间打到玩家
        if (roomBound && !RoomCenter.ContainsXY(roomBounds, transform.position))
        {
            Destroy(gameObject);
            return;
        }

        Vector2 offset = new Vector2(direction.x,direction.y);
        float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;//弧度转换为角度
        transform.rotation = Quaternion.Euler(0, 0, angle);//赋值给枪的旋转
    }
    private void OnBecameInvisible()
    {
        Destroy(gameObject);
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        //掉落物、玩家子弹和其他敌方攻击都不挡子弹，直接穿过，不互相抵消
        if (PlayerBullet.IsPickup(collision)
            || collision.GetComponent<PlayerBullet>() != null
            || collision.GetComponent<EnemyBullet>() != null)
        {
            return;
        }

        Destroy(gameObject);

        if (collision.tag == "Player")
        {
            PlayerHealthManager.Instance.TakeDamage(damageToGive);
        }
    }
}
