using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLogic : MonoBehaviour
{
    //单例模式
    public static PlayerLogic Instance;

    //按 4 键切换：所有玩家技能（武器 Q / 人物 R / 冲刺）无冷却；再按一次恢复正常
    public static bool AllSkillsNoCooldown { get; private set; }

    private Vector3 moveInput;
    private Vector3 mouseInput;
    private Vector3 screenPoint;
    public float moveSpeed;
    private float activeMoveSpeed;//真正的运动速度
    public bool canMove;

    private Rigidbody2D rigi;

    public GameObject gunHand;
    public Transform gunTrans;
    [HideInInspector]public Animator ani;
    public SpriteRenderer spriteR;
    [Header("冲刺技能")]
    public float dashTimeLength;
    public float dashSpeed;
    private float dashCounter;
    public float dashCoolTime;
    private float dashCoolCounter;
    public int dashInvincibility;

    //翻滚期间临时关闭与敌人/Boss的物理碰撞，结束后恢复
    private int playerPhysicsLayer;
    private int enemyPhysicsLayer;
    private int bossPhysicsLayer;
    private bool dashCollisionIgnored;

    [Header("R技能")]
    public CharacterSkillEffect.SkillType rSkillType;
    public string rSkillResource;
    public int rSkillColumns = 6;
    public int rSkillRows = 10;
    public int rSkillFrameCount = 60;
    public float rSkillPixelsPerUnit = 128f;
    public float rSkillEffectScale = 2f;
    private CharacterSkillEffect rSkillEffect;//当前正在播放的 R 技能特效（跟随角色，效果结束时销毁）

    //R 技能特效固定在角色脚下的偏移
    private static readonly Vector3 rSkillFootOffset = new Vector3(0f, -0.55f, 0f);

    //Bob 护盾：持续 shieldDuration 秒，吸收 shieldValue 点伤害；破盾或到期后才进入 CD
    public float shieldDuration = 10f;
    public int shieldValue = 3;
    public float shieldCooldown = 20f;
    private float shieldTimer;
    private int shieldLeft;
    private bool shieldActive;
    private float shieldCdTimer;
    private GameObject shieldVisual;
    private static readonly Color shieldGreen = new Color(0.3f, 1f, 0.3f, 0.45f);

    //其他三个角色的通用 buff
    public float buffDuration = 10f;
    public float buffCooldown = 20f;
    private float buffTimer;
    private float buffCdTimer;

    public float enemySlowRatio = 0.5f;//Jack：全体敌人减速到 50%
    public float attackBuffRatio = 1.5f;//FHero：攻击倍率
    public float speedBuffRatio = 1.5f;//Tom：移速倍率

    //全局倍率，供 EnemyLogic / BossLogic / Gun 读取
    public static float EnemySpeedMultiplier { get; private set; } = 1f;
    public static float AttackMultiplier { get; private set; } = 1f;
    private float speedMultiplier = 1f;

    public List<Gun> availableWeapons = new List<Gun>();
    [HideInInspector]
    public int currentGun;

    public int maxWeapons = 2;//最多只能携带的武器数量
    private static GameObject[] cachedPickups;//用于扔出武器时生成的掉落物（Pistol/Rifle/Submachine）

    //闪避冷却进度（0=刚闪避完，1=冷却结束可再次闪避），供 UI 能量条读取
    public float DashCooldownRatio
    {
        get
        {
            if (dashCoolTime <= 0 || AllSkillsNoCooldown)
            {
                return 1f;
            }
            return 1f - Mathf.Clamp01(dashCoolCounter / dashCoolTime);
        }
    }

    //Bob 护盾状态，供血条 UI 切换为灰色并显示护盾值
    public bool ShieldActive { get { return shieldActive; } }
    public int ShieldLeft { get { return Mathf.Max(0, shieldLeft); } }
    public int ShieldValue { get { return Mathf.Max(1, shieldValue); } }

    //实际 R 技能冷却：护盾 CD / Buff CD 减去商店绿色循环道具累计的缩减，最低保留 0.1 秒
    public float EffectiveRSkillCooldown
    {
        get
        {
            if (AllSkillsNoCooldown) return 0f;
            float baseCd = (rSkillType == CharacterSkillEffect.SkillType.Shield) ? shieldCooldown : buffCooldown;
            return Mathf.Max(0.1f, baseCd - PlayerTracker.CharacterSkillCooldownReduction);
        }
    }

    //商店绿循环：买下时立刻把"正在冷却的这一次"也缩短
    public void ReduceActiveRSkillCooldown(float amount)
    {
        if (rSkillType == CharacterSkillEffect.SkillType.Shield)
        {
            if (shieldCdTimer > 0f) shieldCdTimer = Mathf.Max(0f, shieldCdTimer - amount);
        }
        else
        {
            if (buffCdTimer > 0f) buffCdTimer = Mathf.Max(0f, buffCdTimer - amount);
        }
    }

    //R 技能冷却进度（0=刚放完，1=可用），供 UI 读取
    public float RSkillCooldownRatio
    {
        get
        {
            if (AllSkillsNoCooldown) return 1f;
            float timer = (rSkillType == CharacterSkillEffect.SkillType.Shield) ? shieldCdTimer : buffCdTimer;
            return 1f - Mathf.Clamp01(timer / EffectiveRSkillCooldown);
        }
    }

    private void Awake()
    {
        Instance = this;

        playerPhysicsLayer = LayerMask.NameToLayer("Player");
        enemyPhysicsLayer = LayerMask.NameToLayer("Enemy");
        bossPhysicsLayer = LayerMask.NameToLayer("Boss");

        //换角色/重开时清掉上个角色可能残留的全局 buff
        EnemySpeedMultiplier = 1f;
        AttackMultiplier = 1f;

        DontDestroyOnLoad(gameObject);
    }

    private void OnDisable()
    {
        //玩家被隐藏/死亡时也要恢复碰撞，避免下一局敌人直接穿过玩家
        SetDashCollisionIgnore(false);
    }

    private void OnDestroy()
    {
        //死亡/重开时清掉全局倍率，避免残留 Buff 影响下一局
        if (Instance == this)
        {
            EnemySpeedMultiplier = 1f;
            AttackMultiplier = 1f;
        }
        SetDashCollisionIgnore(false);
        StopRSkillEffect();
    }

    void Start()
    {
        rigi = GetComponent<Rigidbody2D>();
        ani = GetComponent<Animator>();

        activeMoveSpeed = moveSpeed;

        //Bob 护盾光圈：平时隐藏，护盾激活时显示
        if (rSkillType == CharacterSkillEffect.SkillType.Shield)
        {
            SetupShieldVisual();
        }

        RefreshWeaponUI();
    }

    //刷新武器图标与名称：名称带品质标签并按品质着色
    public void RefreshWeaponUI()
    {
        if (UILogic.Instance == null || availableWeapons == null || availableWeapons.Count == 0)
        {
            return;
        }
        if (currentGun < 0 || currentGun >= availableWeapons.Count)
        {
            return;
        }
        Gun gun = availableWeapons[currentGun];
        if (gun == null)
        {
            return;
        }
        UILogic.Instance.currenWeapon.sprite = gun.weaponUI;
        UILogic.Instance.currenWeapon.color = Gun.QualityColor(gun.quality);
        UILogic.Instance.weaponText.text = "[" + Gun.QualityName(gun.quality) + "]" + gun.weaponName;
        UILogic.Instance.weaponText.color = Gun.QualityColor(gun.quality);
    }

    // Update is called once per frame
    void Update()
    {
        //R 技能计时不依赖 canMove，暂停时由 Time.deltaTime 停摆自然冻结
        UpdateRSkill();

        if (canMove && LevelManager.Instance != null && !LevelManager.Instance.isPause)
        {
            rigi.bodyType = RigidbodyType2D.Dynamic;

            moveInput.x = Input.GetAxisRaw("Horizontal");
            moveInput.y = Input.GetAxisRaw("Vertical");//获取键盘输入

            moveInput.Normalize();//对输入的向量单位化，保证速度的一致

            //transform.position = transform.position + new Vector3(moveInput.x*moveSpeed*Time.deltaTime, moveInput.y*moveSpeed*Time.deltaTime, 0);

            //在屏幕坐标系下，进行计算
            mouseInput = Input.mousePosition;
            screenPoint = Camera.main.WorldToScreenPoint(transform.position);

            Vector2 offset = new Vector2(mouseInput.x - screenPoint.x, mouseInput.y - screenPoint.y);
            float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;//弧度转换为角度
            gunTrans.rotation = Quaternion.Euler(0, 0, angle);//赋值给枪的旋转

            Direction();//人物的翻转

            //人物动画
            if (moveInput != Vector3.zero)
            {
                ani.SetBool("isMoving", true);
            }
            else
            {
                ani.SetBool("isMoving", false);
            }

            //冲刺技能的计时
            if (dashCounter > 0)
            {
                dashCounter -= Time.deltaTime;
                if (dashCounter <= 0)//技能释放完毕
                {
                    //恢复时保留 Tom 的移速 buff
                    activeMoveSpeed = moveSpeed * speedMultiplier;
                    dashCoolCounter = AllSkillsNoCooldown ? 0f : dashCoolTime;
                    SetDashCollisionIgnore(false);
                }
            }

            if (dashCoolCounter > 0)
            {
                dashCoolCounter -= Time.deltaTime;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                Dash();
            }

            //R 技能释放
            if (Input.GetKeyDown(KeyCode.R))
            {
                CastRSkill();
            }

            //切换武器的调用
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (availableWeapons.Count > 0)
                {
                    currentGun++;
                    if (currentGun >= availableWeapons.Count)
                    {
                        currentGun = 0;
                    }
                    SwitchWeapon();
                }
                else
                {
                    Debug.LogError("Player has no weapons!");
                }
            }

            //数字键 1/2/3 直接获得武器，4 键切换所有技能无冷却
            HandleWeaponHotkeys();
        }
        else//canMove==false
        {
            rigi.bodyType = RigidbodyType2D.Static;
            ani.SetBool("isMoving", false);
        }


    }
    // ===== 数字键直接获得武器（1/2/3，含小键盘） =====
    //复用 DropCurrentGun 已缓存的 Resources/WeaponPickup 预制体，不需要额外改角色 prefab
    private static readonly string[] HotkeyWeaponNames = { "Pistol", "Rifle", "Submachine Gun" };

    private void HandleWeaponHotkeys()
    {
        //4 键：切换所有玩家技能无冷却（再按一次恢复正常）
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
        {
            ToggleNoCooldown();
            return;
        }

        int index = -1;
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) index = 0;
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) index = 1;
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) index = 2;
        if (index < 0)
        {
            return;
        }

        GameObject pickupPrefab = GetPickupPrefab(HotkeyWeaponNames[index]);
        if (pickupPrefab == null)
        {
            Debug.LogWarning("[PlayerLogic] 找不到武器拾取预制体：" + HotkeyWeaponNames[index]);
            return;
        }
        WeaponPickup pickup = pickupPrefab.GetComponent<WeaponPickup>();
        if (pickup == null || pickup.theGun == null)
        {
            Debug.LogWarning("[PlayerLogic] 武器拾取预制体缺少 theGun：" + HotkeyWeaponNames[index]);
            return;
        }

        //重复按同一个键会走 AddGun 的同名升级逻辑，方便直接测试各品质效果
        AddGun(pickup.theGun, 0);
        Debug.Log("[PlayerLogic] 获得武器：" + pickup.theGun.weaponName);
    }

    private void ToggleNoCooldown()
    {
        AllSkillsNoCooldown = !AllSkillsNoCooldown;
        if (AllSkillsNoCooldown)
        {
            //立刻清掉正在进行的冷却，不用等下一次释放才生效
            shieldCdTimer = 0f;
            buffCdTimer = 0f;
            dashCoolCounter = 0f;
            for (int i = 0; i < availableWeapons.Count; i++)
            {
                if (availableWeapons[i] != null)
                {
                    availableWeapons[i].ClearCooldown();
                }
            }
        }

        DamageNumber.SpawnText(transform.position + new Vector3(0f, 1.2f, 0f),
            AllSkillsNoCooldown ? "技能无冷却：开" : "技能无冷却：关",
            new Color(0.55f, 0.95f, 1f));
        Debug.Log("[PlayerLogic] 所有技能无冷却 = " + AllSkillsNoCooldown);
    }

    private void FixedUpdate()
    {
        rigi.velocity = activeMoveSpeed * moveInput;
    }
    private void Direction()
    {
        if (mouseInput.x > screenPoint.x)
        {
            transform.localScale = Vector3.one;
            gunTrans.localScale = Vector3.one;
        }
        else
        {
            transform.localScale = new Vector3(-1, 1, 1);
            gunTrans.localScale = new Vector3(-1, -1, 1);
        }
    }
    private void Dash()//技能的冷却  释放
    {
        if (dashCoolCounter <= 0 && dashCounter <= 0)
        {
            ani.SetTrigger("dash");

            activeMoveSpeed = dashSpeed;
            dashCounter = dashTimeLength;

            //翻滚期间直接穿过敌人和 Boss，不产生碰撞
            SetDashCollisionIgnore(true);

            //无敌状态
            PlayerHealthManager.Instance.MakeInvincible(dashInvincibility);
        }

    }

    private void SetDashCollisionIgnore(bool ignore)
    {
        if (dashCollisionIgnored == ignore)
        {
            return;
        }
        int playerLayer = playerPhysicsLayer >= 0 ? playerPhysicsLayer : 6;
        int enemyLayer = enemyPhysicsLayer >= 0 ? enemyPhysicsLayer : 8;
        Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, ignore);
        if (bossPhysicsLayer >= 0 && bossPhysicsLayer != enemyLayer)
        {
            Physics2D.IgnoreLayerCollision(playerLayer, bossPhysicsLayer, ignore);
        }
        dashCollisionIgnored = ignore;
    }

    // ============ R 技能 ============
    private void UpdateRSkill()
    {
        float dt = Time.deltaTime;

        if (rSkillType == CharacterSkillEffect.SkillType.Shield)
        {
            //护盾存续期间 CD 不走；破盾或到期时才开始 20 秒 CD
            if (shieldActive)
            {
                shieldTimer -= dt;
                if (shieldTimer <= 0)
                {
                    EndShield();
                }
            }
            if (shieldCdTimer > 0)
            {
                shieldCdTimer -= dt;
            }

            //护盾受击闪白后渐变回绿色
            if (shieldActive && shieldVisual != null)
            {
                SpriteRenderer sr = shieldVisual.GetComponent<SpriteRenderer>();
                if (sr != null && sr.color != shieldGreen)
                {
                    sr.color = Color.Lerp(sr.color, shieldGreen, dt * 8f);
                }
            }
        }
        else
        {
            if (buffTimer > 0)
            {
                buffTimer -= dt;
                if (buffTimer <= 0)
                {
                    EndBuff();
                }
            }
            if (buffCdTimer > 0)
            {
                buffCdTimer -= dt;
            }
        }
    }

    private void CastRSkill()
    {
        if (rSkillType == CharacterSkillEffect.SkillType.Shield)
        {
            //护盾还挂着或还在 CD 都不能再放
            if (!AllSkillsNoCooldown && (shieldActive || shieldCdTimer > 0))
            {
                return;
            }
            shieldActive = true;
            shieldLeft = shieldValue;
            shieldTimer = shieldDuration;
            shieldCdTimer = 0f;
            if (shieldVisual != null)
            {
                shieldVisual.SetActive(true);
            }
            RefreshShieldUI();
            PlayRSkillEffect();
            return;
        }

        //其他三个角色：CD 中不能放
        if (buffCdTimer > 0)
        {
            return;
        }
        buffTimer = buffDuration;
        buffCdTimer = EffectiveRSkillCooldown;

        switch (rSkillType)
        {
            case CharacterSkillEffect.SkillType.SlowEnemies:
                EnemySpeedMultiplier = enemySlowRatio;
                break;
            case CharacterSkillEffect.SkillType.AttackUp:
                AttackMultiplier = attackBuffRatio;
                break;
            case CharacterSkillEffect.SkillType.SpeedUp:
                speedMultiplier = speedBuffRatio;
                activeMoveSpeed = moveSpeed * speedMultiplier;
                break;
        }
        PlayRSkillEffect();
    }

    private void PlayRSkillEffect()
    {
        //先清掉可能残留的旧特效，避免多个特效叠在一起
        StopRSkillEffect();
        if (string.IsNullOrEmpty(rSkillResource))
        {
            return;
        }

        //技能音效：按资源名匹配（四个角色 R 技能各对应一个）
        if (AudioManager.Instance != null)
        {
            if (rSkillResource == "IcePulse") AudioManager.Instance.PlaySkillSFX("FHeroSkill_IcePulse");
            else if (rSkillResource == "ThunderBlackHole") AudioManager.Instance.PlaySkillSFX("JackSkill_ThunderBlackHole");
            else if (rSkillResource == "WaterBlackHole") AudioManager.Instance.PlaySkillSFX("TomSkill_WaterBlackHole");
            else if (rSkillResource == "GreenShield") AudioManager.Instance.PlaySkillSFX("BobSkill_GreenShield");
        }

        //绿色护盾和冰系减速只在玩家身上播放一次后消失；雷/水循环播放
        CharacterSkillEffect.PlayMode mode =
            (rSkillResource == "GreenShield" || rSkillResource == "IcePulse")
                ? CharacterSkillEffect.PlayMode.PlayOnce
                : CharacterSkillEffect.PlayMode.Loop;
        rSkillEffect = CharacterSkillEffect.Spawn(
            rSkillResource,
            transform.position + rSkillFootOffset,
            rSkillColumns, rSkillRows, rSkillFrameCount, rSkillPixelsPerUnit, rSkillEffectScale,
            transform, rSkillFootOffset, mode);
    }

    private void StopRSkillEffect()
    {
        if (rSkillEffect != null)
        {
            Destroy(rSkillEffect.gameObject);
            rSkillEffect = null;
        }
    }

    private void EndShield()
    {
        shieldActive = false;
        shieldLeft = 0;
        shieldTimer = 0f;
        shieldCdTimer = EffectiveRSkillCooldown;
        if (shieldVisual != null)
        {
            shieldVisual.SetActive(false);
        }
        RefreshShieldUI();
        StopRSkillEffect();
    }

    private void RefreshShieldUI()
    {
        if (UILogic.Instance != null)
        {
            UILogic.Instance.RefreshHealthBar();
        }
    }

    private void EndBuff()
    {
        buffTimer = 0f;
        switch (rSkillType)
        {
            case CharacterSkillEffect.SkillType.SlowEnemies:
                EnemySpeedMultiplier = 1f;
                break;
            case CharacterSkillEffect.SkillType.AttackUp:
                AttackMultiplier = 1f;
                break;
            case CharacterSkillEffect.SkillType.SpeedUp:
                speedMultiplier = 1f;
                if (dashCounter <= 0)
                {
                    activeMoveSpeed = moveSpeed;
                }
                break;
        }
        StopRSkillEffect();
    }

    //Bob 护盾吸收伤害：返回 true 表示这次伤害被护盾吃掉，不再扣血
    public bool AbsorbDamageWithShield(int damage)
    {
        if (!shieldActive)
        {
            return false;
        }
        shieldLeft -= damage;
        shieldVisualFlash();
        RefreshShieldUI();
        if (shieldLeft <= 0)
        {
            EndShield();//护盾被打破，此时才进入 CD
            //破盾瞬间给 0.5 秒无敌，避免同一帧后续伤害直接打到血量
            if (PlayerHealthManager.Instance != null)
            {
                PlayerHealthManager.Instance.MakeInvincible(0.5f);
            }
        }
        return true;
    }

    private void SetupShieldVisual()
    {
        if (shieldVisual != null)
        {
            return;
        }
        shieldVisual = new GameObject("ShieldAura");
        shieldVisual.transform.SetParent(transform, false);
        shieldVisual.transform.localPosition = Vector3.zero;
        shieldVisual.transform.localScale = Vector3.one * 2.2f;

        SpriteRenderer sr = shieldVisual.AddComponent<SpriteRenderer>();
        sr.sprite = GetRingSprite();
        sr.color = shieldGreen;
        sr.sortingLayerName = "Objects";
        sr.sortingOrder = 12;
        shieldVisual.SetActive(false);
    }

    private static Sprite ringSprite;
    private static Sprite GetRingSprite()
    {
        if (ringSprite != null)
        {
            return ringSprite;
        }
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.5f;
        float ringWidth = 5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01((radius - dist) / ringWidth) * Mathf.Clamp01((dist - (radius - ringWidth)) / ringWidth);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return ringSprite;
    }

    private void shieldVisualFlash()
    {
        if (shieldVisual != null && shieldActive)
        {
            SpriteRenderer sr = shieldVisual.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = Color.white;
            }
        }
    }

    public void SwitchWeapon()
    {
        foreach (Gun gun in availableWeapons)
        {
            gun.gameObject.SetActive(false);
        }
        availableWeapons[currentGun].gameObject.SetActive(true);//完成武器实例的切换

        RefreshWeaponUI();
    }

    //统一的加枪入口：拾取和商店购买都走这里
    //已有同名武器则升一级；背包已满（maxWeapons 把）时先扔出当前手持的枪
    public bool AddGun(Gun newGunPrefab, int incomingQuality = 0)
    {
        if (newGunPrefab == null)
        {
            return false;
        }

        //已经拥有同名武器：品质 +1（最高红4）；丢弃后再捡回则恢复其原有品质
        foreach (Gun weaponToCheck in availableWeapons)
        {
            if (weaponToCheck != null && newGunPrefab.weaponName == weaponToCheck.weaponName)
            {
                int upgrade = Mathf.Max(weaponToCheck.quality + 1, incomingQuality);
                weaponToCheck.SetQuality(Mathf.Min(4, upgrade));
                currentGun = availableWeapons.IndexOf(weaponToCheck);
                SwitchWeapon();
                return true;
            }
        }

        //背包已满：扔出当前手持的枪，腾出位置
        if (availableWeapons.Count >= maxWeapons)
        {
            DropCurrentGun();
        }

        Gun gunClone = Instantiate(newGunPrefab, gunHand.transform);
        gunClone.transform.position = gunHand.transform.position;
        gunClone.transform.localRotation = Quaternion.Euler(Vector3.zero);//保证枪的图片不旋转
        gunClone.SetQuality(incomingQuality);

        availableWeapons.Add(gunClone);
        currentGun = availableWeapons.Count - 1;
        SwitchWeapon();
        return true;
    }

    //扔出当前手持的枪：在原地生成可再次拾取的掉落物，并销毁手上的实例
    private void DropCurrentGun()
    {
        if (availableWeapons.Count == 0)
        {
            return;
        }

        Gun dropped = availableWeapons[currentGun];
        string droppedName = dropped.weaponName;

        GameObject pickupPrefab = GetPickupPrefab(droppedName);
        if (pickupPrefab != null)
        {
            //稍微偏一点放在玩家脚边，避免和玩家重叠
            Vector3 dropPos = transform.position + new Vector3(0, -0.3f, 0);
            GameObject dropObj = Instantiate(pickupPrefab, dropPos, Quaternion.identity);
            WeaponPickup wp = dropObj.GetComponent<WeaponPickup>();
            if (wp != null)
            {
                wp.quality = dropped.quality;//丢弃保留当前品质，不降级
                wp.waitToCollected = 1.5f;//延迟，防止刚扔出就被立刻捡回
            }
        }

        availableWeapons.RemoveAt(currentGun);
        Destroy(dropped.gameObject);

        if (currentGun >= availableWeapons.Count)
        {
            currentGun = availableWeapons.Count - 1;
        }
        if (currentGun < 0)
        {
            currentGun = 0;
        }
    }

    //根据武器名找到对应的掉落物预制体（从 Resources 加载并缓存）
    private GameObject GetPickupPrefab(string weaponName)
    {
        if (cachedPickups == null)
        {
            cachedPickups = new GameObject[]
            {
                Resources.Load<GameObject>("WeaponPickup/Pistol"),
                Resources.Load<GameObject>("WeaponPickup/Rifle"),
                Resources.Load<GameObject>("WeaponPickup/Submachine")
            };
        }
        foreach (GameObject prefab in cachedPickups)
        {
            if (prefab != null)
            {
                WeaponPickup wp = prefab.GetComponent<WeaponPickup>();
                if (wp != null && wp.theGun != null && wp.theGun.weaponName == weaponName)
                {
                    return prefab;
                }
            }
        }
        return null;
    }
}
