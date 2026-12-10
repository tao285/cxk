using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : Singleton<AudioManager>
{
   // public static AudioManager instance;

    public AudioSource gameOverMusic, winGameMusic, levelMusic;

    public AudioSource[] sfx;

    protected override void Awake()
    {
        base.Awake();
    }
    public void GameOver()
    {
        levelMusic.Stop();

        gameOverMusic.Play();
    }
    public void GameVectory()
    {
        levelMusic.Stop();

        winGameMusic.Play();
    }
    public void PlaySFX(int sfxToPlay)
    {
        sfx[sfxToPlay].Stop();//为了保证音效上一次一定结束
        sfx[sfxToPlay].Play();

    }

    // ===== 技能音效（7 个新增 mp3，放在 Resources/Audio/SFX/Skills 下）=====
    // 用独立的 AudioSource + Resources.Load，不占用也不改动上面 sfx[] 的既有索引，
    // 避免影响射击 / 受击 / 拾取等原有音效。资源名即技能：
    //   PistolSkill_Water / RifleSkill_Freeze / SubmachineSkill_Thunder /
    //   FHeroSkill_IcePulse / JackSkill_ThunderBlackHole / TomSkill_WaterBlackHole /
    //   BobSkill_GreenShield
    private const string SkillSfxRoot = "Audio/SFX/Skills/";
    private AudioSource skillSource;
    private readonly Dictionary<string, AudioClip> skillClipCache = new Dictionary<string, AudioClip>();

    /// <summary>
    /// 播放一个技能音效。resourceName 传 Skills 目录下 mp3 的文件名（不含扩展名）。
    /// 找不到资源时静默返回，绝不抛异常打断技能逻辑。
    /// </summary>
    public void PlaySkillSFX(string resourceName)
    {
        if (string.IsNullOrEmpty(resourceName)) return;

        AudioClip clip;
        if (!skillClipCache.TryGetValue(resourceName, out clip))
        {
            clip = Resources.Load<AudioClip>(SkillSfxRoot + resourceName);
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] 找不到技能音效：" + SkillSfxRoot + resourceName);
            }
            skillClipCache[resourceName] = clip;
        }
        if (clip == null) return;

        if (skillSource == null)
        {
            skillSource = gameObject.AddComponent<AudioSource>();
            skillSource.playOnAwake = false;
            skillSource.loop = false;
            skillSource.spatialBlend = 0f; //2D 音效，不随距离衰减
            skillSource.volume = 1f;
        }
        skillSource.Stop();
        skillSource.clip = clip;
        skillSource.Play();
    }


}
