using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponPickup : MonoBehaviour
{
    public Gun theGun;

    //该掉落物的品质；同名牌拾取时用于升级，丢弃时会保留原品质
    [Range(0, 4)] public int quality = 0;

    public float waitToCollected = .5f;

    //可选：靠近时显示的拾取提示（未配置则不显示）
    public GameObject pickupMessage;

    private bool inPickupZone;

    private void Update()
    {
        if (waitToCollected > 0)
        {
            waitToCollected -= Time.deltaTime;
        }

        //必须靠近并按 E 才拾取，避免走过就自动捡起
        if (inPickupZone && waitToCollected <= 0 && Input.GetKeyDown(KeyCode.E))
        {
            Collect();
        }
    }

    private void Collect()
    {
        //统一的加枪逻辑（含同名升级、背包上限、满了扔出当前手持枪）在 PlayerLogic.AddGun 里处理
        PlayerLogic.Instance.AddGun(theGun, quality);

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            inPickupZone = true;
            if (pickupMessage != null)
            {
                pickupMessage.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            inPickupZone = false;
            if (pickupMessage != null)
            {
                pickupMessage.SetActive(false);
            }
        }
    }
}
