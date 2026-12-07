using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Gun : MonoBehaviour
{
    public GameObject bullet;
    public Transform firePoint;//射击位置

    private float shootCounter;//计时器 0.5
    public float intervalShootTime;//间隔时间

    public bool runningFire, singleFire;

    public Sprite weaponUI;
    public string weaponName;
    public int itemCost;

    private void Update()
    {
        if (LevelManager.Instance != null && PlayerLogic.Instance != null && !LevelManager.Instance.isPause && PlayerLogic.Instance.canMove)
        {
            if (runningFire)
            {
                if (shootCounter > 0)
                {
                    shootCounter -= Time.deltaTime;
                }
                else
                {
                    if (Input.GetMouseButton(0))
                    {
                        AudioManager.Instance.PlaySFX(0);

                        //Instantiate(bullet, firePoint.position, firePoint.rotation);
                        GameObject gb= ObjectPool.Instance.GetObject(bullet);
                        gb.transform.position = firePoint.position;
                        gb.transform.rotation = firePoint.rotation;
                       

                        shootCounter = intervalShootTime;
                    }

                }
            }
            else if (singleFire)
            {
                if (Input.GetMouseButtonDown(0))

                {
                    AudioManager.Instance.PlaySFX(0);

                    //Instantiate(bullet, firePoint.position, firePoint.rotation);
                    GameObject gb = ObjectPool.Instance.GetObject(bullet);
                    gb.transform.position = firePoint.position;
                    gb.transform.rotation = firePoint.rotation;
                }
            }
            
        }
    }
}
