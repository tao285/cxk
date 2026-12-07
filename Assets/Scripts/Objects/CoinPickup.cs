using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoinPickup : MonoBehaviour
{
    public int coinValue=1;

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
        if (collision.tag == "Player" && waitToCollected <= 0)
        {
            //Ôö¼Ó½ð±Ò
            LevelManager.Instance.GetCoins(coinValue);

            Destroy(gameObject);

            AudioManager.Instance.PlaySFX(5);
        }
    }
}
