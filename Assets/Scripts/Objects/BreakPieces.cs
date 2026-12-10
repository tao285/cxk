using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BreakPieces : MonoBehaviour
{
    private Vector3 moveDirection;//移动的方向

    public float moveSpeed = 3f;

    public float deceleration = 5f;
    public float fadeSpeed = 2;

    public float lifeTime = 2;

    private SpriteRenderer sp;

    private void Start()
    {
        moveDirection.x = Random.Range(-moveSpeed, moveSpeed);//（-3,3）
        moveDirection.y = Random.Range(-moveSpeed, moveSpeed);

        sp = GetComponent<SpriteRenderer>();
    }

    //(1,1)-》(0,0)
    private void Update()
    {
        transform.position += moveDirection * Time.deltaTime;

        //逐渐让移动停止
        moveDirection = Vector3.Lerp(moveDirection, Vector3.zero, deceleration * Time.deltaTime);//插值方法 减速方法

        FadeOut();

    }
    private void FadeOut()
    {
        lifeTime -= Time.deltaTime;

        if (lifeTime <= 0)
        {
            sp.color = new Color(sp.color.r, sp.color.g, sp.color.b, Mathf.MoveTowards(sp.color.a, 0f, fadeSpeed * Time.deltaTime));//让箱子逐渐消失 匀速

            if (sp.color.a == 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
