using UnityEngine;

/// <summary>
/// Tom 专属 E 技能：冰冻地裂。在玩家周围生成冰裂特效，
/// 对范围内敌人造成伤害并冰冻。序列帧从 Resources 自动加载。
/// 由 PlayerLogic.Start() 在 Tom 角色上动态挂载。
/// </summary>
public class FrostSkill : MonoBehaviour
{
    [Header("技能设置")]
    public KeyCode skillKey = KeyCode.E;
    public int damage = 10;
    public float radius = 3f;
    public float freezeTime = 2f;
    public float cooldown = 6f;        // 冷却时间（秒）
    public float effectScale = 1f;     // 特效缩放
    public float verticalOffset = -0.5f; // 特效相对玩家的垂直偏移（让冰裂贴地）

    private Sprite[] frames;
    private float cooldownTimer;

    private void Start()
    {
        // 自动加载序列帧并按文件名排序
        frames = Resources.LoadAll<Sprite>("Art/Effect/FrostEruption");
        if (frames != null && frames.Length > 1)
        {
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        else
        {
            Debug.LogError("[FrostSkill] 未找到序列帧资源，请检查 Assets/Resources/Art/Effect/FrostEruption 目录");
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

        if (Input.GetKeyDown(skillKey) && cooldownTimer <= 0)
        {
            Cast();
            cooldownTimer = cooldown;
        }
    }

    private void Cast()
    {
        if (frames == null || frames.Length == 0)
        {
            return;
        }

        GameObject effectObj = new GameObject("FrostEruption");
        effectObj.transform.position = transform.position + new Vector3(0f, verticalOffset, 0f);
        effectObj.transform.localScale = Vector3.one * effectScale;

        FrostEruption eruption = effectObj.AddComponent<FrostEruption>();
        eruption.Init(frames, damage, radius, freezeTime);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(0);
        }
    }
}
