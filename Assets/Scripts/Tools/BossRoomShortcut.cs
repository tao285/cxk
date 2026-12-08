using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 调试快捷入口：任何场景按 J 键直接进入 Boss 房（BossScene）。
/// 用 RuntimeInitializeOnLoadMethod 自动创建常驻对象，无需手动挂到场景。
/// 跳场前把玩家血量补满并写回 PlayerTracker，避免带残血/0 血进场立刻死亡。
/// </summary>
public class BossRoomShortcut : MonoBehaviour
{
    private const string BossSceneName = "BossScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        // 全局只创建一个常驻实例
        if (Object.FindFirstObjectByType<BossRoomShortcut>() != null)
        {
            return;
        }

        GameObject obj = new GameObject("BossRoomShortcut");
        obj.AddComponent<BossRoomShortcut>();
        Object.DontDestroyOnLoad(obj);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.J))
        {
            return;
        }

        // 补全玩家状态，避免进场即死
        if (PlayerTracker.Instance != null)
        {
            // 没有最大血量记录时给一个默认值
            if (PlayerTracker.Instance.maxHealth <= 0)
            {
                PlayerTracker.Instance.maxHealth = PlayerHealthManager.Instance != null
                    ? PlayerHealthManager.Instance.maxHealth
                    : 5;
            }
            if (PlayerTracker.Instance.maxHealth <= 0)
            {
                PlayerTracker.Instance.maxHealth = 5;
            }
            PlayerTracker.Instance.currentHealth = PlayerTracker.Instance.maxHealth;
        }

        // 取消暂停状态，保证进场后能正常行动
        Time.timeScale = 1f;
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.isPause = false;
        }

        SceneManager.LoadScene(BossSceneName);
    }
}
