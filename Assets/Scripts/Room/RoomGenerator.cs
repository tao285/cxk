using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RoomGenerator : MonoBehaviour
{
    public GameObject layoutRoom;
    private GameObject endRoom,shopRoom;
    public Transform generationPoint;

    public bool includeShopRoom;//是否有商店
    public int minDistanceToShop, maxDistanceToShop;

    public Color startColor, endColor,shopColor;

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

        if (includeShopRoom)
        {
            int shopSelector = Random.Range(minDistanceToShop, maxDistanceToShop+1);
            shopRoom = layoutRoomObjects[shopSelector];
            layoutRoomObjects.RemoveAt(shopSelector);
            shopRoom.GetComponent<SpriteRenderer>().color = shopColor;

            CreateRoomOutline(shopRoom.transform.position);
        }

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
            if (includeShopRoom)
            {
                if (outline.transform.position == shopRoom.transform.position)
                { 
                Instantiate(shopCenter,outline.transform.position,transform.rotation).theRoom=outline.GetComponent<Room>();
                    generateCenter = false;
                }
            }
            if (generateCenter)
            {

                int centerSelect = Random.Range(0, potentialCenter.Length);
                Instantiate(potentialCenter[centerSelect], outline.transform.position, transform.rotation).theRoom = outline.GetComponent<Room>();

            }
        }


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
