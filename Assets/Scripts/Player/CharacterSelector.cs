using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterSelector : MonoBehaviour
{
    public GameObject message;
    private bool canSelect;

    public PlayerLogic playerToSpawn;
    private void Update()
    {
        if (canSelect)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                //记录当前玩家的位置
                Vector3 playerPos = PlayerLogic.Instance.transform.position;

                Destroy(PlayerLogic.Instance.gameObject);

                PlayerLogic newPlayer = Instantiate(playerToSpawn, playerPos, Quaternion.identity);
                PlayerLogic.Instance = newPlayer;
                newPlayer.canMove = true;

                gameObject.SetActive(false);

                CameraLogic.Instance.target = newPlayer.transform;

                CharactorSelectorManager.Instance.activePlayer = newPlayer;
                CharactorSelectorManager.Instance.activeCharacterSelector.gameObject.SetActive(true);
                CharactorSelectorManager.Instance.activeCharacterSelector = this;
            }
        }


    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            message.SetActive(true);
            canSelect = true;
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            message.SetActive(false);
            canSelect = false;
        }
    }
}
