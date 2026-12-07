using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UILogic : Singleton<UILogic>
{
    //public static UILogic instance;

    public Slider healthSlider,bossHealthSlider;
    public Text hpText,coinText;

    public GameObject deathScreen,pausedMenu,mapImage,bigMapText;
    public Image fadeScreen;

    private bool fadeToBlack;//渐出
    private bool fadeOutBlack;//渐入

    public float fadeSpeed;
    public string newGame,mainMenu;

    public Image currenWeapon;
    public Text weaponText;
    protected override void Awake()
    {
        base.Awake();

        fadeScreen.gameObject.SetActive(true);
        
    }
    private void Start()
    {
        fadeToBlack = false;
        fadeOutBlack = true;

        //从PlayerLogic当中赋值
        currenWeapon.sprite = PlayerLogic.Instance.availableWeapons[PlayerLogic.Instance.currentGun].weaponUI;
        weaponText.text = PlayerLogic.Instance.availableWeapons[PlayerLogic.Instance.currentGun].weaponName;
    }
    private void Update()
    {
        if (fadeToBlack)
        {
            fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, Mathf.MoveTowards(fadeScreen.color.a, 1f, fadeSpeed * Time.deltaTime));
            if (fadeScreen.color.a == 1f)
            {
                fadeToBlack = false;
            }
        }
        if (fadeOutBlack)
        {
            fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, Mathf.MoveTowards(fadeScreen.color.a, 0f, fadeSpeed * Time.deltaTime));
            if (fadeScreen.color.a == 0f)
            {
                fadeOutBlack = false;
            }
        }
    }
    public void StartFadeToBlack()
    {
        fadeToBlack = true;
    }
    public void NewGame()
    { 
        ClearPersistentObjects();
        SceneManager.LoadScene(newGame);
    }
    public void ReturnToMainMenu()
    {
        ClearPersistentObjects();
        SceneManager.LoadScene(mainMenu);
    }
    private void ClearPersistentObjects()
    {
        //玩家与进度对象是 DontDestroyOnLoad 的，离开关卡时要主动销毁
        if (PlayerLogic.Instance != null)
        {
            Destroy(PlayerLogic.Instance.gameObject);
        }
        if (PlayerTracker.Instance != null)
        {
            Destroy(PlayerTracker.Instance.gameObject);
        }
        //从暂停状态返回时 timeScale 仍是 0，需要恢复
        Time.timeScale = 1f;
    }
    public void Resume()
    {
        LevelManager.Instance.PauseUnpause();
    }


}
