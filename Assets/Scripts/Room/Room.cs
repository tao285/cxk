using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Room : MonoBehaviour
{
    public bool closeWhenEnter;//判断进入后关闭房间

    public GameObject[] doors;

    public GameObject mapHider;


    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            //切换摄像机视角 判断房间是否应该关闭 
            //CameraLogic.Instance.ChangeTarget(transform);

            if (closeWhenEnter)
            {
                foreach (GameObject door in doors)
                {
                    door.SetActive(true);
                }
            }
            mapHider.SetActive(false);
        }
    }
    public void OpenDoors()
    {
        foreach (GameObject door in doors)
        {
            door.SetActive(false);

            closeWhenEnter = false;
        }

    }
}
