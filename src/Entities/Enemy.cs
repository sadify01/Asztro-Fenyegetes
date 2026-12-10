namespace AsztroFenyegetes;

sealed class Enemy
{
    public float X;
    public float Y;
    public int Width;
    public int Height;
    public float Hp;
    public float MaxHp;
    public float Damage;
    public float Speed;
    public Sprite Sprite;
    public HealthBar Health;
    public double LastShotTime;
    public int PierceSeen;
    public bool Fading { get; private set; }
    public float Fade { get; private set; } = 1f;
    float fadeLeft;
    float fadeDuration;
    readonly string image;
    Sprite bulletSprite;
    int bulletWidth;
    int bulletHeight;
    float bulletSpeed;
    readonly float shotCooldown;
    readonly Burns burns = new();
    readonly Frost frost = new();
    float pace = 1f;
    float slowTarget = 1f;
    float slowLeft;
    float spreadSpeed;
    float shotLeft;

    Enemy(float x, float y, int width, int height, float damage, float maxHp, float speed, float unit, string image, Sprite sprite, Sprite bulletSprite, int bulletWidth, int bulletHeight, float bulletSpeed, float shotCooldown)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Hp = maxHp;
        MaxHp = maxHp;
        Damage = damage;
        Speed = speed;
        this.image = image;
        Sprite = sprite;
        this.bulletSprite = bulletSprite;
        this.bulletWidth = bulletWidth;
        this.bulletHeight = bulletHeight;
        this.bulletSpeed = bulletSpeed;
        this.shotCooldown = shotCooldown;
        Health = new HealthBar(x, y, width, unit / 15f, maxHp);
    }

    public static Enemy Create(float x, float y, float width, float height, float damage, float maxHp, Stage stage, Assets assets, string image, float speedScale = 1f, float shotCooldown = 2f, float bulletSpeedScale = 1f)
    {
        int pixelWidth = Stage.Pixels(width);
        int pixelHeight = Stage.Pixels(height);
        return new Enemy(
            x,
            y,
            pixelWidth,
            pixelHeight,
            damage,
            maxHp,
            stage.EnemySpeed * speedScale,
            stage.Unit,
            image,
            assets.Sprites.Get(image, pixelWidth, pixelHeight),
            assets.EnemyBullet,
            stage.BulletWidth,
            stage.BulletHeight,
            stage.BulletSpeed * bulletSpeedScale,
            shotCooldown);
    }

    public void Refit(Stage stage, Assets assets, float scale)
    {
        X *= scale;
        Y *= scale;
        Speed *= scale;
        bulletSpeed *= scale;
        Width = Math.Max(1, (int)MathF.Round(Width * scale));
        Height = Math.Max(1, (int)MathF.Round(Height * scale));
        Sprite = assets.Sprites.Get(image, Width, Height);
        bulletSprite = assets.EnemyBullet;
        bulletWidth = stage.BulletWidth;
        bulletHeight = stage.BulletHeight;
        Health.Width = Width;
        Health.Height = stage.Unit / 15f;
        Health.X = X;
        Health.Y = Y - 5f;
    }

    public void Release() => frost.Release();

    public float IceAt(float u, float v) => frost.IceAt(u, v);

    float FrozenPace() => 1f - (1f - slowTarget) * frost.Cover;

    public void ApplySlow(float targetPace, float seconds, float hitX, float hitY, float pixelsPerSecond)
    {
        if (seconds <= 0f || Fading)
            return;

        slowTarget = Math.Clamp(targetPace, 0f, 1f);
        slowLeft = seconds;
        spreadSpeed = pixelsPerSecond;
        float u = (hitX - X) / Math.Max(1f, Width);
        float v = (hitY - Y) / Math.Max(1f, Height);
        frost.Seed(u, v, Sprite.Mask, !frost.Alive);
        burns.Quench();
        pace = FrozenPace();
    }

    public void Sear(float hitX, float hitY, float dt, float reach)
    {
        float u = Math.Clamp((hitX - X) / Math.Max(1f, Width), 0f, 1f);
        float v = Math.Clamp((hitY - Y) / Math.Max(1f, Height), 0f, 1f);
        frost.Scorch(dt, u, v, reach, X, Y, Width, Height, Sprite.Mask, 1f - slowTarget);
        burns.Ignite(u, v, Sprite.Mask, dt * 1.7f, MathF.Max(Width, Height));
        pace = FrozenPace();
    }

    public void Update(float dt)
    {
        if (slowLeft > 0f)
            slowLeft = MathF.Max(0f, slowLeft - dt);

        bool freezing = slowLeft > 0f;
        frost.Update(dt, freezing, X, Y, Width, Height, spreadSpeed, Sprite.Mask);
        if (frost.Cover > 0.02f)
            burns.Quench(frost.IceAt);
        burns.Update(dt, Sprite.Mask, Width, Height);
        if (!freezing && frost.Cover <= 0.001f)
            slowTarget = 1f;

        pace = FrozenPace();
        if (shotLeft > 0f)
            shotLeft = MathF.Max(0f, shotLeft - dt * pace);
        Y += Speed * pace * dt;
        Health.X = X;
        Health.Y = Y - Height * 0.08f;
        Health.Hp = Hp;
        Health.Update();
    }

    public void BeginFade(float seconds)
    {
        Fading = true;
        fadeDuration = MathF.Max(0.05f, seconds);
        fadeLeft = fadeDuration;
        Fade = 1f;
        Hp = 0;
    }

    public void TickFade(float dt)
    {
        fadeLeft -= dt;
        Fade = fadeDuration <= 0f ? 0f : Math.Clamp(fadeLeft / fadeDuration, 0f, 1f);
    }

    public Bullet? Shoot(double now, bool canShoot)
    {
        if (Fading || !canShoot || pace <= 0.02f || shotLeft > 0f)
            return null;

        LastShotTime = now;
        shotLeft = shotCooldown;
        return new Bullet(
            X + (Width - bulletWidth) / 2f,
            Y + Height - bulletHeight / 2f,
            bulletWidth,
            bulletHeight,
            bulletSpeed,
            -1,
            BulletOwner.Enemy,
            Damage,
            bulletSprite);
    }

    public float Soak(float hitX, float hitY, float damage, int hitsToLight)
    {
        float u = (hitX - X) / Math.Max(1f, Width);
        float v = (hitY - Y) / Math.Max(1f, Height);
        float radius = hitsToLight <= 1 ? 0.32f : 0.15f;
        return burns.Apply(u, v, damage, hitsToLight, radius, Sprite.Mask);
    }

    public void Draw(float time, float alpha = 1f)
    {
        int tone = (int)(Math.Clamp(alpha, 0f, 1f) * 255f);
        Sprite.Draw(X, Y, new Color(255, 255, 255, tone));
        frost.Draw(X, Y, Width, Height, alpha, Sprite.Mask);
        burns.Draw(X, Y, Width, Height, alpha, time, Sprite.Mask);
        if (!Fading && Hp != MaxHp)
            Health.Draw();
    }
}
