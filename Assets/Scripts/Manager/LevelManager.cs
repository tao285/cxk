using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : Singleton<LevelManager>
{
    public bool isPause = false;

    public int currentCoins;

    public string nextLevelName;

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
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            PauseUnpause();
        }
    }
    //协程 协助程序
    public IEnumerator LevelEnd(int waitTime)
    {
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
