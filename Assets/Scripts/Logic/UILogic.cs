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

    //护盾期间用一层灰色遮罩盖住原血条，关闭遮罩后原红色血条原样露出
    private GameObject healthFillOverlay;
    private Image healthHeart;
    private Color originalHealthHeartColor;
    private static Sprite whiteHealthSprite;

    //闪避冷却能量条（运行时克隆血量条生成，黄色，放在血条下方）
    private Slider dashCooldownSlider;

    //Q技能冷却能量条（运行时克隆血量条生成，蓝色，放在黄条下方）
    private Slider skillCooldownSlider;
    //蓝条填充与底色缓存：白色品质未解锁技能时整条置灰，区别于"冷却中"
    private Image skillCooldownFill;
    private Image skillCooldownBackground;
    private static readonly Color SkillBarReadyFill = new Color(0.25f, 0.6f, 1f, 1f);
    private static readonly Color SkillBarReadyBackground = new Color(0f, 0.12f, 0.32f, 1f);
    private static readonly Color SkillBarLockedFill = new Color(0.42f, 0.42f, 0.42f, 0.85f);
    private static readonly Color SkillBarLockedBackground = new Color(0.16f, 0.16f, 0.16f, 1f);

    //R技能冷却能量条（运行时克隆血量条生成，绿色，放在蓝条下方）
    private Slider rSkillCooldownSlider;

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

        CacheHealthBarLook();

        //必须先建能量条：下面访问 PlayerLogic 可能为空/武器列表为空而抛异常，
        //一旦在 Setup 之前抛异常，整段 Start 中断，黄条就永远不会被创建。
        SetupDashCooldownBar();
        SetupSkillCooldownBar();
        SetupRSkillCooldownBar();
        SetupCoinPosition();

        //从PlayerLogic当中赋值（PlayerLogic.Awake 里其实也会设置，这里只做兜底）
        if (PlayerLogic.Instance != null)
        {
            PlayerLogic.Instance.RefreshWeaponUI();
        }
    }

    private void CacheHealthBarLook()
    {
        if (healthSlider == null)
        {
            return;
        }
        if (healthSlider.fillRect != null && healthFillOverlay == null)
        {
            GameObject overlay = new GameObject("ShieldGrayOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlay.transform.SetParent(healthSlider.fillRect, false);
            RectTransform overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            Image overlayImage = overlay.GetComponent<Image>();
            overlayImage.sprite = GetWhiteHealthSprite();
            overlayImage.color = new Color(0.62f, 0.62f, 0.62f, 1f);
            overlayImage.raycastTarget = false;
            overlay.SetActive(false);
            healthFillOverlay = overlay;
        }
        Transform heart = healthSlider.transform.Find("Image");
        if (heart != null)
        {
            healthHeart = heart.GetComponent<Image>();
            if (healthHeart != null)
            {
                originalHealthHeartColor = healthHeart.color;
            }
        }
    }

    private static Sprite GetWhiteHealthSprite()
    {
        if (whiteHealthSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            whiteHealthSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        return whiteHealthSprite;
    }

    /// <summary>
    /// 护盾期间：血条变灰并显示护盾值；护盾结束后恢复原血量显示。
    /// </summary>
    public void RefreshHealthBar()
    {
        if (healthSlider == null || hpText == null)
        {
            return;
        }
        PlayerHealthManager health = PlayerHealthManager.Instance;
        if (health == null)
        {
            return;
        }
        if (healthFillOverlay == null)
        {
            CacheHealthBarLook();
        }

        PlayerLogic player = PlayerLogic.Instance;
        bool shieldActive = player != null && player.ShieldActive;
        if (shieldActive)
        {
            int maxShield = player.ShieldValue;
            healthSlider.maxValue = maxShield;
            healthSlider.value = Mathf.Clamp(player.ShieldLeft, 0, maxShield);
            if (healthFillOverlay != null)
            {
                healthFillOverlay.SetActive(true);
            }
            if (healthHeart != null)
            {
                healthHeart.color = new Color(0.62f, 0.62f, 0.62f, 1f);
            }
            hpText.text = player.ShieldLeft.ToString() + "/" + maxShield.ToString();
        }
        else
        {
            int maxHp = Mathf.Max(1, health.maxHealth);
            healthSlider.maxValue = maxHp;
            healthSlider.value = Mathf.Clamp(health.currentHealth, 0, maxHp);
            //关掉灰色遮罩，原血条贴图原样露出（破盾/到期都走这里）
            if (healthFillOverlay != null)
            {
                healthFillOverlay.SetActive(false);
            }
            if (healthHeart != null)
            {
                healthHeart.color = originalHealthHeartColor;
            }
            hpText.text = Mathf.Max(0, health.currentHealth).ToString() + "/" + health.maxHealth.ToString();
        }
    }

    //克隆血量条生成闪避冷却能量条：黄色、去掉手柄、放到血条下方
    private void SetupDashCooldownBar()
    {
        if (healthSlider == null)
        {
            return;
        }

        GameObject barObj = Instantiate(healthSlider.gameObject, healthSlider.transform.parent);
        barObj.name = "DashCooldownBar";

        //HealthSlider 里有一个名为 Image 的子节点就是爱心图标；
        //克隆血条时会一起克隆过来，只删克隆体上的，原血条左边保留。
        Transform heartOnClone = barObj.transform.Find("Image");
        if (heartOnClone != null)
        {
            Destroy(heartOnClone.gameObject);
        }

        RectTransform srcRect = healthSlider.GetComponent<RectTransform>();
        RectTransform barRect = barObj.GetComponent<RectTransform>();
        //沿用血条的锚点与水平位置，垂直方向下移一个血条高度（留一点间隙）
        barRect.anchorMin = srcRect.anchorMin;
        barRect.anchorMax = srcRect.anchorMax;
        barRect.pivot = srcRect.pivot;
        barRect.sizeDelta = srcRect.sizeDelta;
        barRect.anchoredPosition = srcRect.anchoredPosition + new Vector2(0, -srcRect.rect.height - 6f);

        dashCooldownSlider = barObj.GetComponent<Slider>();
        dashCooldownSlider.interactable = false;
        dashCooldownSlider.minValue = 0f;
        dashCooldownSlider.maxValue = 1f;

        //关键点：填充原本用的是红色血条贴图，Image.color 只是给贴图着色，
        //红色贴图乘以黄色仍然偏红/橙，所以看着还是红的。
        //换成白色贴图再染成纯黄，才是真正的黄色能量条。
        if (dashCooldownSlider.fillRect != null)
        {
            Image fill = dashCooldownSlider.fillRect.GetComponent<Image>();
            if (fill != null)
            {
                //用白色贴图替换红色血条贴图；保留 Filled 类型，Slider 的 fillAmount 才能继续控制长短
                Texture2D whiteTex = Texture2D.whiteTexture;
                fill.sprite = Sprite.Create(whiteTex, new Rect(0, 0, whiteTex.width, whiteTex.height), new Vector2(0.5f, 0.5f), 100f);
                fill.type = Image.Type.Filled;
                //血条原来是 Radial360 旋转填充，这里改成从左侧开始水平填充
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.color = Color.yellow;
            }
        }
        //背景同样去掉红色贴图，改成深黄色底，避免边缘仍然发红
        Transform background = barObj.transform.Find("Background");
        if (background != null)
        {
            Image bg = background.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.type = Image.Type.Simple;
                bg.color = new Color(0.25f, 0.18f, 0f, 1f);
            }
        }
        if (dashCooldownSlider.handleRect != null)
        {
            dashCooldownSlider.handleRect.gameObject.SetActive(false);
        }

        dashCooldownSlider.value = 1f;
    }

    //克隆血量条生成 Q 技能冷却能量条：蓝色、去掉手柄、放到黄条下方
    private void SetupSkillCooldownBar()
    {
        if (healthSlider == null)
        {
            return;
        }

        GameObject barObj = Instantiate(healthSlider.gameObject, healthSlider.transform.parent);
        barObj.name = "SkillCooldownBar";

        //同样删掉克隆体上的爱心图标，原血条的保留
        Transform heartOnClone = barObj.transform.Find("Image");
        if (heartOnClone != null)
        {
            Destroy(heartOnClone.gameObject);
        }

        RectTransform srcRect = healthSlider.GetComponent<RectTransform>();
        RectTransform barRect = barObj.GetComponent<RectTransform>();
        barRect.anchorMin = srcRect.anchorMin;
        barRect.anchorMax = srcRect.anchorMax;
        barRect.pivot = srcRect.pivot;
        barRect.sizeDelta = srcRect.sizeDelta;

        //以黄条为基准再往下移一个条高；黄条不存在时则从血条往下两个条高
        Slider baseSlider = dashCooldownSlider != null ? dashCooldownSlider : healthSlider;
        RectTransform baseRect = baseSlider.GetComponent<RectTransform>();
        barRect.anchoredPosition = new Vector2(
            srcRect.anchoredPosition.x,
            baseRect.anchoredPosition.y - baseRect.rect.height - 6f);

        skillCooldownSlider = barObj.GetComponent<Slider>();
        skillCooldownSlider.interactable = false;
        skillCooldownSlider.minValue = 0f;
        skillCooldownSlider.maxValue = 1f;

        //换成白色贴图再染蓝，避免红色血条贴图导致颜色发紫
        if (skillCooldownSlider.fillRect != null)
        {
            Image fill = skillCooldownSlider.fillRect.GetComponent<Image>();
            if (fill != null)
            {
                skillCooldownFill = fill;
                Texture2D whiteTex = Texture2D.whiteTexture;
                fill.sprite = Sprite.Create(whiteTex, new Rect(0, 0, whiteTex.width, whiteTex.height), new Vector2(0.5f, 0.5f), 100f);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.color = SkillBarReadyFill;
            }
        }
        Transform background = barObj.transform.Find("Background");
        if (background != null)
        {
            Image bg = background.GetComponent<Image>();
            if (bg != null)
            {
                skillCooldownBackground = bg;
                bg.sprite = null;
                bg.type = Image.Type.Simple;
                bg.color = SkillBarReadyBackground;
            }
        }
        if (skillCooldownSlider.handleRect != null)
        {
            skillCooldownSlider.handleRect.gameObject.SetActive(false);
        }

        skillCooldownSlider.value = 1f;
    }

    //克隆血量条生成 R 技能冷却能量条：绿色、去掉手柄、放到蓝条下方
    private void SetupRSkillCooldownBar()
    {
        if (healthSlider == null)
        {
            return;
        }

        GameObject barObj = Instantiate(healthSlider.gameObject, healthSlider.transform.parent);
        barObj.name = "RSkillCooldownBar";

        //同样删掉克隆体上的爱心图标，原血条的保留
        Transform heartOnClone = barObj.transform.Find("Image");
        if (heartOnClone != null)
        {
            Destroy(heartOnClone.gameObject);
        }

        RectTransform srcRect = healthSlider.GetComponent<RectTransform>();
        RectTransform barRect = barObj.GetComponent<RectTransform>();
        barRect.anchorMin = srcRect.anchorMin;
        barRect.anchorMax = srcRect.anchorMax;
        barRect.pivot = srcRect.pivot;
        barRect.sizeDelta = srcRect.sizeDelta;

        //以蓝条为基准再往下移一个条高；蓝条不存在时则从血条往下三个条高
        Slider baseSlider = skillCooldownSlider != null ? skillCooldownSlider : healthSlider;
        RectTransform baseRect = baseSlider.GetComponent<RectTransform>();
        barRect.anchoredPosition = new Vector2(
            srcRect.anchoredPosition.x,
            baseRect.anchoredPosition.y - baseRect.rect.height - 6f);

        rSkillCooldownSlider = barObj.GetComponent<Slider>();
        rSkillCooldownSlider.interactable = false;
        rSkillCooldownSlider.minValue = 0f;
        rSkillCooldownSlider.maxValue = 1f;

        //换成白色贴图再染绿，避免红色血条贴图导致颜色发暗
        if (rSkillCooldownSlider.fillRect != null)
        {
            Image fill = rSkillCooldownSlider.fillRect.GetComponent<Image>();
            if (fill != null)
            {
                Texture2D whiteTex = Texture2D.whiteTexture;
                fill.sprite = Sprite.Create(whiteTex, new Rect(0, 0, whiteTex.width, whiteTex.height), new Vector2(0.5f, 0.5f), 100f);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.color = new Color(0.3f, 1f, 0.4f, 1f);
            }
        }
        Transform background = barObj.transform.Find("Background");
        if (background != null)
        {
            Image bg = background.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.type = Image.Type.Simple;
                bg.color = new Color(0.05f, 0.25f, 0.08f, 1f);
            }
        }
        if (rSkillCooldownSlider.handleRect != null)
        {
            rSkillCooldownSlider.handleRect.gameObject.SetActive(false);
        }

        rSkillCooldownSlider.value = 1f;
    }

    //把金币图标和金币数字放到血条右边，与血条同一行
    private void SetupCoinPosition()
    {
        if (healthSlider == null)
        {
            return;
        }

        RectTransform healthRect = healthSlider.GetComponent<RectTransform>();
        Transform parent = healthRect.parent;
        if (parent == null)
        {
            return;
        }

        RectTransform coinIconRect = parent.Find("CoinImage")?.GetComponent<RectTransform>();
        if (coinIconRect == null)
        {
            return;
        }

        const float healthToCoinGap = 8f;
        //金币数字是居中对齐的，可见字符在文本框中心，所以这里直接按中心偏移来贴近图标
        const float coinToTextCenterOffset = 18f;
        float healthRight = healthRect.anchoredPosition.x + healthRect.rect.width * 0.5f;
        float healthY = healthRect.anchoredPosition.y;

        coinIconRect.anchorMin = healthRect.anchorMin;
        coinIconRect.anchorMax = healthRect.anchorMax;
        coinIconRect.pivot = healthRect.pivot;
        coinIconRect.anchoredPosition = new Vector2(
            healthRight + healthToCoinGap + coinIconRect.rect.width * 0.5f,
            healthY);

        if (coinText != null)
        {
            RectTransform textRect = coinText.rectTransform;
            textRect.anchorMin = healthRect.anchorMin;
            textRect.anchorMax = healthRect.anchorMax;
            textRect.pivot = healthRect.pivot;
            textRect.anchoredPosition = new Vector2(
                coinIconRect.anchoredPosition.x + coinIconRect.rect.width * 0.5f + coinToTextCenterOffset,
                healthY);
        }
    }

    private void Update()
    {
        //护盾期间血条显示护盾值并变灰，护盾结束自动恢复血量显示
        RefreshHealthBar();

        //死亡界面出现时隐藏黄条和蓝条，避免叠在 "YOU DIED" 页面上
        if (deathScreen != null && deathScreen.activeSelf)
        {
            if (dashCooldownSlider != null && dashCooldownSlider.gameObject.activeSelf)
            {
                dashCooldownSlider.gameObject.SetActive(false);
            }
            if (skillCooldownSlider != null && skillCooldownSlider.gameObject.activeSelf)
            {
                skillCooldownSlider.gameObject.SetActive(false);
            }
            if (rSkillCooldownSlider != null && rSkillCooldownSlider.gameObject.activeSelf)
            {
                rSkillCooldownSlider.gameObject.SetActive(false);
            }
        }

        //闪避冷却能量条：满格表示可闪避，冷却中逐渐回落
        if (dashCooldownSlider != null && PlayerLogic.Instance != null)
        {
            dashCooldownSlider.value = PlayerLogic.Instance.DashCooldownRatio;
        }

        //技能冷却蓝条：满格表示当前武器技能可以释放，按 Q 后回落，冷却结束回满
        if (skillCooldownSlider != null && PlayerLogic.Instance != null &&
            PlayerLogic.Instance.availableWeapons != null &&
            PlayerLogic.Instance.currentGun >= 0 &&
            PlayerLogic.Instance.currentGun < PlayerLogic.Instance.availableWeapons.Count)
        {
            Gun currentGun = PlayerLogic.Instance.availableWeapons[PlayerLogic.Instance.currentGun];
            skillCooldownSlider.value = currentGun != null ? currentGun.SkillCooldownRatio : 1f;

            //白色品质未解锁 Q 技能：蓝条显示成灰色空槽，区别于"冷却中"的蓝条
            bool locked = currentGun != null && currentGun.SkillLockedByQuality;
            if (skillCooldownFill != null)
            {
                skillCooldownFill.color = locked ? SkillBarLockedFill : SkillBarReadyFill;
            }
            if (skillCooldownBackground != null)
            {
                skillCooldownBackground.color = locked ? SkillBarLockedBackground : SkillBarReadyBackground;
            }
        }

        //R技能冷却绿条：满格表示 R 技能可用；Bob 护盾存续期间不走 CD，破盾或到期后回落
        if (rSkillCooldownSlider != null && PlayerLogic.Instance != null)
        {
            rSkillCooldownSlider.value = PlayerLogic.Instance.RSkillCooldownRatio;
        }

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
