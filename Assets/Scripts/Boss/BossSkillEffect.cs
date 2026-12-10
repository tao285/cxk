using UnityEngine;

/// <summary>
/// Boss 技能特效：直接读取 Resources/BossSkills 下的序列帧图，在运行时切帧播放。
/// 伤害统一限制在 1~3，且每个特效只命中玩家一次。
/// Meteor 为陨石技能：下落阶段不造成伤害，落地后生成大范围爆炸，只有爆炸瞬间命中才扣血。
/// </summary>
public class BossSkillEffect : MonoBehaviour
{
    public enum SkillKind
    {
        Projectile, // 追踪飞行：火球
        Wave,       // 直线推进：火浪
        Burst,      // 原地爆发：火焰能量聚集（只在爆炸帧判定一次）
        Meteor      // 陨石：先下落，落地后生成 Burst
    }

    [Header("序列帧")]
    public string resourceName;
    public int columns = 6;
    public int rows = 7;
    public int frameCount = 42;
    public float fps = 24f;
    public float pixelsPerUnit = 128f;
    public bool destroyWhenFinished = true;
    public float effectScale = 1f;

    [Header("行为")]
    public SkillKind kind;
    public int damage = 1;
    public Vector2 direction;
    public float speed;
    public bool homing;
    public float hitRadius = 0.5f;
    public int hitFrame;

    [Header("陨石")]
    public Vector2 meteorTarget;
    public float meteorSpeed = 6f;

    private SpriteRenderer sr;
    private Sprite[] frames;
    private int frameIndex;
    private float frameTimer;
    private bool hasHit;
    private bool explosionChecked;
    private float meteorElapsed;
    private float trailTimer;

