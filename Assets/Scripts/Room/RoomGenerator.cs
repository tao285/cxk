using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RoomGenerator : MonoBehaviour
{
    public GameObject layoutRoom;
    private GameObject endRoom;
    private List<GameObject> shopRooms = new List<GameObject>();
    private List<GameObject> rewardRooms = new List<GameObject>();
    public Transform generationPoint;

    [Header("商店与奖励房")]
    public bool includeShopRoom = true;//是否生成商店与宝箱奖励房
    //按关卡房间总数限制特殊房(商店 + 宝箱)合计数量
    public int smallRoomCount = 5;//小关卡房间数阈值
    public int smallRoomSpecialCap = 1;//小关卡最多1个特殊房(宝箱或商店二选一)
    public int midRoomSpecialCap = 2;//中间关卡最多2个特殊房
    public int largeRoomCount = 10;//大关卡房间数阈值
    public int largeRoomSpecialCap = 3;//大关卡最多3个特殊房
    public bool requireBothSpecialTypes = true;//大关卡必须同时有商店与宝箱
    public Color startColor, endColor,shopColor,rewardColor;
    public RoomCenter rewardCenter;//宝箱奖励房中心（无怪）
    public GameObject chestPrefab;//奖励房中的宝箱

    public enum Direction { up,down,right,left}
    public List<GameObject> layoutRoomObjects = new List<GameObject>();
    public List<GameObject> generatedOutlines = new List<GameObject>();

    public Direction selectedDir;

    public float offsetX, offsetY;

    public int distanceToEnd;

    public LayerMask whatIsRoom;

    public RoomPrefabs rooms;

    public RoomCenter startCenter,endCenter,shopCenter;
    public RoomCenter[] potentialCenter;

    private void Start()
    {
        Instantiate(layoutRoom, generationPoint.position, generationPoint.rotation).GetComponent<SpriteRenderer>().color=startColor;

        selectedDir = (Direction)Random.Range(0, 4);
        MoveGenerationPoint();
        for (int i = 0; i < distanceToEnd; i++)
        {
            GameObject newRoomLayout=Instantiate(layoutRoom, generationPoint.position, generationPoint.rotation);
            layoutRoomObjects.Add(newRoomLayout);

            //找到最后一个房间
            if (i + 1 == distanceToEnd)
            {
                newRoomLayout.GetComponent<SpriteRenderer>().color = endColor;
                layoutRoomObjects.RemoveAt(layoutRoomObjects.Count - 1);//剔除的目的是 单独为某一类生成房间轮廓

                endRoom = newRoomLayout;
            }

            selectedDir = (Direction)Random.Range(0, 4);
            MoveGenerationPoint();

            while (Physics2D.OverlapCircle(generationPoint.position, .3f,whatIsRoom))//true 说明生成点已经存在collider
            {
                MoveGenerationPoint();
            }
        }

        //按关卡房间总数限制特殊房(商店 + 宝箱)的合计数量
        AssignSpecialRooms();

        //生成外轮廓
        CreateRoomOutline(Vector3.zero);//初始房间

        foreach(GameObject room in layoutRoomObjects )
        {
            CreateRoomOutline(room.transform.position);
        }


        CreateRoomOutline(endRoom.transform.position);

        foreach (GameObject outline in generatedOutlines)
        {
            bool generateCenter = true;
            if (outline.transform.position == Vector3.zero)
            {
                Instantiate(startCenter, outline.transform.position, transform.rotation).theRoom = outline.GetComponent<Room>();
                generateCenter = false;
            }
            if (outline.transform.position == endRoom.transform.position)
            {
                Instantiate(endCenter, outline.transform.position, transform.rotation).theRoom = outline.GetComponent<Room>();
                generateCenter = false;
            }
            bool isShop = false, isReward = false;
            foreach (GameObject s in shopRooms)
            {
                if (s != null && s.transform.position == outline.transform.position) { isShop = true; break; }
            }
            foreach (GameObject r in rewardRooms)
            {
                if (r != null && r.transform.position == outline.transform.position) { isReward = true; break; }
            }

            if (isShop && shopCenter != null)
            {
                Instantiate(shopCenter, outline.transform.position, transform.rotation).theRoom = outline.GetComponent<Room>();
                generateCenter = false;
            }
            else if (isReward)
            {
                //宝箱奖励房：无怪的房间中心 + 一个宝箱
                RoomCenter rewardRoomCenter = rewardCenter != null ? rewardCenter : startCenter;
                if (rewardRoomCenter != null)
                {
                    Instantiate(rewardRoomCenter, outline.transform.position, transform.rotation).theRoom = outline.GetComponent<Room>();
                }
                if (chestPrefab != null)
                {
                    Instantiate(chestPrefab, outline.transform.position, transform.rotation);
                }
                generateCenter = false;
            }

            if (generateCenter)
            {
                if (potentialCenter != null && potentialCenter.Length > 0)
                {
                    int centerSelect = Random.Range(0, potentialCenter.Length);
                    Instantiate(potentialCenter[centerSelect], outline.transform.position, transform.rotation).theRoom = outline.GetComponent<Room>();
                }
            }
        }


    }

    //按关卡房间总数限制特殊房(商店+宝箱)数量：
    //小关卡(<=smallRoomCount)最多 smallRoomSpecialCap 个，且只出现商店或宝箱之一；
    //中间关卡最多 midRoomSpecialCap 个；
    //大关卡(>=largeRoomCount)最多 largeRoomSpecialCap 个，且两种房间必须同时存在。
    private int GetSpecialRoomCap(int totalRooms)
    {
        int small = Mathf.Max(1, smallRoomCount);
        int large = Mathf.Max(small + 1, largeRoomCount);
        if (totalRooms <= small)
        {
            return Mathf.Max(0, smallRoomSpecialCap);
        }
        if (totalRooms >= large)
        {
            return Mathf.Max(0, largeRoomSpecialCap);
        }
        return Mathf.Clamp(midRoomSpecialCap, 0, Mathf.Max(0, largeRoomSpecialCap));
    }

    private void AssignSpecialRooms()
    {
        shopRooms.Clear();
        rewardRooms.Clear();

        int count = layoutRoomObjects.Count;
        if (!includeShopRoom || count <= 0)
        {
            return;
        }

        //起始房与终点房不参与分配，但要计入关卡房间总数
        int totalRooms = count + 1 + (endRoom != null ? 1 : 0);
        int cap = Mathf.Clamp(GetSpecialRoomCap(totalRooms), 0, count);
        bool needBoth = totalRooms >= Mathf.Max(1, largeRoomCount)
                        && requireBothSpecialTypes && cap >= 2;

        //0=商店，1=宝箱奖励房
        List<int> types = new List<int>();
        if (needBoth || cap >= 2)
        {
            types.Add(0);
            types.Add(1);
        }
        else if (cap == 1)
        {
            //小关卡：只出现一个，商店或宝箱二选一
            types.Add(Random.value < 0.5f ? 0 : 1);
        }
        for (int i = types.Count; i < cap; i++)
        {
            types.Add(Random.value < 0.5f ? 0 : 1);
        }

        //洗牌，避免房间类型与位置固定绑定
        for (int i = types.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = types[i];
            types[i] = types[j];
            types[j] = tmp;
        }

        int[] kind = new int[count];//-1=普通，0=商店，1=宝箱奖励房
        for (int i = 0; i < count; i++)
        {
            kind[i] = -1;
        }

        //等间隔分散到关卡里，避免特殊房挤在一起
        float step = (float)(count + 1) / (types.Count + 1);
        for (int k = 0; k < types.Count; k++)
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt(step * (k + 1)) - 1, 0, count - 1);
            if (kind[idx] != -1)
            {
                for (int probe = 0; probe < count; probe++)
                {
                    int candidate = (idx + probe) % count;
                    if (kind[candidate] == -1)
                    {
                        idx = candidate;
                        break;
                    }
                }
            }
            if (kind[idx] == -1)
            {
                kind[idx] = types[k];
            }
        }

        //先收集，再从后往前移除，避免索引错位
        List<int> toRemove = new List<int>();
        int shopAssigned = 0, rewardAssigned = 0;
        for (int i = 0; i < count; i++)
        {
            GameObject room = layoutRoomObjects[i];
            if (kind[i] == 0)
            {
                shopRooms.Add(room);
                shopAssigned++;
                if (room != null) room.GetComponent<SpriteRenderer>().color = shopColor;
                CreateRoomOutline(room.transform.position);
                toRemove.Add(i);
            }
            else if (kind[i] == 1)
            {
                rewardRooms.Add(room);
                rewardAssigned++;
                if (room != null && rewardColor != default(Color)) room.GetComponent<SpriteRenderer>().color = rewardColor;
                CreateRoomOutline(room.transform.position);
                toRemove.Add(i);
            }
        }
        for (int i = toRemove.Count - 1; i >= 0; i--)
        {
            layoutRoomObjects.RemoveAt(toRemove[i]);
        }

        Debug.Log(string.Format("[RoomGenerator] 总房间 {0}，特殊房上限 {1}，实际 商店 {2} / 宝箱 {3}",
            totalRooms, cap, shopAssigned, rewardAssigned));
    }

    private void MoveGenerationPoint()//移动生成点
    {
        switch (selectedDir)
        {
            case Direction.up:
                generationPoint.position += new Vector3(0, offsetY, 0);
                break;
            case Direction.down:
                generationPoint.position -= new Vector3(0, offsetY, 0);
                break;
            case Direction.right:
                generationPoint.position += new Vector3(offsetX, 0, 0);
                break; 
            case Direction.left:
                generationPoint.position -= new Vector3(offsetX, 0, 0);
                break;

        }
    
    }


    public void CreateRoomOutline(Vector3 roomPosition)
    {
        //由bool变量判断上下左右是否存在房间
        bool roomAbove = Physics2D.OverlapCircle(roomPosition + new Vector3(0, offsetY, 0), .3f, whatIsRoom);
        bool roomBelow = Physics2D.OverlapCircle(roomPosition - new Vector3(0, offsetY, 0), .3f, whatIsRoom);
        bool roomLeft = Physics2D.OverlapCircle(roomPosition - new Vector3(offsetX, 0, 0), .3f, whatIsRoom);
        bool roomRight = Physics2D.OverlapCircle(roomPosition + new Vector3(offsetX,0, 0), .3f, whatIsRoom);

        int directionCount = 0;
        if (roomAbove)
        {
            directionCount++;
        }
        if (roomBelow)
        {
            directionCount++;
        }
        if (roomLeft)
        {
            directionCount++;
        }
        if (roomRight)
        {
            directionCount++;
        }
        switch (directionCount)
        {
            case 0:
                Debug.LogError("No room exists!");
                break;
            case 1://周围存在一个房间
                if (roomAbove)
                {
                    //生成singleUp；
                    generatedOutlines.Add( Instantiate(rooms.singleUp, roomPosition, transform.rotation));
                
                }
                if (roomBelow)
                {
                    //生成singleDown；
                    generatedOutlines.Add(Instantiate(rooms.singleDown, roomPosition, transform.rotation));

                }
                if (roomLeft)
                {
                    //生成singleLeft；
                    generatedOutlines.Add(Instantiate(rooms.singleLeft, roomPosition, transform.rotation));

                }
                if (roomRight)
                {
                    //生成singleRight；
                    generatedOutlines.Add(Instantiate(rooms.singleRight, roomPosition, transform.rotation));

                }
                break;
            case 2:
                //上下都存在房间
                if (roomAbove && roomBelow)
                {
                    generatedOutlines.Add(Instantiate(rooms.doubleUpDown, roomPosition, transform.rotation));
                }
                if (roomAbove && roomLeft)
                {
                    generatedOutlines.Add(Instantiate(rooms.doubleUpLeft, roomPosition, transform.rotation));
                }
                if (roomAbove && roomRight)
                {
                    generatedOutlines.Add(Instantiate(rooms.doubleUpRight, roomPosition, transform.rotation));
                }
                if (roomLeft && roomBelow)
                {
                    generatedOutlines.Add(Instantiate(rooms.doubleDownLeft, roomPosition, transform.rotation));
                }
                if (roomRight && roomBelow)
                {
                    generatedOutlines.Add(Instantiate(rooms.doubleDownRight, roomPosition, transform.rotation));
                }
                if (roomLeft && roomRight)
                {
                    generatedOutlines.Add(Instantiate(rooms.doubleLeftRight, roomPosition, transform.rotation));
                }
                break;
            case 3:
                if (roomAbove && roomBelow && roomLeft)
                {
                    generatedOutlines.Add(Instantiate(rooms.tripleUpDownLeft, roomPosition, transform.rotation));
                }
                if (roomAbove && roomBelow && roomRight)
                {
                    generatedOutlines.Add(Instantiate(rooms.tripleUpDownRight, roomPosition, transform.rotation));
                }
                if (roomAbove && roomLeft && roomRight)
                {
                    generatedOutlines.Add(Instantiate(rooms.tripleUpRightLeft, roomPosition, transform.rotation));
                }
                if (roomBelow && roomLeft && roomRight)
                {
                    generatedOutlines.Add(Instantiate(rooms.tripleDownLeftRight, roomPosition, transform.rotation));
                }
                break;
            case 4:
                generatedOutlines.Add(Instantiate(rooms.fourWay, roomPosition, transform.rotation));
                break;



        }


    }
    private void Update()
    {
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.K))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
#endif
    }

    [System.Serializable]
    public class RoomPrefabs
    {
        public GameObject singleUp, singleDown, singleRight, singleLeft,
            doubleUpDown, doubleLeftRight, doubleUpLeft, doubleUpRight, doubleDownRight, doubleDownLeft,
            tripleUpDownRight, tripleUpDownLeft, tripleDownLeftRight, tripleUpRightLeft,
            fourWay;
    }
}
