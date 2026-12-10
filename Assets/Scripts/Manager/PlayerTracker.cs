using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerTracker : Singleton<PlayerTracker>
{
    public int currentHealth, maxHealth, currentCoins;

    //已通过的“大关”数量：每通过一个大关 +1，下一关怪物血量按此递进；重开新游戏时本对象会被销毁重建，自动归零
    public int clearedLevels;
    public int enemyHealthPerLevel = 10;//每通过一个大关，怪物额外增加的生命

    [Header("商店强化（跨关卡保留；重开游戏时随 PlayerTracker 一起销毁清零）")]
    public int weaponDamageBonus;                   //蓝剑：所有武器的普通射击伤害 +1
    public int skillDamageBonus;                    //绿剑：武器 Q 技能伤害 +3
    public float weaponSkillCooldownReduction;      //蓝循环：武器 Q 技能冷却 -1 秒
    public float characterSkillCooldownReduction;   //绿循环：人物 R 技能冷却 -1 秒
    [Range(0f, 1f)]
    public float damageDodgeChance;                 //护盾：每次受击有此概率完全不掉血（0.1 = 10%）

    //静态只读访问：没有 PlayerTracker 实例时安全返回 0，避免菜单/编辑器里空引用
    public static int WeaponDamageBonus { get { return Instance != null ? Instance.weaponDamageBonus : 0; } }
    public static int SkillDamageBonus { get { return Instance != null ? Instance.skillDamageBonus : 0; } }
    public static float WeaponSkillCooldownReduction { get { return Instance != null ? Instance.weaponSkillCooldownReduction : 0f; } }
    public static float CharacterSkillCooldownReduction { get { return Instance != null ? Instance.characterSkillCooldownReduction : 0f; } }
    public static float DamageDodgeChance { get { return Instance != null ? Instance.damageDodgeChance : 0f; } }

    //当前关卡怪物应获得的额外生命
    public int LevelHealthBonus
    {
        get { return Mathf.Max(0, clearedLevels) * Mathf.Max(0, enemyHealthPerLevel); }
    }

    protected override  void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }
}
