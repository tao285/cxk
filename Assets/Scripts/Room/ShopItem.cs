using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 商店商品。同一个商店（同一个父物体）下的 3 个展位在 Awake 时统一分配：
///
///   · 摆枪图标的展位 = 武器展位。进入商店时按概率随机抽一把枪：
///     手枪 70% / 步枪 10% / 冲锋枪 20%（合计 100%）。
///     抽到后图标 / 名称 / 实际获得的枪 / 价格四者永远一致（图标会换成抽到的那把枪，
///     价格取该枪自己的 itemCost），不会出现「图标和买到手的不一样」。
///   · 摆的不是枪图标的展位，从其余 7 种商品里随机抽、互不重复。
///
/// 靠近时弹出中文效果说明，按 E 购买。
///
/// 8 种商品 = 原有 3 种（武器 / 回血 / 生命上限）+ 新增 5 种：
///   蓝刃 +1 武器伤害(10)、绿刃 +3 技能伤害(10)、
///   蓝沙漏 武器技能冷却 -1 秒(15)、绿沙漏 人物技能冷却 -1 秒(15)、
///   护盾 10% 概率本次不掉血(30)。所有提示文本为中文。
/// </summary>
public class ShopItem : MonoBehaviour
{
    // ============ 原有序列化字段（保持名字，兼容旧 prefab） ============
    public GameObject buyMessage;
    private bool inBuyZone;
    public int itemCost;
    public bool isHealthRestore, isHealthUpgrade, isWeapon;
    public int healthUpgradeAmount;
    public int healthRestoreAmount = 2;//红色爱心每次回复的血量(不加上限)
    public Gun[] potentialGuns;
    private Gun theGun;
    public Image gunSprite;
    public Text infoText;

    public enum ShopItemType
    {
        Weapon,                         //按概率抽武器：手枪70% / 步枪10% / 冲锋枪20%
        HealthRestore,                  //回 2 点血
        HealthUpgrade,                  //生命上限 +1
        WeaponDamageBlue,               //蓝剑：所有武器伤害 +1，10 金
        SkillDamageGreen,               //绿剑：武器 Q 技能伤害 +3，10 金
        WeaponSkillCooldownBlue,        //蓝循环：武器 Q 技能 CD -1s，15 金
        CharacterSkillCooldownGreen,    //绿循环：人物 R 技能 CD -1s，15 金
        DamageDodgeShield               //护盾：每次受击 10% 不掉血，30 金
    }

    // ===== 新增 5 种道具的数值：要调平衡只改这里 =====
    public const int BladeCost = 10;                        //蓝剑 / 绿剑价格
    public const int HourglassCost = 15;                    //蓝循环 / 绿循环价格
    public const int ShieldCost = 30;                       //护盾价格
    public const int WeaponDamagePerBlade = 1;              //蓝剑：武器伤害 +1
    public const int SkillDamagePerBlade = 3;               //绿剑：技能伤害 +3
    public const float CooldownReductionPerHourglass = 1f;  //循环：对应技能 CD -1 秒
    public const float DodgeChancePerShield = 0.1f;         //护盾：每次受击 10% 免伤

    private const string IconRoot = "Art/UI/ShopItems/";
    private const string ChineseFontPath = "Font/ChineseSimHei";
    private const string WeaponPickupRoot = "WeaponPickup";
    private static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();

    private static Font chineseFont;
    private static bool chineseFontTried;

    //工程自带像素字体只含 ASCII，中文提示必须换用导入的黑体（动态字体按需渲染汉字）
    private static Font ChineseFont()
    {
        if (!chineseFontTried)
        {
            chineseFontTried = true;
            chineseFont = Resources.Load<Font>(ChineseFontPath);
            if (chineseFont == null)
            {
                Debug.LogWarning("[ShopItem] 找不到中文字体：" + ChineseFontPath);
            }
        }
        return chineseFont;
    }

    private ShopItemType assignedType;
    private bool assigned;
    private bool shopAssigned;//leader 只分配一次，避免运行时延迟激活的展位重复抽签
    private Image iconImage;
    private Text promptText;
    private Sprite originalSprite;
    private readonly List<Text> alwaysOnLabels = new List<Text>();
    private Dictionary<ShopItemType, Sprite> legacySpriteMap;
    private bool uiReady;

    private static Gun[] resourceGuns;
    private static bool resourceGunsTried;

