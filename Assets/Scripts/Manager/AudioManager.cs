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


}
