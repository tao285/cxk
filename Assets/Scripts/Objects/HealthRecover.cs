using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealthRecover : MonoBehaviour
{
    public int healthAmount;

    public float waitToCollected = .5f;

    private void Update()
    {
        if (waitToCollected > 0)
        {
            waitToCollected -= Time.deltaTime;
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player"&&waitToCollected<=0)
        {
            PlayerHealthManager.Instance.HealPlayer(healthAmount);

            Destroy(gameObject);

            AudioManager.Instance.PlaySFX(6);
        }
    }
}
