using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SmallBullet :PlayerBullet
{
    private Vector2 bulletDirection;
    protected override void Start()
    {
        base.Start();
        bulletDirection = Random.insideUnitCircle.normalized;//�������
    }
    protected override void FixedUpdate()
    {
        if (!CheckRoomBounds())
        {
            return;
        }
        rigi.velocity = bulletDirection * speed;
    }
}
