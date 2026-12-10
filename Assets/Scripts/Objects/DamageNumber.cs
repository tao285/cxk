using UnityEngine;

/// <summary>
/// 伤害飘字：在世界坐标生成一段向上飘并淡出的伤害数字。
/// 颜色随武器品质变化（白/绿/蓝/金/红），红色巨额伤害字号更大。
/// 用 TextMesh 实现，不依赖场景 Canvas。
/// </summary>
public class DamageNumber : MonoBehaviour
{
    private TextMesh textMesh;
    private float life;
    private float duration = 0.9f;
    private Vector3 drift;
    private Color baseColor;
    private static Font cachedFont;
    private static bool fontTried;
    private static Font cachedCjkFont;
    private static bool cjkFontTried;

    public static void Spawn(Vector3 position, int damage, int quality)
    {
        SpawnText(position, damage.ToString(), Gun.QualityColor(quality), quality >= 4 ? 90 : 64, quality >= 4 ? 0.10f : 0.07f);
    }

    //任意文字飘字：商店护盾道具触发免伤时显示「闪避!」
    public static void SpawnText(Vector3 position, string text, Color color, int fontSize = 48, float charSize = 0.06f)
    {
        GameObject go = new GameObject("DamageNumber_" + text);
        go.transform.position = position;

        DamageNumber dn = go.AddComponent<DamageNumber>();
        dn.InitText(text, color, fontSize, charSize);
    }

    private void InitText(string text, Color color, int fontSize, float charSize)
    {
        textMesh = gameObject.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.fontSize = fontSize;

        Font font = PickFont(text);
        if (font != null)
        {
            textMesh.font = font;
            //用字体材质，保证字形正确渲染
            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = font.material;
            }
        }

        baseColor = color;
        textMesh.color = baseColor;

        textMesh.characterSize = charSize;

        //渲染层级：放在最上层，确保数字可见
        MeshRenderer renderer = GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sortingLayerName = "Objects";
            renderer.sortingOrder = 100;
        }

        life = duration;
        drift = new Vector3(Random.Range(-0.25f, 0.25f), 1.4f, 0f);
    }

    private static Font GetFont()
    {
        if (!fontTried)
        {
            fontTried = true;
            cachedFont = Resources.Load<Font>("Font/ThaleahFat");
        }
        return cachedFont;
    }

    //含汉字时切到导入的黑体，否则像素字体里没有字形会显示成空白
    private static Font PickFont(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c >= '\u4e00' && c <= '\u9fff')
            {
                if (!cjkFontTried)
                {
                    cjkFontTried = true;
                    cachedCjkFont = Resources.Load<Font>("Font/ChineseSimHei");
                }
                if (cachedCjkFont != null)
                {
                    return cachedCjkFont;
                }
                break;
            }
        }
        return GetFont();
    }

    private void Update()
    {
        life -= Time.deltaTime;
        transform.position += drift * Time.deltaTime;

        if (textMesh != null)
        {
            float t = Mathf.Clamp01(life / duration);
            Color c = baseColor;
            c.a = t;
            textMesh.color = c;
        }

        if (life <= 0f)
        {
            Destroy(gameObject);
        }
    }
}
