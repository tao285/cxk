using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Room : MonoBehaviour
{
    public bool closeWhenEnter;//判断进入时是否关门

    public GameObject[] doors;

    public GameObject mapHider;

    private bool playerInside;
    private Transform doorsRoot;
    private bool doorsRootCached;
    private float nextDoorCheckTime;
    private Transform playerTransform;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            playerInside = true;
            OnPlayerEnter();
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        //关卡开始时玩家可能已经在房间里，不会收到 Enter 回调，这里补一次关门
        if (collision.tag == "Player" && !playerInside)
        {
            OnPlayerEnter();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            playerInside = false;
        }
    }

    private void OnPlayerEnter()
    {
        playerInside = true;

        if (closeWhenEnter)
        {
            //关门只激活 doors 数组里配置的门（即朝向相邻房间的门）；
            //逐个判空，否则异常会中断后面的刷怪
            if (doors != null)
            {
                for (int i = 0; i < doors.Length; i++)
                {
                    if (doors[i] != null)
                    {
                        doors[i].SetActive(true);
                    }
                }
            }
        }

        //刷怪与关门解耦：只要玩家进了房间就生成怪物并打上标记。
        //原先只有 closeWhenEnter 时才刷怪，一旦该标记异常，
        //enemiesSpawned 永远为 false，怪不刷、打完怪门也永远不会开。
        RoomCenter roomCenter = RoomCenter.GetRoomAt(transform.position);
        if (roomCenter != null)
        {
            roomCenter.SpawnEnemies();
        }

        if (mapHider != null)
        {
            mapHider.SetActive(false);
        }
    }

    //独立开门兜底：不依赖 OnTriggerEnter / RoomCenter 的内部标志是否都正常。
    //每 0.2 秒用「玩家实际位置」判断玩家是否在本房间；在自己的范围内时：
    //  1) 先补一次刷怪（幂等），防止 Enter 丢失导致怪压根没生成；
    //  2) 再看本房间是否还有活怪，没有就无条件放下门。
    //解决「进房回调丢失 → 怪没刷/标志没置位 → 空房间门却一直关着」的问题。
    private void Update()
    {
        if (Time.time < nextDoorCheckTime)
        {
            return;
        }
        nextDoorCheckTime = Time.time + 0.2f;

        if (playerTransform == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }
        if (playerTransform == null)
        {
            return;
        }

        //按坐标找到本房间中心；Room 物体本身没有 Collider2D，
        //玩家是否在房内只能用 RoomCenter 的 roomActivator 判定
        RoomCenter center = RoomCenter.GetRoomAt(transform.position);
        if (center == null)
        {
            //连 RoomCenter 都找不到：无怪房或关联失败，门保持放下
            OpenDoors();
            return;
        }

        bool playerHere = center.ContainsPoint(playerTransform.position);
        if (!playerInside && !playerHere)
        {
            return;
        }

        //先补刷怪（幂等）；刚进有怪房时怪还没激活，避免误判成「无怪」提前开门
        center.EnsureEnemiesSpawned();

        if (!center.HasLivingEnemies())
        {
            OpenDoors();
        }
    }

    //开门兜底：把房间 "Doors" 容器下所有门对象一并隐藏。
    //房间轮廓 prefab 的 doors 数组只配置了朝向相邻房间的门，
    //DoubleDoor_V_Left / DoubleDoor_V_Right 之类常常没进数组；
    //用名字包含 "Door" 匹配，才能覆盖全部 4 扇门。
    private void HideAllDoors()
    {
        if (!doorsRootCached)
        {
            doorsRootCached = true;
            doorsRoot = transform.Find("Doors");
        }
        if (doorsRoot == null)
        {
            return;
        }
        for (int i = 0; i < doorsRoot.childCount; i++)
        {
            Transform child = doorsRoot.GetChild(i);
            if (child != null && child.name.Contains("Door"))
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    public void OpenDoors()
    {
        if (doors != null)
        {
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] != null)
                {
                    doors[i].SetActive(false);
                }
            }
        }

        //无条件兜底：不管本房间有没有关过门、有没有怪物，
        //都把 Doors 容器下所有门放下，保证清怪后任意房间的门都不会挡路。
        HideAllDoors();

        //放在循环外：即使 doors 为空数组，也必须解除关门标记
        closeWhenEnter = false;
    }
}
