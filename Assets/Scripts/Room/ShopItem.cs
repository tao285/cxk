using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ShopItem : MonoBehaviour
{
    public GameObject buyMessage;

    private bool inBuyZone;

    public int itemCost;

    public bool isHealthRestore,isHealthUpgrade,isWeapon;

    public int healthUpgradeAmount;

    public Gun[] potentialGuns;
    private Gun theGun;
    public Image gunSprite;
    public Text infoText;


    private void Start()
    {
        if (isWeapon)
        {
            int selectWeapon = Random.Range(0, potentialGuns.Length);

            theGun = potentialGuns[selectWeapon];//商品代表的武器

            gunSprite.sprite = theGun.weaponUI;
            infoText.text = "Weapon"+"\n"+theGun.weaponName +"\n-" + theGun.itemCost + "Gold-";
            itemCost = theGun.itemCost;


        }
    }
    private void Update()
    {
        if (inBuyZone)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                //判断是否有足够的金币
                if (LevelManager.Instance.currentCoins >= itemCost)
                {
                    LevelManager.Instance.SpendCoins(itemCost);

                    if (isHealthRestore)
                    {
                        PlayerHealthManager.Instance.HealPlayer(PlayerHealthManager.Instance.maxHealth);
                    }
                    if (isHealthUpgrade)
                    {
                        PlayerHealthManager.Instance.IncreaseMaxHealth(healthUpgradeAmount);
                    
                    }
                    if (isWeapon)
                    {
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
                    }

                    gameObject.SetActive(false);

                    inBuyZone = false;
                }
                else
                {
                    AudioManager.Instance.PlaySFX(7);
                }
            
            }
        
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            buyMessage.SetActive(true);

            inBuyZone = true;
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            buyMessage.SetActive(false);
            inBuyZone = false;
        }
    }
}
