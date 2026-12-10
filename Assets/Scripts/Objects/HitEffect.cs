using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 受击碎片爆炸特效：运行时用白色贴图生成闪光和四散碎片，不依赖额外素材。
/// 敌人和 Boss 受击时调用 HitEffect.Spawn 即可。
/// </summary>
public class HitEffect : MonoBehaviour
{
    private class Shard
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public float life;
        public float spin;
    }

    private static Sprite squareSprite;
    private readonly List<Shard> shards = new List<Shard>();
    private SpriteRenderer flash;
    private float timer;
    private float duration = 0.34f;

    private static Sprite GetSquareSprite()
    {
        if (squareSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            squareSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        }
        return squareSprite;
    }

    //可由调用方指定渲染图层与排序，默认沿用原受击特效的设置
    private string targetLayer = "Objects";
    private int orderBase = 40;

    /// <summary>
    /// 在指定位置生成一次受击爆炸。
    /// </summary>
    public static void Spawn(Vector3 position, Color color, float scale = 1f,
        string sortingLayerName = null, int sortingOrder = 40)
    {
        GameObject obj = new GameObject("HitEffect");
        obj.transform.position = position;
        HitEffect effect = obj.AddComponent<HitEffect>();
        effect.targetLayer = string.IsNullOrEmpty(sortingLayerName) ? "Objects" : sortingLayerName;
        effect.orderBase = sortingOrder;
        effect.Initialize(color, Mathf.Max(0.2f, scale));
    }

    private void Initialize(Color color, float scale)
    {
        Sprite sprite = GetSquareSprite();

        //中心闪光：瞬间放大并淡出
        GameObject flashObj = new GameObject("Flash");
        flashObj.transform.SetParent(transform, false);
        flash = flashObj.AddComponent<SpriteRenderer>();
        flash.sprite = sprite;
        flash.color = new Color(1f, 1f, 1f, 1f);
        flash.sortingLayerName = targetLayer;
        flash.sortingOrder = orderBase;

        //四散碎片：橙红为主，模拟击碎/爆裂
        int shardCount = 10;
        for (int i = 0; i < shardCount; i++)
        {
            GameObject shardObj = new GameObject("Shard");
            shardObj.transform.SetParent(transform, false);
            SpriteRenderer sr = shardObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = i % 3 == 0 ? color : new Color(1f, 0.65f, 0.15f, 1f);
            sr.sortingLayerName = targetLayer;
            sr.sortingOrder = orderBase + 1;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float size = Random.Range(0.08f, 0.18f) * scale;
            shardObj.transform.localScale = new Vector3(size, size, 1f);

            shards.Add(new Shard
            {
                transform = shardObj.transform,
                renderer = sr,
                velocity = dir * Random.Range(2.2f, 5f) * scale,
                life = Random.Range(0.22f, 0.34f),
                spin = Random.Range(-12f, 12f)
            });
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (flash != null)
        {
            float t = Mathf.Clamp01(timer / 0.14f);
            flash.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.3f, t);
            Color c = flash.color;
            c.a = 1f - t;
            flash.color = c;
        }

        for (int i = shards.Count - 1; i >= 0; i--)
        {
            Shard shard = shards[i];
            shard.life -= Time.deltaTime;
            if (shard.life <= 0f)
            {
                Destroy(shard.transform.gameObject);
                shards.RemoveAt(i);
                continue;
            }

            shard.transform.position += (Vector3)(shard.velocity * Time.deltaTime);
            shard.velocity *= 0.92f;
            shard.velocity += Vector2.down * 3f * Time.deltaTime;
            shard.transform.Rotate(0f, 0f, shard.spin * Time.deltaTime);

            Color c = shard.renderer.color;
            c.a = Mathf.Clamp01(shard.life / 0.18f);
            shard.renderer.color = c;
        }

        if (timer >= duration)
        {
            Destroy(gameObject);
        }
    }
}
