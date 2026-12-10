using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 角色 R 技能特效：运行时按网格切分 Resources/CharacterSkills 下的序列帧并循环播放。
/// 特效会跟随角色、固定在角色脚下；由 PlayerLogic 在技能效果结束时销毁。
/// 纯视觉，不造成伤害；伤害/Buff 逻辑在 PlayerLogic 里。
/// </summary>
public class CharacterSkillEffect : MonoBehaviour
{
    public enum SkillType
    {
        Shield,      //Bob：护盾
        SlowEnemies, //Jack：减速敌人
        AttackUp,    //FHero：攻击提升
        SpeedUp      //Tom：移速提升
    }

    public enum PlayMode
    {
        Loop,      //循环播放（雷/水）
        PlayOnce,  //播放一次后销毁（绿色护盾、冰在玩家身上）
        LastFrame  //只显示一张静态帧（冰在敌人身上，作为减速标记）
    }

    [Header("序列帧")]
    public string resourceName;
    public int columns = 6;
    public int rows = 10;
    public int frameCount = 60;
    public float fps = 24f;
    public float pixelsPerUnit = 128f;
    public float effectScale = 2f;
    //只循环前段有效帧（跳过尾部消散到空白的帧），0 表示循环全部帧
    public int loopFrameCount = 0;
    public PlayMode playMode = PlayMode.Loop;
    //LastFrame 模式使用的静态帧；-1 表示用最后一帧。
    //冰霜标记专用：IcePulse 最后几帧已经消散成小点，需要指定完整雪花那一帧。
    public int staticFrameIndex = -1;

    [Header("跟随角色")]
    public Transform followTarget;
    //相对角色中心的偏移：负值 = 脚下
    public Vector3 followOffset = new Vector3(0f, -0.55f, 0f);

    private SpriteRenderer sr;
    private Sprite[] frames;
    private int frameIndex;
    private float frameTimer;

