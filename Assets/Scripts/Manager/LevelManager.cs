using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : Singleton<LevelManager>
{
    public bool isPause = false;

    public int currentCoins;

    public string nextLevelName;

    //按 / 直接进入的 Boss 场景
    public string bossSceneName = "BossScene";

    public GameObject startPos;
    private void Start()
    {
        PlayerLogic.Instance.transform.position = startPos.transform.position;
        CameraLogic.Instance.ChangeTarget(PlayerLogic.Instance.transform);

        Time.timeScale = 1f;
        PlayerLogic.Instance.canMove = true;
        
        currentCoins = PlayerTracker.Instance.currentCoins;
        UILogic.Instance.coinText.text = currentCoins.ToString();
    }
    private bool enteringBossRoom;
    private bool levelEnding;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // While the big map is open, ESC only closes the map (no pause menu).
            if (CameraLogic.Instance != null && CameraLogic.Instance.IsBigMapActive)
            {
                CameraLogic.Instance.CloseBigMap();
            }
            else
            {
                PauseUnpause();
            }
        }

        //按 /（或小键盘 /）直接进入 Boss 房
        if (!enteringBossRoom &&
            (Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.KeypadDivide)))
        {
            EnterBossRoom();
        }
    }

    //进入 Boss 场景，并保留当前生命/金币
    public void EnterBossRoom()
    {
        if (enteringBossRoom)
        {
            return;
        }

        string targetScene = string.IsNullOrEmpty(bossSceneName) ? "BossScene" : bossSceneName;
        if (SceneManager.GetActiveScene().name == targetScene)
        {
            return;
        }

        enteringBossRoom = true;

        if (PlayerTracker.Instance != null)
        {
            PlayerTracker.Instance.currentCoins = currentCoins;
            if (PlayerHealthManager.Instance != null)
            {
                PlayerTracker.Instance.currentHealth = PlayerHealthManager.Instance.currentHealth;
                PlayerTracker.Instance.maxHealth = PlayerHealthManager.Instance.maxHealth;
            }
        }

        //避免暂停状态下时间尺度和暂停菜单影响 Boss 场景
        Time.timeScale = 1f;
        if (isPause)
        {
            isPause = false;
            if (UILogic.Instance != null && UILogic.Instance.pausedMenu != null)
            {
                UILogic.Instance.pausedMenu.SetActive(false);
            }
        }

        SceneManager.LoadScene(targetScene);
    }
    //协程 协助程序
    public IEnumerator LevelEnd(int waitTime)
    {
        //每通过一个大关记录一次进度，下一关怪物血量按此递进（防重复触发）
        if (!levelEnding)
        {
            levelEnding = true;
            if (PlayerTracker.Instance != null)
            {
                PlayerTracker.Instance.clearedLevels++;
            }
        }

        AudioManager.Instance.GameVectory();
        yield return new WaitForSeconds(1);
        PlayerLogic.Instance.canMove = false;
        UILogic.Instance.StartFadeToBlack();

        //yield return null;//暂停协程等待下一帧继续执行
        yield return new WaitForSeconds(waitTime);//等待规定的时间后继续执行

        SceneManager.LoadScene(nextLevelName);

        //记录 金币 生命（最大、当前）
        PlayerTracker.Instance.currentCoins = currentCoins;
        PlayerTracker.Instance.currentHealth = PlayerHealthManager.Instance.currentHealth;
        PlayerTracker.Instance.maxHealth = PlayerHealthManager.Instance.maxHealth;

    }

    public void PauseUnpause()//同时实现游戏内的停止与继续
    {
        if (!isPause)
        {
            isPause = true;

            //让停止界面浮现
            UILogic.Instance.pausedMenu.SetActive(true);

            Time.timeScale = 0f;
        }
        else
        {
            isPause = false;
            UILogic.Instance.pausedMenu.SetActive(false);
            Time.timeScale = 1f;
        }
    }
    public void GetCoins(int amount)
    {
        currentCoins += amount;

        //UI
        UILogic.Instance.coinText.text = currentCoins.ToString();
    }
    public void SpendCoins(int amount)
    {
        currentCoins -= amount;

        if (currentCoins < 0)
        {
            currentCoins = 0;
        }
        UILogic.Instance.coinText.text = currentCoins.ToString();
    }
}
