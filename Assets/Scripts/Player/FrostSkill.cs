using UnityEngine;

/// <summary>
/// Tom 专属 Z 技能：冰冻地裂。在鼠标指定的世界坐标处升起冰裂，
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

        // 把鼠标屏幕坐标转成世界坐标作为落点（相机看向 z=0 平面）
        Vector3 spawnPos = transform.position;
        if (Camera.main != null)
        {
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            spawnPos = new Vector3(mouseWorld.x, mouseWorld.y, transform.position.z);
        }
        spawnPos.y += verticalOffset;

        GameObject effectObj = new GameObject("FrostEruption");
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
