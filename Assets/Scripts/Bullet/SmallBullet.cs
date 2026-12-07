using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SmallBullet :PlayerBullet
{
    private Vector2 bulletDirection;
    protected override void Start()
    {
        base.Start();
        bulletDirection = Random.insideUnitCircle.normalized;//Ëæ»ú·½Ïò
    }
    protected override void FixedUpdate()
    {
      
        rigi.velocity = bulletDirection * speed;
    }
}
