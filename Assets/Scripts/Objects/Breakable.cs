using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Breakable : MonoBehaviour
{
    public GameObject[] brokenPieces;

    private int maxPieces = 5;//最大生成量

    public bool canDrop;
    public GameObject[] itemToDrop;
    public float itemDropPercent;//掉落概率 60%


    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "PlayerBullet")
        {
            //让箱子破碎
            Smash();
        }
    }
    private void Smash()
    {
        Destroy(gameObject);

        AudioManager.Instance.PlaySFX(2);

        int piecesToDrop = Random.Range(1, maxPieces);
        if (brokenPieces.Length!=0)
        {
            for (int i = 0; i < piecesToDrop; i++)
            {
                int randomPiece = Random.Range(0, brokenPieces.Length);

                Instantiate(brokenPieces[randomPiece], transform.position, transform.rotation);
            }

        }
        
        if (canDrop)
        {
            float dropChance = Random.Range(0, 100);//0_99
            if (dropChance < itemDropPercent)//掉落概率的设置
            { 
            int randomItem = Random.Range(0, itemToDrop.Length);

            Instantiate(itemToDrop[randomItem], transform.position, transform.rotation);
            
            }

        
        }
    }
}
