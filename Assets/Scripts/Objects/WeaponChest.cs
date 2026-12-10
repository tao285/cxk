using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponChest : MonoBehaviour
{
    public GameObject text;

    public Transform spawnPoint;

    public WeaponPickup[] potentialWeapons;

    private bool canOpen,isOpen;

    private Animator ani;
    private int gunSelect;

    private void Start()
    {
        ani = GetComponent<Animator>();
    }

    private void Update()
    {
        if (canOpen&&!isOpen)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                gunSelect = Random.Range(0, potentialWeapons.Length);
             
                isOpen = true;

                ani.SetBool("isOpen", isOpen);

                StartCoroutine(SpawnWeapon());
            }
        
        }
    }
    IEnumerator SpawnWeapon()
    {
        yield return new WaitForSeconds(1.5f);
        Instantiate(potentialWeapons[gunSelect], spawnPoint.position, spawnPoint.rotation);

    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            text.SetActive(true);

            canOpen = true;
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            text.SetActive(false);

            canOpen = false;
        }
    }
}
