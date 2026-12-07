using UnityEngine;

/// <summary>
/// 挂在 Pistol 上：按 Q 键从枪口 FirePoint 发射电磁炮贯穿光束。
/// 序列帧从 Resources/Art/Effect/RailgunBeam 自动加载，无需手动拖拽。
/// </summary>
public class RailgunLauncher : MonoBehaviour
{
    [Header("发射设置")]
    public Transform firePoint;   // 枪口位置，脚本会自动读取 Gun.firePoint
    public KeyCode fireKey = KeyCode.Q;
    public int damage = 20;
    public float cooldown = 0.5f; // 发射冷却，防止连按刷屏

    private Sprite[] frames;
    private float cooldownTimer;

    private void Start()
    {
        // 自动加载 24 张序列帧并按文件名排序
        frames = Resources.LoadAll<Sprite>("Art/Effect/RailgunBeam");
        if (frames != null && frames.Length > 1)
        {
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        else
        {
            Debug.LogError("[RailgunLauncher] 未找到序列帧资源，请检查 Assets/Resources/Art/Effect/RailgunBeam 目录");
        }

        // 如果没有手动指定枪口，从同对象的 Gun 组件读取
        if (firePoint == null)
        {
            Gun gun = GetComponent<Gun>();
            if (gun != null)
            {
                firePoint = gun.firePoint;
            }
        }
        if (firePoint == null)
        {
            Debug.LogError("[RailgunLauncher] 未找到 firePoint，请在 Inspector 中指定");
        }
    }

    private void Update()
    {
        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }

        // 暂停或角色不可移动时不响应
        if (LevelManager.Instance == null || PlayerLogic.Instance == null)
        {
            return;
        }
        if (LevelManager.Instance.isPause || !PlayerLogic.Instance.canMove)
        {
            return;
        }

        if (Input.GetKeyDown(fireKey) && cooldownTimer <= 0)
        {
            Fire();
            cooldownTimer = cooldown;
        }
    }

    private void Fire()
    {
        if (firePoint == null || frames == null || frames.Length == 0)
        {
            return;
        }

        GameObject beamObj = new GameObject("RailgunBeam");
        // 起点对齐枪口
        beamObj.transform.position = firePoint.position;
        // 固定水平：忽略枪口的上下倾角，只保留左右朝向。
        // 用 firePoint.right.x 判断朝向，保证光束与子弹方向一致（非左即右）。
        bool faceRight = firePoint.right.x >= 0f;
        beamObj.transform.rotation = faceRight
            ? Quaternion.identity
            : Quaternion.Euler(0f, 0f, 180f);

        RailgunBeam beam = beamObj.AddComponent<RailgunBeam>();
        beam.Init(frames, damage);

        // 使用开火音效
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(0);
        }
    }
}
