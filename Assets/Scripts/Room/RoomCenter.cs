using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomCenter : MonoBehaviour
{
    public List<GameObject> enemies = new List<GameObject>();

    public Room theRoom;//获取当前房间轮廓

    public bool activeDoor;

    public bool isEndRoom;
    private void Start()
    {
        if (activeDoor)
        {
            theRoom.closeWhenEnter = true;
        }
    }
    private void Update()
    {
        if (enemies.Count > 0)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] == null)
                {
                    enemies.RemoveAt(i);
                }
            }
            if (enemies.Count == 0)
            {
                //AudioManager.Instance.PlaySFX(4);
                theRoom.OpenDoors();
            }
        }

    }
}
