using UnityEngine;

/// <summary>
/// Tom 专属 Z 技能：冰冻地裂。朝瞄准方向释放冰裂特效，
/// 对范围内敌人造成伤害并冰冻。无冷却。序列帧从 Resources 自动加载。
/// 由 PlayerLogic.Start() 在 Tom 角色上动态挂载。
/// </summary>
public class FrostSkill : MonoBehaviour
{
    [Header("技能设置")]
    public KeyCode skillKey = KeyCode.Z;
    public int damage = 20;
    public float radius = 3f;
    public float freezeTime = 2f;
    public float castDistance = 2f;    // 沿瞄准方向前移的距离（技能落点）
    public float effectScale = 1f;     // 特效缩放
    public float verticalOffset = -0.5f; // 特效垂直偏移（让冰裂贴地）

    private Sprite[] frames;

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
        // 暂停或角色不可移动时不响应
        if (LevelManager.Instance == null || PlayerLogic.Instance == null)
        {
            return;
        }
        if (LevelManager.Instance.isPause || !PlayerLogic.Instance.canMove)
        {
            return;
        }

        // 无冷却：每次按下 Z 都释放
        if (Input.GetKeyDown(skillKey))
        {
            Cast();
        }
    }

    private void Cast()
    {
        if (frames == null || frames.Length == 0)
        {
            return;
        }

        // 计算瞄准方向：与枪口一致（玩家指向鼠标）
        Vector3 aimDir = Vector3.right;
        if (Camera.main != null)
        {
            Vector3 screenPoint = Camera.main.WorldToScreenPoint(transform.position);
            Vector2 offset = new Vector2(Input.mousePosition.x - screenPoint.x, Input.mousePosition.y - screenPoint.y);
            if (offset.sqrMagnitude > 0.0001f)
            {
                aimDir = offset.normalized;
            }
        }

        GameObject effectObj = new GameObject("FrostEruption");
        // 落点沿瞄准方向前移，贴地偏移
        Vector3 spawnPos = transform.position + aimDir * castDistance;
        spawnPos.y += verticalOffset;
        effectObj.transform.position = spawnPos;
        effectObj.transform.localScale = Vector3.one * effectScale;

        FrostEruption eruption = effectObj.AddComponent<FrostEruption>();
        eruption.Init(frames, damage, radius, freezeTime);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(0);
        }
    }
}