    //释放瞬间的爆发表现
    private SpriteRenderer burstRing;
    private float burstTimer;
    private float pulseTime;
    private Color skillColor = Color.white;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
        }
        //与角色同在 Player 图层，但用负排序值渲染在角色身后
        sr.sortingLayerName = "Player";
        sr.sortingOrder = -5;
    }

    private void Start()
    {
        transform.localScale = Vector3.one * Mathf.Max(0.1f, effectScale);
        LoadFrames();
        ApplyFollow();

        skillColor = GetSkillColor();
        //LastFrame 是敌人身上的减速静态标记，不需要释放爆发效果
        if (playMode != PlayMode.LastFrame)
        {
            //释放瞬间：一次性碎片爆发 + 扩散冲击环，让技能发动更醒目
            HitEffect.Spawn(transform.position, skillColor, Mathf.Max(1.2f, effectScale), "Player", -7);
            CreateBurstRing();
        }

        //本体入场时先放大再回落到常态
        pulseTime = 0f;
    }

    private Color GetSkillColor()
    {
        if (resourceName == "GreenShield") return new Color(0.35f, 1f, 0.45f, 1f);
        if (resourceName == "ThunderBlackHole") return new Color(0.75f, 0.45f, 1f, 1f);
        if (resourceName == "IcePulse") return new Color(0.45f, 0.9f, 1f, 1f);
        if (resourceName == "WaterBlackHole") return new Color(0.3f, 0.65f, 1f, 1f);
        return new Color(1f, 0.85f, 0.3f, 1f);
    }

    private static Sprite ringSprite;
    private static Sprite GetRingSprite()
    {
        if (ringSprite != null)
        {
            return ringSprite;
        }
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.5f;
        float width = 8f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01((radius - d) / width) * Mathf.Clamp01((d - (radius - width)) / width);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return ringSprite;
    }

    private void CreateBurstRing()
    {
        GameObject ringObj = new GameObject("SkillBurstRing");
        ringObj.transform.SetParent(transform, false);
        burstRing = ringObj.AddComponent<SpriteRenderer>();
        burstRing.sprite = GetRingSprite();
        burstRing.color = new Color(skillColor.r, skillColor.g, skillColor.b, 0.9f);
        //冲击环同样放在角色身后
        burstRing.sortingLayerName = "Player";
        burstRing.sortingOrder = -6;
        ringObj.transform.localScale = Vector3.one * 0.6f;
    }

    private void UpdateBurstRing()
    {
        if (burstRing == null)
        {
            return;
        }
        burstTimer += Time.deltaTime;
        float t = Mathf.Clamp01(burstTimer / 0.55f);
        burstRing.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 2.4f, t);
        Color c = burstRing.color;
        c.a = Mathf.Lerp(0.9f, 0f, t);
        burstRing.color = c;
        if (t >= 1f)
        {
            Destroy(burstRing.gameObject);
            burstRing = null;
        }
    }

    private void LateUpdate()
    {
        //每帧跟随角色；角色被销毁时特效自动消失
        ApplyFollow();
    }

    private void ApplyFollow()
    {
        if (followTarget == null)
        {
            Destroy(gameObject);
            return;
        }
        transform.position = followTarget.position + followOffset;
    }

    private void LoadFrames()
    {
        Texture2D texture = Resources.Load<Texture2D>("CharacterSkills/" + resourceName);
        if (texture == null)
        {
            Debug.LogError("找不到角色技能序列帧：Resources/CharacterSkills/" + resourceName);
            enabled = false;
            return;
        }

        texture.filterMode = FilterMode.Point;
        int cols = Mathf.Max(1, columns);
        int rowsCount = Mathf.Max(1, rows);
        float frameWidth = texture.width / (float)cols;
        float frameHeight = texture.height / (float)rowsCount;
        int total = Mathf.Clamp(frameCount, 1, cols * rowsCount);

        frames = new Sprite[total];
        for (int i = 0; i < total; i++)
        {
            int row = i / cols;
            int col = i % cols;
            Rect rect = new Rect(col * frameWidth, (rowsCount - 1 - row) * frameHeight, frameWidth, frameHeight);
            frames[i] = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }

        //LastFrame 模式：定格在指定帧（冰霜标记用完整雪花帧），未指定才用最后一帧
        int staticIndex = staticFrameIndex >= 0 ? Mathf.Clamp(staticFrameIndex, 0, frames.Length - 1) : frames.Length - 1;
        sr.sprite = playMode == PlayMode.LastFrame ? frames[staticIndex] : frames[0];
    }

    private void Update()
    {
        //释放瞬间的扩散冲击环
        UpdateBurstRing();

        //本体入场放大回落后，持续轻微脉动（静态末帧模式保持固定大小）
        if (playMode == PlayMode.LastFrame)
        {
            transform.localScale = Vector3.one * Mathf.Max(0.1f, effectScale);
        }
        else
        {
            pulseTime += Time.deltaTime;
            float intro = Mathf.Clamp01(pulseTime / 0.3f);
            float pulse = 1f + 0.08f * Mathf.Sin(pulseTime * 5f);
            float scale = Mathf.Max(0.1f, effectScale) * Mathf.Lerp(1.5f, pulse, intro);
            transform.localScale = Vector3.one * scale;
        }

        if (frames == null || frames.Length == 0)
        {
            return;
        }

        //只显示最后一帧：不推进动画
        if (playMode == PlayMode.LastFrame)
        {
            return;
        }

        frameTimer += Time.deltaTime;
        float interval = 1f / Mathf.Max(1f, fps);
        int loopCount = loopFrameCount > 0 ? Mathf.Min(loopFrameCount, frames.Length) : frames.Length;
        while (frameTimer >= interval)
        {
            frameTimer -= interval;
            frameIndex++;
            if (frameIndex >= loopCount)
            {
                if (playMode == PlayMode.PlayOnce)
                {
                    //播放一次到末帧后销毁，不再循环
                    frameIndex = loopCount - 1;
                    sr.sprite = frames[frameIndex];
                    Destroy(gameObject);
                    return;
                }
                //回到第一帧重新播放，并重新触发入场放大，避免看起来卡在尾部空白帧循环
                frameIndex = 0;
                pulseTime = 0f;
            }
            sr.sprite = frames[frameIndex];
        }
    }

    /// <summary>
    /// 生成一个角色 R 技能特效，跟随目标并持续循环，直到外部销毁或目标消失。
    /// </summary>
    public static CharacterSkillEffect Spawn(string resourceName, Vector3 position, int columns, int rows,
        int frameCount, float pixelsPerUnit, float effectScale,
        Transform followTarget = null, Vector3? followOffset = null, PlayMode playMode = PlayMode.Loop,
        int staticFrameIndex = -1)
    {
        GameObject effectObject = new GameObject("CharacterSkill_" + resourceName);
        effectObject.transform.position = position;

        CharacterSkillEffect effect = effectObject.AddComponent<CharacterSkillEffect>();
        effect.resourceName = resourceName;
        effect.columns = Mathf.Max(1, columns);
        effect.rows = Mathf.Max(1, rows);
        int totalFrames = Mathf.Max(1, frameCount);
        effect.frameCount = totalFrames;
        //尾部约 30% 是消散到空白的帧，只循环前 70% 的有效动画段
        effect.loopFrameCount = Mathf.Max(1, Mathf.RoundToInt(totalFrames * 0.7f));
        effect.pixelsPerUnit = Mathf.Max(1f, pixelsPerUnit);
        effect.effectScale = Mathf.Max(0.1f, effectScale);
        effect.playMode = playMode;
        effect.staticFrameIndex = staticFrameIndex;
        effect.followTarget = followTarget;
        if (followTarget != null)
        {
            if (followOffset.HasValue)
            {
                effect.followOffset = followOffset.Value;
            }
            effectObject.transform.position = followTarget.position + effect.followOffset;
        }
        return effect;
    }
}