    // Resources/WeaponPickup 下的 3 把枪。即使某个展位的 potentialGuns 没配，
    // 也能按图标认出它摆的是哪把枪。
    private static Gun[] ResourceGuns()
    {
        if (!resourceGunsTried)
        {
            resourceGunsTried = true;
            List<Gun> guns = new List<Gun>();
            GameObject[] prefabs = Resources.LoadAll<GameObject>(WeaponPickupRoot);
            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] == null) continue;
                WeaponPickup pickup = prefabs[i].GetComponentInChildren<WeaponPickup>(true);
                if (pickup != null && pickup.theGun != null && !guns.Contains(pickup.theGun))
                {
                    guns.Add(pickup.theGun);
                }
            }
            resourceGuns = guns.ToArray();
        }
        return resourceGuns;
    }

    //本展位认识的枪 = prefab 上配的 + Resources 里兜底的全部枪
    private Gun[] KnownGuns()
    {
        List<Gun> guns = new List<Gun>(ResourceGuns());
        if (potentialGuns != null)
        {
            for (int i = 0; i < potentialGuns.Length; i++)
            {
                if (potentialGuns[i] != null && !guns.Contains(potentialGuns[i]))
                {
                    guns.Add(potentialGuns[i]);
                }
            }
        }
        return guns.ToArray();
    }

    private Gun FirstGun()
    {
        Gun[] guns = KnownGuns();
        return guns.Length > 0 ? guns[0] : null;
    }

    //图标 -> 枪：判断这个展位原本摆的是不是枪（是枪图标 = 武器展位）
    private Gun GunForIcon(Sprite icon)
    {
        if (icon == null) return null;
        Gun[] guns = KnownGuns();
        for (int i = 0; i < guns.Length; i++)
        {
            if (guns[i] != null && guns[i].weaponUI != null && guns[i].weaponUI == icon)
            {
                return guns[i];
            }
        }
        return null;
    }

    //武器展位按概率抽枪：手枪 70% / 步枪 10% / 冲锋枪 20%（合计 100%）。
    //抽到哪把，图标/名称/价格/实际获得物就都跟着这把枪走。
    private Gun RandomWeapon()
    {
        Gun[] guns = KnownGuns();
        float roll = Random.Range(0f, 100f);
        string wanted = roll < 70f ? "Pistol" : (roll < 80f ? "Rifle" : "Submachine Gun");
        for (int i = 0; i < guns.Length; i++)
        {
            if (guns[i] != null && guns[i].weaponName == wanted)
            {
                return guns[i];
            }
        }
        //兜底：认识枪但没找到对应名字（例如只导入了部分武器）时，退回任意一把
        return FirstGun();
    }

    // ==================== 生命周期 ====================

    private void Awake()
    {
        EnsureUi();
        AssignTypes();
    }

    private void Start()
    {
        //兜底：极端情况下（运行时才 Instantiate）没被分配到，就按自己的图标决定
        if (!assigned)
        {
            AssignTypes();
        }
        if (!assigned)
        {
            Gun iconGun = GunForIcon(originalSprite);
            if (iconGun != null)
            {
                assignedType = ShopItemType.Weapon;
                theGun = RandomWeapon();
            }
            else
            {
                //1..7 全是非武器商品，绝不会刷出「随机武器」
                assignedType = (ShopItemType)Random.Range(1, 8);
            }
            assigned = true;
        }
        Configure();
    }

    //找到本展位自己的图标 Image、靠近提示 Text、常驻标签 Text。
    //旧 prefab 只有武器展位序列化了 gunSprite/infoText，其余展位运行时自动查。
    private void EnsureUi()
    {
        if (uiReady)
        {
            return;
        }
        uiReady = true;

        iconImage = gunSprite;
        if (iconImage == null)
        {
            Image[] images = GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                //展位图标的 GameObject 名为 "Image"，且已经带 sprite；
                //下方的 "Purchase Image" 是纯色底板，sprite 为空，自然被排除
                if (images[i].gameObject.name == "Image" && images[i].sprite != null)
                {
                    iconImage = images[i];
                    break;
                }
            }
        }
        if (iconImage != null)
        {
            //记下编辑器里摆放的图标，它是「这个展位卖什么枪」的唯一依据
            originalSprite = iconImage.sprite;
        }

        if (buyMessage != null)
        {
            promptText = buyMessage.GetComponentInChildren<Text>(true);
        }
        if (promptText == null)
        {
            promptText = infoText;
        }

        Text[] texts = GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != promptText)
            {
                alwaysOnLabels.Add(texts[i]);
            }
        }

        //中文提示统一换字体；提示框开自动缩放并按词换行，避免汉字比英文宽导致溢出
        Font cjk = ChineseFont();
        if (cjk != null)
        {
            if (promptText != null)
            {
                promptText.font = cjk;
            }
            for (int i = 0; i < alwaysOnLabels.Count; i++)
            {
                alwaysOnLabels[i].font = cjk;
            }
        }
        if (promptText != null)
        {
            promptText.horizontalOverflow = HorizontalWrapMode.Wrap;
            promptText.alignment = TextAnchor.MiddleCenter;
            promptText.resizeTextForBestFit = true;
            promptText.resizeTextMinSize = 9;
            promptText.resizeTextMaxSize = Mathf.Max(18, promptText.fontSize);
        }
    }

    //由同店中 instanceID 最小的展位统一分配，避免 3 个展位各抽一次
    private void AssignTypes()
    {
        Transform root = transform.parent != null ? transform.parent : transform;
        ShopItem[] siblings = root.GetComponentsInChildren<ShopItem>(true);
        if (siblings.Length == 0)
        {
            return;
        }

        ShopItem leader = siblings[0];
        for (int i = 1; i < siblings.Length; i++)
        {
            if (siblings[i].GetInstanceID() < leader.GetInstanceID())
            {
                leader = siblings[i];
            }
        }
        if (leader != this || shopAssigned)
        {
            return;
        }
        shopAssigned = true;

        //收集旧 prefab 上 3 种原商品各自的图标，随机分配后照样用原来的图
        Dictionary<ShopItemType, Sprite> legacy = new Dictionary<ShopItemType, Sprite>();
        for (int i = 0; i < siblings.Length; i++)
        {
            siblings[i].EnsureUi();
            ShopItemType original = siblings[i].LegacyType();
            if (!legacy.ContainsKey(original) && siblings[i].originalSprite != null)
            {
                legacy.Add(original, siblings[i].originalSprite);
            }
        }

        //图标是枪图标的展位 = 武器展位：按概率抽一把枪（手枪70%/步枪10%/冲锋枪20%）。
        //抽到哪把， Configure 会把图标换成那把枪、价格取该枪 itemCost，四者始终一致。
        List<ShopItem> freeSlots = new List<ShopItem>();
        for (int i = 0; i < siblings.Length; i++)
        {
            siblings[i].legacySpriteMap = legacy;
            Gun iconGun = siblings[i].GunForIcon(siblings[i].originalSprite);
            if (iconGun != null)
            {
                siblings[i].assignedType = ShopItemType.Weapon;
                siblings[i].theGun = siblings[i].RandomWeapon();
                siblings[i].assigned = true;
            }
            else
            {
                freeSlots.Add(siblings[i]);
            }
        }

        //其余展位从 7 种非武器商品里随机抽、互不重复（武器不再进随机池）
        List<ShopItemType> pool = new List<ShopItemType>
        {
            ShopItemType.HealthRestore,
            ShopItemType.HealthUpgrade,
            ShopItemType.WeaponDamageBlue,
            ShopItemType.SkillDamageGreen,
            ShopItemType.WeaponSkillCooldownBlue,
            ShopItemType.CharacterSkillCooldownGreen,
            ShopItemType.DamageDodgeShield
        };

        for (int i = 0; i < freeSlots.Count; i++)
        {
            ShopItemType pick;
            if (pool.Count > 0)
            {
                int index = Random.Range(0, pool.Count);
                pick = pool[index];
                pool.RemoveAt(index);
            }
            else
            {
                //展位数超过商品种类时允许重复，但只在 1..7 里抽，绝不出现随机武器
                pick = (ShopItemType)Random.Range(1, 8);
            }
            freeSlots[i].assignedType = pick;
            freeSlots[i].assigned = true;
        }
    }

    //旧序列化字段只用来认出这个展位原本摆的是什么，好复用它的图标
    private ShopItemType LegacyType()
    {
        if (isWeapon) return ShopItemType.Weapon;
        if (isHealthRestore) return ShopItemType.HealthRestore;
        if (isHealthUpgrade) return ShopItemType.HealthUpgrade;
        return ShopItemType.Weapon;
    }

    // ==================== 展示 ====================

    private void Configure()
    {
        if (assignedType == ShopItemType.Weapon)
        {
            //双保险：分配阶段没拿到枪时再按图标认一次
            if (theGun == null) theGun = GunForIcon(originalSprite);
            if (theGun == null) theGun = FirstGun();
            if (theGun == null)
            {
                //一把枪都找不到时退化成回血药水，避免卖空气
                assignedType = ShopItemType.HealthRestore;
            }
        }

        itemCost = CostOf(assignedType);

        if (iconImage != null)
        {
            Sprite icon = IconOf(assignedType);
            if (icon != null)
            {
                iconImage.sprite = icon;
            }
            //着色版本身已经带颜色；原商品图标也保持白色
            iconImage.color = Color.white;
            iconImage.preserveAspect = true;
        }

        //常驻标签：名字 + 价格（原 prefab 里写死的 "HP"/"Weapon" 在这里被覆盖）
        string label = NameOf(assignedType) + "\n【" + itemCost + " 金币】";
        for (int i = 0; i < alwaysOnLabels.Count; i++)
        {
            Text t = alwaysOnLabels[i];
            t.text = label;
            t.fontSize = 18;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 8;
            t.resizeTextMaxSize = 22;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        if (promptText != null)
        {
            promptText.text = BuildPrompt();
        }
        if (buyMessage != null)
        {
            buyMessage.SetActive(false);
        }
    }

    private Sprite IconOf(ShopItemType type)
    {
        switch (type)
        {
            case ShopItemType.WeaponDamageBlue: return LoadIcon("Shop_Sword_Blue");
            case ShopItemType.SkillDamageGreen: return LoadIcon("Shop_Sword_Green");
            case ShopItemType.WeaponSkillCooldownBlue: return LoadIcon("Shop_Cooldown_Blue");
            case ShopItemType.CharacterSkillCooldownGreen: return LoadIcon("Shop_Cooldown_Green");
            case ShopItemType.DamageDodgeShield: return LoadIcon("Shop_Shield_Dodge");
            case ShopItemType.Weapon:
                //武器图标就是展位摆的那张枪图，卖的也是这把枪
                if (theGun != null && theGun.weaponUI != null) return theGun.weaponUI;
                break;
        }

        //原有 3 种商品沿用 prefab 里对应展位的图标
        Sprite legacy;
        if (legacySpriteMap != null && legacySpriteMap.TryGetValue(type, out legacy))
        {
            return legacy;
        }
        return originalSprite;
    }

    private static Sprite LoadIcon(string name)
    {
        Sprite sprite;
        if (!iconCache.TryGetValue(name, out sprite))
        {
            sprite = Resources.Load<Sprite>(IconRoot + name);
            iconCache[name] = sprite;
            if (sprite == null)
            {
                Debug.LogWarning("[ShopItem] 找不到商店道具图标：" + IconRoot + name);
            }
        }
        return sprite;
    }

    private int CostOf(ShopItemType type)
    {
        switch (type)
        {
            //价格直接取这把枪自己的 itemCost：Pistol 10 / Rifle 25 / Submachine Gun 15
            case ShopItemType.Weapon: return theGun != null && theGun.itemCost > 0 ? theGun.itemCost : 5;
            case ShopItemType.HealthRestore: return 5;
            case ShopItemType.HealthUpgrade: return 10;
            case ShopItemType.WeaponDamageBlue:
            case ShopItemType.SkillDamageGreen: return BladeCost;
            case ShopItemType.WeaponSkillCooldownBlue:
            case ShopItemType.CharacterSkillCooldownGreen: return HourglassCost;
            case ShopItemType.DamageDodgeShield: return ShieldCost;
        }
        return 5;
    }

    private string NameOf(ShopItemType type)
    {
        switch (type)
        {
            case ShopItemType.Weapon: return "武器 · " + GunChineseName(theGun);
            case ShopItemType.HealthRestore: return "回血药水";
            case ShopItemType.HealthUpgrade: return "生命上限";
            case ShopItemType.WeaponDamageBlue: return "蓝刃";
            case ShopItemType.SkillDamageGreen: return "绿刃";
            case ShopItemType.WeaponSkillCooldownBlue: return "蓝色沙漏";
            case ShopItemType.CharacterSkillCooldownGreen: return "绿色沙漏";
            case ShopItemType.DamageDodgeShield: return "幸运护盾";
        }
        return "道具";
    }

    private static string GunChineseName(Gun gun)
    {
        if (gun == null) return "武器";
        switch (gun.weaponName)
        {
            case "Pistol": return "手枪";
            case "Rifle": return "步枪";
            case "Submachine Gun": return "冲锋枪";
            default: return gun.weaponName;
        }
    }

    private string EffectOf(ShopItemType type)
    {
        switch (type)
        {
            case ShopItemType.Weapon:
                {
                    string weaponInfo = "获得" + GunChineseName(theGun) + "\n同名武器提升 1 级品质";
                    //Pistol 绿色只解锁技能，靠近提示里如实说明，避免玩家以为也加了伤害
                    if (theGun != null && theGun.PlainQualityProgression)
                    {
                        weaponInfo += "\n绿色品质仅解锁技能，不加数值";
                    }
                    return weaponInfo;
                }
            case ShopItemType.HealthRestore:
                return "回复 " + Mathf.Max(1, healthRestoreAmount) + " 点生命";
            case ShopItemType.HealthUpgrade:
                return "生命上限 +" + Mathf.Max(1, healthUpgradeAmount);
            case ShopItemType.WeaponDamageBlue:
                return "所有武器伤害 +" + WeaponDamagePerBlade + "\n（永久生效，含之后拾取的武器）";
            case ShopItemType.SkillDamageGreen:
                return "武器技能伤害 +" + SkillDamagePerBlade + "\n（永久生效）";
            case ShopItemType.WeaponSkillCooldownBlue:
                return "武器技能冷却 -" + CooldownReductionPerHourglass + " 秒\n（永久生效）";
            case ShopItemType.CharacterSkillCooldownGreen:
                return "人物技能冷却 -" + CooldownReductionPerHourglass + " 秒\n（永久生效）";
            case ShopItemType.DamageDodgeShield:
                return "每次受击有 " + (DodgeChancePerShield * 100f) + "% 概率\n完全不掉血（可叠加）";
        }
        return "";
    }

    private string BuildPrompt()
    {
        return NameOf(assignedType) + "\n" + EffectOf(assignedType)
            + "\n【" + itemCost + " 金币】   [E] 购买";
    }

    // ==================== 购买 ====================

    private void Update()
    {
        if (!inBuyZone)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (LevelManager.Instance.currentCoins >= itemCost)
            {
                LevelManager.Instance.SpendCoins(itemCost);
                ApplyPurchase();
                gameObject.SetActive(false);
                inBuyZone = false;
            }
            else
            {
                AudioManager.Instance.PlaySFX(7);
            }
        }
    }

    private void ApplyPurchase()
    {
        PlayerTracker tracker = PlayerTracker.Instance;

        switch (assignedType)
        {
            case ShopItemType.Weapon:
                //统一的加枪逻辑：同名武器自动升一级（商店购买也可升级）
                if (theGun != null && PlayerLogic.Instance != null)
                {
                    PlayerLogic.Instance.AddGun(theGun, 0);
                }
                break;
            case ShopItemType.HealthRestore:
                PlayerHealthManager.Instance.HealPlayer(Mathf.Max(1, healthRestoreAmount));
                break;
            case ShopItemType.HealthUpgrade:
                PlayerHealthManager.Instance.IncreaseMaxHealth(Mathf.Max(1, healthUpgradeAmount), false);
                break;
            case ShopItemType.WeaponDamageBlue:
                if (tracker != null) tracker.weaponDamageBonus += WeaponDamagePerBlade;
                break;
            case ShopItemType.SkillDamageGreen:
                if (tracker != null) tracker.skillDamageBonus += SkillDamagePerBlade;
                break;
            case ShopItemType.WeaponSkillCooldownBlue:
                if (tracker != null) tracker.weaponSkillCooldownReduction += CooldownReductionPerHourglass;
                //正在冷却的 Q 技能立即少等
                if (PlayerLogic.Instance != null)
                {
                    for (int i = 0; i < PlayerLogic.Instance.availableWeapons.Count; i++)
                    {
                        Gun g = PlayerLogic.Instance.availableWeapons[i];
                        if (g != null) g.ReduceActiveCooldown(CooldownReductionPerHourglass);
                    }
                }
                break;
            case ShopItemType.CharacterSkillCooldownGreen:
                if (tracker != null) tracker.characterSkillCooldownReduction += CooldownReductionPerHourglass;
                if (PlayerLogic.Instance != null) PlayerLogic.Instance.ReduceActiveRSkillCooldown(CooldownReductionPerHourglass);
                break;
            case ShopItemType.DamageDodgeShield:
                //重复购买可叠加概率，上限 100%
                if (tracker != null) tracker.damageDodgeChance = Mathf.Clamp01(tracker.damageDodgeChance + DodgeChancePerShield);
                break;
        }

        AudioManager.Instance.PlaySFX(6);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            //靠近时提示该道具的实际效果与价格
            if (promptText != null)
            {
                promptText.text = BuildPrompt();
            }
            if (buyMessage != null)
            {
                buyMessage.SetActive(true);
            }
            inBuyZone = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            if (buyMessage != null)
            {
                buyMessage.SetActive(false);
            }
            inBuyZone = false;
        }
    }
}
