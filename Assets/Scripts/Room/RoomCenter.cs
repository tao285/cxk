using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomCenter : MonoBehaviour
{
    public List<GameObject> enemies = new List<GameObject>();

    public Room theRoom;//获取当前房间的脚本

    public bool activeDoor;

    public bool isEndRoom;

    [Header("随机刷怪")]
    public bool spawnRandomEnemies;
    public GameObject[] randomEnemyPrefabs;
    public int randomEnemyCount = 3;
    //相对房间中心的随机生成范围；必须落在房间内部，否则怪会生成到墙外/别的房间，玩家打不到导致门永远不开
    public Vector2 randomSpawnRange = new Vector2(6f, 3f);

    private bool enemiesSpawned;//本房间怪物是否已经生成
    private bool doorsOpened;//怪物是否已清空（门应保持打开）
    private float nextRoomSearchTime;

    private Collider2D roomActivator;//房间范围触发器
    private static readonly List<RoomCenter> activeRooms = new List<RoomCenter>();

    private void Awake()
    {
        Transform activator = transform.Find("RoomActivator");
        if (activator != null)
        {
            roomActivator = activator.GetComponent<Collider2D>();
        }
        if (!activeRooms.Contains(this))
        {
            activeRooms.Add(this);
        }

        //关卡开始时不生成怪物，等玩家进房间后再生成；
        //顺便清掉 prefab 里残留的空引用（多个房间中心各带 2 个 {fileID:0}），
        //避免干扰"怪物是否已清空"的判定
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            if (enemies[i] == null)
            {
                enemies.RemoveAt(i);
            }
            else
            {
                enemies[i].SetActive(false);
            }
        }

        if (spawnRandomEnemies)
        {
            PrepareRandomEnemies();
        }
    }

    private void PrepareRandomEnemies()
    {
        if (randomEnemyPrefabs == null || randomEnemyPrefabs.Length == 0)
        {
            return;
        }

        for (int i = 0; i < Mathf.Max(0, randomEnemyCount); i++)
        {
            GameObject prefab = randomEnemyPrefabs[Random.Range(0, randomEnemyPrefabs.Length)];
            if (prefab == null)
            {
                continue;
            }

            Vector2 offset = new Vector2(
                Random.Range(-randomSpawnRange.x, randomSpawnRange.x),
                Random.Range(-randomSpawnRange.y, randomSpawnRange.y));
            GameObject enemy = Instantiate(prefab, transform.position + new Vector3(offset.x, offset.y, 0f), Quaternion.identity, transform);
            enemy.SetActive(false);
            enemies.Add(enemy);
        }
    }

    private void OnDestroy()
    {
        activeRooms.Remove(this);
    }

    public static bool HasActiveRooms { get { return activeRooms.Count > 0; } }

    //查询某个坐标属于哪个房间（只比较 x/y，忽略 z）
    public static bool TryGetRoomBounds(Vector3 point, out Bounds bounds)
    {
        for (int i = 0; i < activeRooms.Count; i++)
        {
            RoomCenter room = activeRooms[i];
            if (room != null && room.roomActivator != null && ContainsXY(room.roomActivator.bounds, point))
            {
                //稍微放宽一点，避免贴墙开枪时子弹刚出生就被判定出界
                bounds = room.roomActivator.bounds;
                bounds.Expand(new Vector3(1f, 1f, 0f));
                return true;
            }
        }
        bounds = default;
        return false;
    }

    public static bool ContainsXY(Bounds bounds, Vector3 point)
    {
        return point.x >= bounds.min.x && point.x <= bounds.max.x &&
               point.y >= bounds.min.y && point.y <= bounds.max.y;
    }

    private void Start()
    {
        //theRoom 由 RoomGenerator 运行时赋值；万一赋值失败先按坐标找回，
        //否则 closeWhenEnter 不会被设置，进门不关门也不刷怪
        EnsureRoom();

        //只有真正配置了怪物的房间才需要门
        bool hasEnemies = false;
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null)
            {
                hasEnemies = true;
                break;
            }
        }

        if (theRoom == null)
        {
            return;
        }

        if (hasEnemies)
        {
            //有怪的房间保留关门逻辑，关门后才出怪
            if (activeDoor)
            {
                theRoom.closeWhenEnter = true;
            }
        }
        else
        {
            //没有怪物的房间不需要门：不触发关门，并让所有门保持放下状态
            //（统一走 OpenDoors，避免只隐藏 doors 数组里那几扇、漏掉 DoubleDoor）
            theRoom.OpenDoors();
        }
    }

    //运行时找回本房间对应的 Room，带节流避免每帧全场景搜索
    private void EnsureRoom()
    {
        if (theRoom != null || Time.time < nextRoomSearchTime)
        {
            return;
        }
        nextRoomSearchTime = Time.time + 0.5f;

        Room[] allRooms = FindObjectsOfType<Room>();
        float best = 0.5f;
        for (int i = 0; i < allRooms.Length; i++)
        {
            if (allRooms[i] == null)
            {
                continue;
            }
            float d = Vector3.Distance(allRooms[i].transform.position, transform.position);
            if (d < best)
            {
                best = d;
                theRoom = allRooms[i];
            }
        }
    }

    //根据坐标找到所在的房间中心；activator 缺失时按坐标距离兜底，
    //保证 Room 一定能通知到本房间生成怪物
    public static RoomCenter GetRoomAt(Vector3 point)
    {
        RoomCenter nearest = null;
        float best = 1f;
        for (int i = 0; i < activeRooms.Count; i++)
        {
            RoomCenter room = activeRooms[i];
            if (room == null)
            {
                continue;
            }
            if (room.roomActivator != null && ContainsXY(room.roomActivator.bounds, point))
            {
                return room;
            }
            float d = Vector3.Distance(room.transform.position, point);
            if (d < best)
            {
                best = d;
                nearest = room;
            }
        }
        return nearest;
    }

    //由 Room 在玩家进入房间时调用（不再依赖 closeWhenEnter）
    public void SpawnEnemies()
    {
        if (enemiesSpawned)
        {
            return;
        }
        enemiesSpawned = true;

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            if (enemies[i] != null)
            {
                enemies[i].SetActive(true);
            }
            else
            {
                enemies.RemoveAt(i);
            }
        }
    }

    private void Update()
    {
        //怪物还没生成时：有怪房间继续等待；
        //无怪房间（起始房 / 商店房 / 宝箱房 / 终点房）直接把门全部放下，
        //避免 Update 提前 return 导致这些房间的门永远保持关闭。
        if (!enemiesSpawned)
        {
            EnsureRoom();
            if (enemies.Count == 0 && theRoom != null)
            {
                theRoom.OpenDoors();
            }
            return;
        }

        //倒序遍历清理，避免正序 RemoveAt 跳过元素。
        //敌人只要"已判定死亡"就算清除，不再依赖死亡动画事件是否成功 Destroy，
        //否则动画事件丢失时敌人对象残留，门会永远打不开。
        int aliveCount = 0;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            GameObject enemy = enemies[i];
            if (enemy == null)
            {
                enemies.RemoveAt(i);
                continue;
            }

            EnemyLogic logic = enemy.GetComponent<EnemyLogic>();
            bool stillAlive = enemy.activeInHierarchy && (logic == null || !logic.IsDead);
            if (!stillAlive)
            {
                enemies.RemoveAt(i);
            }
            else
            {
                aliveCount++;
            }
        }

        if (aliveCount > 0)
        {
            return;
        }

        //怪已清空：每帧都确保门是开着的（SetActive(false) 对已隐藏对象是空操作）。
        //不再"只开一次"，避免门对象或 theRoom 引用当时未就绪就永久失效。
        doorsOpened = true;
        EnsureRoom();
        if (theRoom != null)
        {
            theRoom.OpenDoors();
        }
    }

    public bool DoorsOpened { get { return doorsOpened; } }

    /// <summary>
    /// 供 Room 兜底查询：本房间是否真的还有活着的敌人。
    /// 只看实际状态，不依赖 enemiesSpawned 等内部标志，避免标志异常时误判。
    /// </summary>
    public bool HasLivingEnemies()
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            GameObject enemy = enemies[i];
            if (enemy == null) continue;
            EnemyLogic logic = enemy.GetComponent<EnemyLogic>();
            if (enemy.activeInHierarchy && (logic == null || !logic.IsDead))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 供 Room 兜底：确认玩家已进入本房间时把怪生成出来。
    /// SpawnEnemies 内部有 enemiesSpawned 幂等保护，重复调用安全。
    /// </summary>
    public void EnsureEnemiesSpawned()
    {
        SpawnEnemies();
    }

    /// <summary>
    /// 供 Room 兜底：判断某个坐标是否落在本房间的 activator 范围内。
    /// Room 物体本身没有 Collider2D，玩家进房判定只能用这里的 roomActivator。
    /// </summary>
    public bool ContainsPoint(Vector3 point)
    {
        return roomActivator != null && ContainsXY(roomActivator.bounds, point);
    }
}
