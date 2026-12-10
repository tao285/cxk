using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public string firstLevel;

    private void Start()
    {
        //从关卡返回主菜单时清理常驻对象，避免玩家在没有 LevelManager 的场景里继续 Update
        if (PlayerLogic.Instance != null)
        {
            Destroy(PlayerLogic.Instance.gameObject);
        }
        if (PlayerTracker.Instance != null)
        {
            Destroy(PlayerTracker.Instance.gameObject);
        }
        //防止从暂停菜单返回时 timeScale 仍为 0
        Time.timeScale = 1f;
    }

    public void StartGame()
    {
        SceneManager.LoadScene(firstLevel);
    }
    public void ExitGame()
    {
        Application.Quit();
    }
}