    private static Sprite meteorCircleSprite;
    private static Sprite glowSprite;
    private static Sprite ringSprite;
    private Sprite meteorSprite;
    private SpriteRenderer glowRenderer;
    private float glowBaseAlpha;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
        }
        sr.sortingLayerName = "Objects";
        sr.sortingOrder = 20;
    }

    private void Start()
    {
        transform.localScale = Vector3.one * Mathf.Max(0.1f, effectScale);

        if (kind == SkillKind.Meteor)
        {
            meteorSprite = GetMeteorCircleSprite();
            sr.sprite = meteorSprite;
            sr.color = new Color(1f, 0.45f, 0.05f, 1f);
            sr.sortingOrder = 21;
        }
        else
        {
            LoadFrames();
        }

        if (kind == SkillKind.Projectile || kind == SkillKind.Wave)
        {
            SetupGlow();
        }

        if (kind == SkillKind.Projectile && PlayerLogic.Instance != null)
        {
            direction = ((Vector2)PlayerLogic.Instance.transform.position - (Vector2)transform.position).normalized;
        }
    }

    //给火球/火浪加一层柔和光晕，让技能更华丽
    private void SetupGlow()
    {
        GameObject glow = new GameObject("SkillGlow");
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = Vector3.zero;
        glow.transform.localScale = kind == SkillKind.Wave
            ? new Vector3(2.6f, 1.6f, 1f)
            : Vector3.one * 2f;

        SpriteRenderer gr = glow.AddComponent<SpriteRenderer>();
        gr.sprite = GetGlowSprite();
        glowBaseAlpha = kind == SkillKind.Wave ? 0.28f : 0.4f;
        gr.color = kind == SkillKind.Wave
            ? new Color(1f, 0.3f, 0.05f, glowBaseAlpha)
            : new Color(1f, 0.6f, 0.1f, glowBaseAlpha);
        gr.sortingLayerName = "Objects";
        gr.sortingOrder = 19;
        glowRenderer = gr;
    }

    private void LoadFrames()
    {
        Texture2D texture = Resources.Load<Texture2D>("BossSkills/" + resourceName);
        if (texture == null)
        {
            Debug.LogError("找不到 Boss 技能序列帧：Resources/BossSkills/" + resourceName);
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

        sr.sprite = frames[0];
    }

    private void Update()
    {
        if (kind == SkillKind.Meteor)
        {
            UpdateMeteor();
            return;
        }

        if (frames == null || frames.Length == 0)
        {
            return;
        }

        frameTimer += Time.deltaTime;
        float interval = 1f / Mathf.Max(1f, fps);
        while (frameTimer >= interval)
        {
            frameTimer -= interval;
            frameIndex++;
            if (frameIndex >= frames.Length)
            {
                if (destroyWhenFinished)
                {
                    Destroy(gameObject);
                }
                else
                {
                    frameIndex = frames.Length - 1;
                }
                return;
            }
            sr.sprite = frames[frameIndex];
        }

        if (kind == SkillKind.Projectile && homing && PlayerLogic.Instance != null)
        {
            direction = ((Vector2)PlayerLogic.Instance.transform.position - (Vector2)transform.position).normalized;
        }

        if (kind != SkillKind.Burst)
        {
            transform.position += (Vector3)(direction.normalized * speed * Time.deltaTime);
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
        else
        {
            //能量聚集越到后面范围越大，配合更大的 explosionScale 覆盖更大面积
            float growth = effectScale * (1f + 0.6f * (frameIndex / (float)frames.Length));
            transform.localScale = Vector3.one * growth;
        }

        if (kind == SkillKind.Projectile || kind == SkillKind.Wave)
        {
            UpdateFlashyVisuals();
        }

        if (kind == SkillKind.Burst)
        {
            //爆发类只在爆炸帧判定一次：玩家不在爆炸瞬间范围内就不会受伤
            if (frameIndex >= hitFrame && !explosionChecked)
            {
                explosionChecked = true;
                //爆炸瞬间迸发粒子和冲击波，和伤害判定同一帧
                EmitExplosionParticles(transform.position, hitRadius);
                SpawnShockwave(transform.position, hitRadius);
                TryHitPlayer();
            }
        }
        else if (frameIndex >= hitFrame)
        {
            TryHitPlayer();
        }
    }

    private void UpdateMeteor()
    {
        meteorElapsed += Time.deltaTime;

        Vector2 toTarget = meteorTarget - (Vector2)transform.position;
        float dist = toTarget.magnitude;
        if (dist > 0.05f)
        {
            float currentSpeed = meteorSpeed + meteorElapsed * 12f;
            Vector2 step = toTarget.normalized * Mathf.Min(dist, currentSpeed * Time.deltaTime);
            transform.position += (Vector3)step;

            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f)
            {
                SpawnTrail();
                EmitMeteorSparks();
                trailTimer = 0.045f;
            }
        }

        //陨石下落阶段不判定伤害；只有落地生成的爆炸才会造成伤害
        if (Vector2.Distance(transform.position, meteorTarget) <= 0.2f || meteorElapsed >= 2f)
        {
            Impact();
        }
    }

    //火球/火浪：脉动缩放 + 光晕呼吸 + 拖尾/残影，让特效更华丽
    private void UpdateFlashyVisuals()
    {
        float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 12f);
        transform.localScale = Vector3.one * (effectScale * pulse);

        if (glowRenderer != null)
        {
            Color c = glowRenderer.color;
            c.a = glowBaseAlpha * (0.75f + 0.25f * Mathf.Sin(Time.time * 10f));
            glowRenderer.color = c;
        }

        trailTimer -= Time.deltaTime;
        if (trailTimer > 0f)
        {
            return;
        }

        Sprite circle = GetMeteorCircleSprite();
        if (kind == SkillKind.Projectile)
        {
            //火球：金色火星拖尾
            SpawnSkillTrail(circle, new Color(1f, 0.65f, 0.1f, 0.85f),
                0.5f * effectScale, 0.28f, false, Vector2.zero);
            EmitFireballParticles();
            trailTimer = 0.035f;
        }
        else
        {
            //火浪：半透明残影 + 上下两道火星
            if (sr.sprite != null)
            {
                SpawnSkillTrail(sr.sprite, new Color(1f, 0.45f, 0.1f, 0.4f),
                    effectScale * 0.92f, 0.18f, true, Vector2.zero);
            }
            SpawnSkillTrail(circle, new Color(1f, 0.35f, 0.05f, 0.8f),
                0.3f * effectScale, 0.3f, false, new Vector2(0f, 0.4f * effectScale));
            SpawnSkillTrail(circle, new Color(1f, 0.35f, 0.05f, 0.8f),
                0.3f * effectScale, 0.3f, false, new Vector2(0f, -0.4f * effectScale));
            EmitWaveParticles();
            trailTimer = 0.07f;
        }
    }

    //火球：向四周溅射金色火星粒子
    private void EmitFireballParticles()
    {
        for (int i = 0; i < 3; i++)
        {
            Vector2 dir = Random.insideUnitCircle;
            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = Vector2.up;
            }
            dir.Normalize();
            float speed = Random.Range(1.5f, 4f) * Mathf.Max(0.8f, effectScale * 0.5f);
            Color color = Color.Lerp(
                new Color(1f, 0.9f, 0.3f, 0.95f),
                new Color(1f, 0.3f, 0.05f, 0.7f),
                Random.value);
            Vector3 pos = transform.position + (Vector3)(Random.insideUnitCircle * 0.15f * effectScale);
            SpawnParticle(pos, dir * speed, color,
                0.18f * effectScale, 0.02f, Random.Range(0.25f, 0.5f), 2f, Random.Range(-180f, 180f));
        }
    }

    //火浪：沿推进方向喷射火花粒子
    private void EmitWaveParticles()
    {
        Vector2 forward = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        Vector2 side = new Vector2(-forward.y, forward.x);
        for (int i = 0; i < 6; i++)
        {
            float offset = Random.Range(-0.45f, 0.45f) * effectScale;
            Vector3 pos = transform.position + (Vector3)(side * offset);
            Vector2 vel = forward * Random.Range(2f, 5f) + side * Random.Range(-1.5f, 1.5f);
            Color color = Color.Lerp(
                new Color(1f, 0.95f, 0.4f, 0.95f),
                new Color(1f, 0.25f, 0.03f, 0.75f),
                Random.value);
            SpawnParticle(pos, vel, color,
                0.22f * effectScale, 0.02f, Random.Range(0.3f, 0.55f), 3f, Random.Range(-240f, 240f));
        }
    }

    //陨石下落：向上翻涌的火星
    private void EmitMeteorSparks()
    {
        for (int i = 0; i < 5; i++)
        {
            Vector2 dir = Random.insideUnitCircle;
            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = Vector2.up;
            }
            dir.Normalize();
            dir.y = Mathf.Abs(dir.y) * 0.6f + 0.3f;
            float speed = Random.Range(2f, 4.5f);
            Color color = Color.Lerp(
                new Color(1f, 0.9f, 0.25f, 0.95f),
                new Color(1f, 0.25f, 0.04f, 0.8f),
                Random.value);
            SpawnParticle(transform.position, dir.normalized * speed, color,
                0.25f * effectScale, 0.02f, Random.Range(0.35f, 0.6f), 6f, Random.Range(-200f, 200f));
        }
    }

    //爆炸：大量放射状粒子
    private void EmitExplosionParticles(Vector3 center, float radius)
    {
        int count = 42;
        float particleScale = Mathf.Max(0.18f, radius * 0.14f);
        for (int i = 0; i < count; i++)
        {
            float angle = i / (float)count * Mathf.PI * 2f + Random.Range(-0.12f, 0.12f);
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float speed = Random.Range(2.5f, 7.5f) * Mathf.Max(0.8f, radius / 3f);
            Color color = Color.Lerp(
                new Color(1f, 1f, 0.55f, 0.95f),
                new Color(1f, 0.2f, 0.03f, 0.8f),
                Random.value);
            Vector3 pos = center + (Vector3)(dir * Random.Range(0f, 0.4f));
            SpawnParticle(pos, dir * speed, color,
                particleScale, particleScale * 0.05f, Random.Range(0.45f, 0.9f),
                Random.Range(1f, 4f), Random.Range(-360f, 360f));
        }
    }

    private void SpawnParticle(Vector3 pos, Vector2 velocity, Color color,
        float startScale, float endScale, float lifetime, float gravity, float rotationSpeed)
    {
        GameObject obj = new GameObject("BossSkillParticle");
        obj.transform.position = pos;
        obj.transform.localScale = Vector3.one * Mathf.Max(0.02f, startScale);

        SpriteRenderer psr = obj.AddComponent<SpriteRenderer>();
        psr.sprite = GetMeteorCircleSprite();
        psr.color = color;
        psr.sortingLayerName = "Objects";
        psr.sortingOrder = 22;

        BossParticle particle = obj.AddComponent<BossParticle>();
        particle.velocity = velocity;
        particle.gravity = gravity;
        particle.lifetime = lifetime;
        particle.rotationSpeed = rotationSpeed;
        particle.endScale = Mathf.Max(0.01f, endScale);
    }

    //扩散的冲击波圆环
    private void SpawnShockwave(Vector3 center, float radius)
    {
        GameObject ring = new GameObject("BossSkillShockwave");
        ring.transform.position = center;
        ring.transform.localScale = Vector3.one * Mathf.Max(0.2f, radius * 0.4f);

        SpriteRenderer rsr = ring.AddComponent<SpriteRenderer>();
        rsr.sprite = GetRingSprite();
        rsr.color = new Color(1f, 0.75f, 0.2f, 0.9f);
        rsr.sortingLayerName = "Objects";
        rsr.sortingOrder = 21;

        BossShockwave shockwave = ring.AddComponent<BossShockwave>();
        shockwave.lifetime = 0.45f;
        shockwave.endScale = radius * 2.4f;
    }

    private void SpawnSkillTrail(Sprite sprite, Color color, float scale, float lifetime,
        bool copyRotation, Vector2 offset)
    {
        if (sprite == null)
        {
            return;
        }

        GameObject trail = new GameObject("BossSkillTrail");
        trail.transform.position = transform.position + (Vector3)offset;
        if (copyRotation)
        {
            trail.transform.rotation = transform.rotation;
        }
        trail.transform.localScale = Vector3.one * Mathf.Max(0.05f, scale);

        SpriteRenderer tsr = trail.AddComponent<SpriteRenderer>();
        tsr.sprite = sprite;
        tsr.color = color;
        tsr.sortingLayerName = "Objects";
        tsr.sortingOrder = 19;

        MeteorTrail mt = trail.AddComponent<MeteorTrail>();
        mt.lifetime = lifetime;
    }

    private void SpawnTrail()
    {
        if (meteorSprite == null)
        {
            return;
        }

        GameObject trail = new GameObject("BossMeteorTrail");
        trail.transform.position = transform.position;
        trail.transform.localScale = Vector3.one * (0.55f * Mathf.Max(0.1f, effectScale));

        SpriteRenderer tsr = trail.AddComponent<SpriteRenderer>();
        tsr.sprite = meteorSprite;
        tsr.color = new Color(1f, 0.35f, 0.05f, 0.75f);
        tsr.sortingLayerName = "Objects";
        tsr.sortingOrder = 19;

        MeteorTrail mt = trail.AddComponent<MeteorTrail>();
        mt.lifetime = 0.35f;
    }

    private void Impact()
    {
        Vector3 impactPos = transform.position;

        //落地瞬间先来一波小火花和冲击环；真正伤害仍由后续 Burst 爆炸帧判定
        EmitExplosionParticles(impactPos, Mathf.Max(1f, hitRadius * 0.35f));
        SpawnShockwave(impactPos, Mathf.Max(1f, hitRadius * 0.4f));

        //落地生成大范围火焰爆发：面积比原来更大，伤害 3，只有爆炸瞬间命中才扣血
        BossSkillEffect.Spawn(
            "FlameGather", impactPos, SkillKind.Burst,
            6, 10, 60, 30f, damage, Vector2.zero, 0f,
            hitRadius, hitFrame, false, 4.6f);

        Destroy(gameObject);
    }

    private void TryHitPlayer()
    {
        if (hasHit || PlayerLogic.Instance == null || PlayerHealthManager.Instance == null)
        {
            return;
        }

        float distance = Vector2.Distance(PlayerLogic.Instance.transform.position, transform.position);
        if (distance > hitRadius)
        {
            return;
        }

        hasHit = true;
        PlayerHealthManager.Instance.TakeDamage(Mathf.Clamp(damage, 1, 3));
        if (kind != SkillKind.Burst)
        {
            Destroy(gameObject);
        }
    }

    private static Sprite GetMeteorCircleSprite()
    {
        if (meteorCircleSprite != null)
        {
            return meteorCircleSprite;
        }

        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Point;

        meteorCircleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return meteorCircleSprite;
    }

    private static Sprite GetGlowSprite()
    {
        if (glowSprite != null)
        {
            return glowSprite;
        }

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 2f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;

        glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return glowSprite;
    }

    private static Sprite GetRingSprite()
    {
        if (ringSprite != null)
        {
            return ringSprite;
        }

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float band = 1f - Mathf.Abs(d - 0.78f) / 0.16f;
                float alpha = Mathf.Clamp01(band);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;

        ringSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return ringSprite;
    }

    /// <summary>
    /// 生成一个技能特效实例。返回值可用于外部跟踪，通常不需要保存。
    /// </summary>
    public static BossSkillEffect Spawn(
        string resourceName,
        Vector3 position,
        SkillKind kind,
        int columns,
        int rows,
        int frameCount,
        float fps,
        int damage,
        Vector2 direction,
        float speed,
        float hitRadius,
        int hitFrame,
        bool homing = false,
        float effectScale = 1f,
        Vector2 meteorTarget = default(Vector2))
    {
        GameObject effectObject = new GameObject("BossSkill_" + resourceName);
        effectObject.transform.position = position;

        BossSkillEffect effect = effectObject.AddComponent<BossSkillEffect>();
        effect.resourceName = resourceName;
        effect.kind = kind;
        effect.columns = columns;
        effect.rows = rows;
        effect.frameCount = frameCount;
        effect.fps = fps;
        effect.damage = Mathf.Clamp(damage, 1, 3);
        effect.direction = direction;
        effect.speed = speed;
        effect.hitRadius = hitRadius;
        effect.hitFrame = Mathf.Clamp(hitFrame, 0, frameCount - 1);
        effect.homing = homing;
        effect.effectScale = Mathf.Max(0.1f, effectScale);
        effect.meteorTarget = meteorTarget;
        return effect;
    }
}

