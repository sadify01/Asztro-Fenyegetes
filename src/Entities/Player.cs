namespace AsztroFenyegetes;

sealed class Player
{
    public float X;
    public float Y;
    public int Width;
    public int Height;
    public float Speed;
    public float Damage = 25;
    public float Hp = 1000;
    public float MaxHp = 1000;
    public Sprite Sprite;
    public HealthBar Health;
    Stage stage;
    SpriteCache sprites;
    Sprite bulletSprite;
    readonly Burns burns = new();
    float vx;
    float vy;

    public Player(Stage stage, Assets assets, float maxHp)
    {
        this.stage = stage;
        sprites = assets.Sprites;
        Width = stage.ShipPixels;
        Height = stage.ShipPixels;
        X = stage.Width / 2f - Width / 2f;
        Y = stage.Width / 2f;
        Speed = stage.BaseSpeed;
        MaxHp = maxHp;
        Hp = maxHp;
        Sprite = assets.Sprites.Get("player.png", Width, Height);
        bulletSprite = assets.PlayerBullet;
        Health = new HealthBar(
            stage.Width - stage.Unit * 2 - stage.Unit / 15f * 2,
            stage.Unit / 15f * 2,
            stage.Unit * 2,
            stage.Unit / 15f * 2,
            MaxHp);
    }

    public void Update(float dt, float speedScale = 1f)
    {
        float ix = 0f;
        float iy = 0f;
        if (IsKeyDown(KeyboardKey.A))
            ix -= 1f;
        if (IsKeyDown(KeyboardKey.D))
            ix += 1f;
        if (IsKeyDown(KeyboardKey.W))
            iy -= 1f;
        if (IsKeyDown(KeyboardKey.S))
            iy += 1f;

        float length = MathF.Sqrt(ix * ix + iy * iy);
        if (length > 0f)
        {
            ix /= length;
            iy /= length;
        }

        float max = Speed * speedScale;
        float follow = 1f - MathF.Exp(-dt * (length > 0f ? 16f : 22f));
        vx += (ix * max - vx) * follow;
        vy += (iy * max - vy) * follow;
        X += vx * dt;
        Y += vy * dt;

        if (X < 0)
        {
            X = 0;
            vx = MathF.Max(0f, vx);
        }
        if (X > stage.Width - Width)
        {
            X = stage.Width - Width;
            vx = MathF.Min(0f, vx);
        }
        if (Y < stage.Unit * 3)
        {
            Y = stage.Unit * 3;
            vy = MathF.Max(0f, vy);
        }
        if (Y > stage.Height - Height)
        {
            Y = stage.Height - Height;
            vy = MathF.Min(0f, vy);
        }

        Health.Hp = Hp;
        Health.Update();
        burns.Update(dt, Sprite.Mask, Width, Height);
    }

    public void Refit(Stage stage, Assets assets, float scale)
    {
        this.stage = stage;
        sprites = assets.Sprites;
        X *= scale;
        Y *= scale;
        vx *= scale;
        vy *= scale;
        Speed = stage.BaseSpeed;
        Width = stage.ShipPixels;
        Height = stage.ShipPixels;
        Sprite = assets.Sprites.Get("player.png", Width, Height);
        bulletSprite = assets.PlayerBullet;
        X = Math.Clamp(X, 0f, Math.Max(0f, stage.Width - Width));
        float top = stage.Unit * 3f;
        Y = Math.Clamp(Y, top, Math.Max(top, stage.Height - Height));
    }

    public Bullet Shoot(float speed, float damage, float drift = 0f, float xOffset = 0f, float scale = 1f)
    {
        int width = Math.Max(1, (int)MathF.Round(stage.BulletWidth * scale));
        int height = Math.Max(1, (int)MathF.Round(stage.BulletHeight * scale));
        Sprite sprite = scale >= 0.99f ? bulletSprite : sprites.Get("player-bullet.png", width, height);
        return new Bullet(
            X + (Width - width) / 2f + xOffset,
            Y - height / 2f,
            width,
            height,
            speed,
            1,
            BulletOwner.Player,
            damage,
            sprite)
        {
            Drift = drift,
        };
    }

    public float Soak(float hitX, float hitY, float damage)
    {
        float u = (hitX - X) / Math.Max(1f, Width);
        float v = (hitY - Y) / Math.Max(1f, Height);
        return burns.Apply(u, v, damage, 1, 0.3f, Sprite.Mask);
    }

    public void Draw(float time, float alpha = 1f)
    {
        int tone = (int)(Math.Clamp(alpha, 0f, 1f) * 255f);
        Sprite.Draw(X, Y, new Color(255, 255, 255, tone));
        burns.Draw(X, Y, Width, Height, alpha, time, Sprite.Mask);
    }
}
