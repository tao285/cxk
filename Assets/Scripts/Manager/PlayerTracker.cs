using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerTracker : Singleton<PlayerTracker>
{
    public int currentHealth, maxHealth, currentCoins;

    protected override  void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }
}
