using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnterNextLevel : MonoBehaviour
{
    public int waitTime;
    //public string levelToNext;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            //进入下一场景
            StartCoroutine(LevelManager.Instance.LevelEnd(waitTime));
        }
    }
}