/// <summary>
/// 陨石拖尾：短暂淡出并缩小后销毁。
/// </summary>
public class MeteorTrail : MonoBehaviour
{
    public float lifetime = 0.35f;

    private float timer;
    private SpriteRenderer sr;
    private Color startColor;
    private Vector3 startScale;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            startColor = sr.color;
        }
        startScale = transform.localScale;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, lifetime));

        if (sr != null)
        {
            Color c = startColor;
            c.a = startColor.a * (1f - t);
            sr.color = c;
        }
        transform.localScale = startScale * (1f - 0.6f * t);

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}

/// <summary>
/// 通用技能粒子：带速度、重力、旋转、淡出和缩放。
/// </summary>
public class BossParticle : MonoBehaviour
{
    public Vector2 velocity;
    public float gravity;
    public float lifetime = 0.5f;
    public float rotationSpeed;
    public float endScale = 0.05f;

    private float timer;
    private SpriteRenderer sr;
    private Color startColor;
    private float startScale;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            startColor = sr.color;
        }
        startScale = Mathf.Max(0.01f, transform.localScale.x);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, lifetime));

        velocity.y -= gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);

        if (sr != null)
        {
            Color c = startColor;
            c.a = startColor.a * (1f - t);
            sr.color = c;
        }
        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}

/// <summary>
/// 冲击波圆环：快速向外扩散并淡出。
/// </summary>
public class BossShockwave : MonoBehaviour
{
    public float lifetime = 0.45f;
    public float endScale = 4f;

    private float timer;
    private SpriteRenderer sr;
    private Color startColor;
    private float startScale;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            startColor = sr.color;
        }
        startScale = Mathf.Max(0.01f, transform.localScale.x);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, lifetime));
        float eased = Mathf.SmoothStep(0f, 1f, t);

        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, eased);
        if (sr != null)
        {
            Color c = startColor;
            c.a = startColor.a * (1f - t);
            sr.color = c;
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
