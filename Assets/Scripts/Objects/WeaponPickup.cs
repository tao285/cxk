using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponPickup : MonoBehaviour
{
    public Gun theGun;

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
            //拾取武器：1、已经获得过这个武器 2、新的武器
            bool hasWeapon = false;
            foreach (Gun weaponToCheck in PlayerLogic.Instance.availableWeapons)
            {
                if (theGun.weaponName == weaponToCheck.weaponName)
                {
                    hasWeapon = true;
                }
            }

            if (!hasWeapon)
            {
                Gun gunClone = Instantiate(theGun, PlayerLogic.Instance.gunHand.transform);
                gunClone.transform.position = PlayerLogic.Instance.gunHand.transform.position;
                gunClone.transform.localRotation = Quaternion.Euler(Vector3.zero);//保证和父物体旋转的一致

                PlayerLogic.Instance.availableWeapons.Add(gunClone);//添加在尾部
                PlayerLogic.Instance.currentGun = PlayerLogic.Instance.availableWeapons.Count - 1;
                PlayerLogic.Instance.SwitchWeapon();


            }
            Destroy(gameObject);
        }
    }
}
