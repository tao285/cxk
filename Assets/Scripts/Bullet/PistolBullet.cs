using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PistolBullet : PlayerBullet
{  
    protected override void Start()
    {
        base.Start();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        base.OnTriggerEnter2D(collision);
    }
}
