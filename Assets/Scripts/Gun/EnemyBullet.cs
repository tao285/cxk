using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    [SerializeField]
    private float speed = 6.0f;

    private Vector3 direction;
    public int damageToGive;

    private void Start()
    {
        if (PlayerLogic.Instance != null)
        {
            direction = PlayerLogic.Instance.transform.position - transform.position;
        }


        direction.Normalize();
    }
    private void Update()
    {
        transform.position += direction * speed * Time.deltaTime;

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
        Destroy(gameObject);

        if (collision.tag == "Player")
        {
            PlayerHealthManager.Instance.TakeDamage(damageToGive);
        }
    }
}
