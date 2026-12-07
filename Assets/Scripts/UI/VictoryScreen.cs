using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class VictoryScreen : MonoBehaviour
{
    public GameObject anyKeyText;

    public string mainMenu;

    private float waitForAnyKey = 1f;

    private void Start()
    {
        //通关场景没有 LevelManager，先清理常驻对象，避免玩家继续执行 Update
        if (PlayerLogic.Instance != null)
        {
            Destroy(PlayerLogic.Instance.gameObject);
        }
        if (PlayerTracker.Instance != null)
        {
            Destroy(PlayerTracker.Instance.gameObject);
        }
    }

    private void Update()
    {
        if (waitForAnyKey > 0)
        {
            waitForAnyKey -= Time.deltaTime;
            if (waitForAnyKey <= 0)
            {
                anyKeyText.SetActive(true);
            }
        }
        else
        {
            if (Input.anyKeyDown)
            {
                SceneManager.LoadScene(mainMenu);
            }
        }
    }
}
