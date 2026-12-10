using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Gun : MonoBehaviour
{
    public GameObject bullet;
    public Transform firePoint;//射击位置

    private float shootCounter;//射击冷却计时器
    public float intervalShootTime;//连发间隔时间
    public float singleFireCooldown = 0.5f;//单发射击冷却时间（防止狂点鼠标）
    public int damage = -1;//本武器伤害；-1表示不覆盖，沿用子弹预制体自身伤害（未配置的武器保持原样）

    public bool runningFire, singleFire;
    //长按左键连发时的间隔倍率：第一发保持原速，持续按住时按倍率拉长间隔（2=射速降低一半）
    public float holdFireIntervalMultiplier = 2f;

    public Sprite weaponUI;
    public string weaponName;
    public int itemCost;

    [Header("品质升级")]
    //0=白 1=绿 2=蓝 3=金 4=红；白色即当前预制体强度，每升一级 +1 伤害/+1 技能伤害、范围变大
    public int quality = 0;
    //红色品质的技能伤害：由武器类型决定（Pistol=999, Submachine=9999, Rifle=99999）
    public int redSkillDamage = 999;
    //红色品质的普通伤害定值；>=0 时覆盖白色基准+4，让红色不随白色数值调整而变弱
    //-1 表示沿用逐品质 +1 的递进规则
    public int redDamage = -1;
    //白色（初始）数值缓存，运行时由 Awake 记录，避免重复升级叠加
    private int baseDamage;
    private int baseSkillDamage;
    private float baseSkillScale;
    private float baseSkillRadius;
    private bool qualityReady;//基础数值是否已缓存，保证 Awake 未触发时也能正确初始化
    private SpriteRenderer gunSprite;//枪身上的 SpriteRenderer，用于品质染色/发光
    private static readonly Color[] QualityColors =
    {
        Color.white,                               //0 白
        new Color(0.25f, 1f, 0.35f, 1f),           //1 绿
        new Color(0.25f, 0.6f, 1f, 1f),            //2 蓝
        new Color(1f, 0.78f, 0.1f, 1f),            //3 金
        new Color(1f, 0.18f, 0.18f, 1f)            //4 红
    };
    public static string QualityName(int q)
    {
        switch (q)
        {
            case 1: return "绿";
            case 2: return "蓝";
            case 3: return "金";
            case 4: return "红";
            default: return "白";
        }
    }
    public static Color QualityColor(int q)
    {
        return QualityColors[Mathf.Clamp(q, 0, QualityColors.Length - 1)];
    }

    //非 Pistol 武器（Rifle 冰 / Submachine Gun 雷）的单道 Q 技能：品质每升一级，范围只 +0.2 单位
    public const float SingleSkillRadiusGrowthPerQuality = 0.2f;
    //Pistol 水花技能：从蓝色品质起，每级让特效缩放与判定范围明显变大
    public const float PistolSkillSizeGrowthPerQuality = 0.8f;

    //Pistol（名称为 "Pistol"）走"普通逐级成长"：
    //绿色只解锁 Q 技能、不增加任何数值；红色也不触发巨额伤害 / 全房间技能，只是继续每级 +1。
    //其余武器（Rifle / Submachine Gun）的 Q 技能都是单道，范围每级只小幅 +0.2。
    public bool PlainQualityProgression
    {
        get { return weaponName == "Pistol"; }
    }

    [Header("Q技能")]
    public bool hasSkill;
    public WeaponSkillEffect.SkillKind skillKind;
    public int skillDamage = 5;
    public float skillRadius = 1.8f;
    public int skillHitFrame = 12;
    public float skillCooldown = 6f;
    public float skillScale = 1.6f;
    private float skillCounter;

    //实际 Q 技能冷却：预制体数值减去商店蓝色循环道具累计的缩减，最低保留 0.1 秒
    public float EffectiveSkillCooldown
    {
        get
        {
            //按 4 键开启「所有技能无冷却」后，Q 技能释放完立刻可再放
            if (PlayerLogic.AllSkillsNoCooldown) return 0f;
            return Mathf.Max(0.1f, skillCooldown - PlayerTracker.WeaponSkillCooldownReduction);
        }
    }

    //4 键开启无冷却时立刻清掉当前正在走的冷却
    public void ClearCooldown()
    {
        skillCounter = 0f;
    }

    //商店蓝循环：买下时立刻把"正在冷却的这一次"也缩短，不必等下次释放才生效
    public void ReduceActiveCooldown(float amount)
    {
        if (skillCounter > 0f)
        {
            skillCounter = Mathf.Max(0f, skillCounter - amount);
        }
    }

    //Q 技能是否解锁：白色品质锁住技能，绿色及以上品质才允许释放（所有武器统一规则）
    public bool SkillUnlocked
    {
        get { return hasSkill && quality >= 1; }
    }

    //是否因为白色品质被锁住，供 UI 把蓝条标成"未解锁"状态
    public bool SkillLockedByQuality
    {
        get { return hasSkill && quality < 1; }
    }

    //Q 技能冷却比例：1 表示可用，0 表示刚释放；没有技能的武器保持满格
    //白色品质未解锁时为空条，配合 UI 灰色槽表示技能尚未解锁
    public float SkillCooldownRatio
    {
        get
        {
            if (!hasSkill || skillCooldown <= 0f)
            {
                return 1f;
            }
            if (!SkillUnlocked)
            {
                return 0f;
            }
            if (PlayerLogic.AllSkillsNoCooldown) return 1f;
            return 1f - Mathf.Clamp01(skillCounter / EffectiveSkillCooldown);
        }
    }

    private void Awake()
    {
        ApplyQuality();
    }

    //记录白色初始数值与红色专属伤害：预制体上的 damage/skill 就是白色强度，升级都基于它计算
    private void EnsureBaseValues()
    {
        if (qualityReady)
        {
            return;
        }
        qualityReady = true;

        baseDamage = damage;
        baseSkillDamage = skillDamage;
        baseSkillScale = skillScale;
        baseSkillRadius = skillRadius;

        //红色品质技能伤害按武器区分：手枪999 / 冲锋枪9999 / 步枪99999
        if (weaponName == "Submachine Gun")
        {
            redSkillDamage = 9999;
        }
        else if (weaponName == "Rifle")
        {
            redSkillDamage = 99999;
        }
        else
        {
            redSkillDamage = 999;
        }

        //枪身上通常有一个子 SpriteRenderer（GunSR），用它做品质染色和发光
        SpriteRenderer[] srs = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < srs.Length; i++)
        {
            if (srs[i].sprite != null)
            {
                gunSprite = srs[i];
                break;
            }
        }
    }

    //根据当前品质重算数值与外观；每级 +1 普通伤害、+1 技能伤害，技能范围按品质小幅递增
    public void SetQuality(int q)
    {
        quality = Mathf.Clamp(q, 0, 4);
        ApplyQuality();
    }

    private void ApplyQuality()
    {
        EnsureBaseValues();
        int q = Mathf.Clamp(quality, 0, 4);

        //Pistol 特殊规则：绿色(1)只解锁 Q 技能、不加任何数值；
        //红色(4)也不使用 redDamage / redSkillDamage / 全房间范围，只是继续每级 +1 地普通成长。
        if (PlainQualityProgression)
        {
            //step：白 0 / 绿 0 / 蓝 1 / 金 2 / 红 3（从蓝色起才逐级累加）
            int step = q <= 1 ? 0 : q - 1;
            damage = baseDamage + step;
            skillDamage = baseSkillDamage + step;
            skillRadius = baseSkillRadius + PistolSkillSizeGrowthPerQuality * step;
            skillScale = baseSkillScale + PistolSkillSizeGrowthPerQuality * step;
        }
        else
        {
            //普通伤害：白色=初始，每级 +1；红色为普通射击也保持"越高越强"但不夸张（初始+4）
            //红色品质若配置了定值，则保持不变；其余品质按白色基准逐品质 +1
            if (q >= 4 && redDamage >= 0)
            {
                damage = redDamage;
            }
            else
            {
                damage = baseDamage + q;
            }

            //技能伤害：白色=初始，每级 +1；红色按武器专属巨额伤害
            if (q >= 4)
            {
                skillDamage = Mathf.Max(1, redSkillDamage);
            }
            else
            {
                skillDamage = baseSkillDamage + q;
            }

            //雷 / 冰单道技能：范围每级只 +0.2 单位，升级仍有成长但幅度明显收敛
            skillRadius = baseSkillRadius + SingleSkillRadiusGrowthPerQuality * q;
            skillScale = baseSkillScale + SingleSkillRadiusGrowthPerQuality * q;
        }

        //染色与发光：白色保持原样不发光，其余按品质色发光（提亮 + 轻微 tint）
        if (gunSprite != null)
        {
            if (q <= 0)
            {
                gunSprite.color = Color.white;
            }
            else
            {
                Color c = QualityColors[q];
                //偏白的高亮色，作为"发光"效果；保留一定亮度让武器仍看得清
                gunSprite.color = Color.Lerp(c, Color.white, 0.25f);
            }
        }
    }

    private void Update()
    {
        if (LevelManager.Instance != null && PlayerLogic.Instance != null && !LevelManager.Instance.isPause && PlayerLogic.Instance.canMove)
        {
            //连发和单发共用同一个冷却计时器，暂停或不能移动时不计时
            if (shootCounter > 0)
            {
                shootCounter -= Time.deltaTime;
            }

            //Q 键释放当前武器技能，每把武器独立冷却
            //白色品质不解锁技能：按 Q 完全无效，也不进入冷却，升级后立即可用
            if (!SkillUnlocked)
            {
                skillCounter = 0f;
            }
            else
            {
                //无冷却模式下每帧归零，切换瞬间立即生效
                if (PlayerLogic.AllSkillsNoCooldown)
                {
                    skillCounter = 0f;
                }
                else if (skillCounter > 0)
                {
                    skillCounter -= Time.deltaTime;
                }
                if (skillCounter <= 0 && Input.GetKeyDown(KeyCode.Q))
                {
                    CastSkill();
                    skillCounter = EffectiveSkillCooldown;
                }
            }

            if (runningFire)
            {
                if (shootCounter <= 0 && Input.GetMouseButton(0))
                {
                    //按下瞬间是第一发，保持原射速；持续按住（长按连发）时把间隔按倍率拉长，
                    //射速降低一半。点一下就松开不受影响。
                    bool holdFire = !Input.GetMouseButtonDown(0);
                    Fire();
                    shootCounter = intervalShootTime * (holdFire ? Mathf.Max(1f, holdFireIntervalMultiplier) : 1f);
                }
            }
            else if (singleFire)
            {
                //单发武器也必须等冷却结束才能再次发射，狂点鼠标无效
                if (shootCounter <= 0 && Input.GetMouseButtonDown(0))
                {
                    Fire();
                    shootCounter = singleFireCooldown;
                }
            }
        }
    }

    //Q 技能默认落在鼠标指向的世界坐标，保证"定点"释放
    private void CastSkill()
    {
        //双保险：白色品质不允许释放技能（正常流程已由 Update 拦截）
        if (!SkillUnlocked)
        {
            return;
        }

        //技能音效：手枪=水花命中、步枪=冰冻地裂、冲锋枪=雷暴电柱
        if (AudioManager.Instance != null)
        {
            if (weaponName == "Rifle") AudioManager.Instance.PlaySkillSFX("RifleSkill_Freeze");
            else if (weaponName == "Submachine Gun") AudioManager.Instance.PlaySkillSFX("SubmachineSkill_Thunder");
            else if (weaponName == "Pistol") AudioManager.Instance.PlaySkillSFX("PistolSkill_Water");
        }

        Vector3 target = transform.position;
        //Pistol 红色走普通成长：特效按金色品质播放，不触发红色专属的巨额飘字 / 全屏表现
        int effectQuality = PlainQualityProgression ? Mathf.Min(quality, 3) : quality;
        if (Camera.main != null)
        {
            Vector3 mouse = Input.mousePosition;
            mouse.z = -Camera.main.transform.position.z;
            Vector3 world = Camera.main.ScreenToWorldPoint(mouse);
            world.z = 0f;
            target = world;
        }

        //攻击 buff 作用于 Q 技能；红色巨额伤害不受 15 上限约束，其余品质沿用上限
        //Pistol 红色仍然走普通结算（受攻击倍率与 1~15 上限约束）
        int finalSkillDamage;
        if (quality >= 4 && !PlainQualityProgression)
        {
            finalSkillDamage = skillDamage;
        }
        else
        {
            finalSkillDamage = Mathf.Clamp(Mathf.RoundToInt(skillDamage * PlayerLogic.AttackMultiplier), 1, 15);
        }

        //商店绿剑：技能伤害加成放在品质/攻击倍率结算之后，不会被 1~15 的上限吃掉
        finalSkillDamage = Mathf.Max(1, finalSkillDamage + PlayerTracker.SkillDamageBonus);

        //雷 / 冰：普通品质单道落在鼠标位置；红色品质 9x8 网格铺满整个可视区域（红色专属全屏）
        if (skillKind == WeaponSkillEffect.SkillKind.Lightning ||
            skillKind == WeaponSkillEffect.SkillKind.Ice)
        {
            WeaponSkillEffect.SpawnSingle(skillKind, target, finalSkillDamage, skillRadius, skillHitFrame, quality);
            return;
        }

        //水（Pistol）：单次特效，红色同样是普通大小，落在鼠标指向位置
        WeaponSkillEffect.Spawn(skillKind, target, finalSkillDamage, skillRadius, skillHitFrame, skillScale, effectQuality);
    }

    private void Fire()
    {
        AudioManager.Instance.PlaySFX(0);

        //Instantiate(bullet, firePoint.position, firePoint.rotation);
        GameObject gb = ObjectPool.Instance.GetObject(bullet);
        gb.transform.position = firePoint.position;
        gb.transform.rotation = firePoint.rotation;

        //每把武器用自己的伤害覆盖子弹预制体上的默认值（子弹走对象池，必须每次发射都重设）
        //damage 为 -1 的武器（如未配置的拾取武器）保持子弹原伤害
        PlayerBullet playerBullet = gb.GetComponent<PlayerBullet>();
        if (playerBullet != null)
        {
            if (damage >= 0)
            {
                //FHero 的 R 技能：攻击倍率只影响普通射击
                playerBullet.damageToGive = Mathf.RoundToInt(damage * PlayerLogic.AttackMultiplier);
            }

            //商店蓝剑：所有武器（含后来拾取/商店买到的）普通射击都 +1 伤害
            int bonus = PlayerTracker.WeaponDamageBonus;
            if (bonus != 0)
            {
                playerBullet.damageToGive = Mathf.Max(1, playerBullet.damageToGive + bonus);
            }
        }
    }
}
