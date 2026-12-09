namespace AsztroFenyegetes;

sealed class Rocket
{
    public float X;
    public float Y;
    public float Speed;
    public float Turn;
    public float Damage;
    public float Skill;
    public int Width;
    public int Height;
    public int LaunchSlot = -1;
    public Mask Silhouette = null!;
    float angle = -MathF.PI / 2f;

    public static Rocket Launch(Player player, Stage stage, Assets assets, Loadout loadout)
    {
        Clip clip = assets.RocketAnim;
        float longest = stage.ShipPixels * 0.28f;
        float scale = longest / Math.Max(clip.FrameWidth, clip.FrameHeight);
        return new Rocket
        {
            X = player.X + player.Width / 2f,
            Y = player.Y - 2f,
            Speed = stage.BulletSpeed * 0.85f * loadout.RocketSpeedScale,
            Turn = loadout.TurnRate,
            Damage = loadout.RocketDamageAmount,
            Skill = loadout.Accuracy / (float)Loadout.Max,
            Width = Math.Max(1, (int)(clip.FrameWidth * scale)),
            Height = Math.Max(1, (int)(clip.FrameHeight * scale)),
            Silhouette = clip.FrameMask.Fit(Math.Max(1, (int)(clip.FrameWidth * scale)), Math.Max(1, (int)(clip.FrameHeight * scale))),
        };
    }

    public void Refit(Stage stage, Assets assets, float scale)
    {
        X *= scale;
        Y *= scale;
        Speed *= scale;
        Clip clip = assets.RocketAnim;
        float longest = stage.ShipPixels * 0.28f;
        float fit = longest / Math.Max(clip.FrameWidth, clip.FrameHeight);
        Width = Math.Max(1, (int)(clip.FrameWidth * fit));
        Height = Math.Max(1, (int)(clip.FrameHeight * fit));
        Silhouette = clip.FrameMask.Fit(Width, Height);
    }

    public void Fly(float dt, List<Enemy> enemies, Stage stage)
    {
        Enemy? target = Pick(enemies, stage);
        float desired = angle;
        if (target != null)
        {
            float dx = target.X + target.Width / 2f - X;
            float dy = target.Y + target.Height / 2f - Y;
            desired = MathF.Atan2(dy, dx) + Avoid(enemies, target);
        }

        float delta = Wrap(desired - angle);
        float step = Turn * dt;
        if (delta > step)
            delta = step;
        else if (delta < -step)
            delta = -step;

        angle += delta;
        X += MathF.Cos(angle) * Speed * dt;
        Y += MathF.Sin(angle) * Speed * dt;
    }

    public bool Offscreen(Stage stage)
    {
        float padX = Width * 0.5f;
        float padY = Height * 0.5f;
        return X + padX < 0f || X - padX > stage.Width || Y + padY < 0f || Y - padY > stage.Height;
    }

    public Enemy? Hit(List<Enemy> enemies)
    {
        float rot = angle + MathF.PI / 4f;
        float cos = MathF.Cos(rot);
        float sin = MathF.Sin(rot);
        float reach = MathF.Max(Width, Height);
        foreach (Enemy enemy in enemies)
        {
            if (enemy.Fading)
                continue;
            if (X + reach < enemy.X || X - reach > enemy.X + enemy.Width || Y + reach < enemy.Y || Y - reach > enemy.Y + enemy.Height)
                continue;
            if (Touches(enemy, cos, sin))
                return enemy;
        }

        return null;
    }

    bool Touches(Enemy enemy, float cos, float sin)
    {
        Mask mask = Silhouette;
        float originX = mask.Width / 2f;
        float originY = mask.Height / 2f;
        for (int y = 0; y < mask.Height; y++)
        {
            for (int x = 0; x < mask.Width; x++)
            {
                if (!mask.Solid(x, y))
                    continue;

                float lx = x + 0.5f - originX;
                float ly = y + 0.5f - originY;
                float wx = X + lx * cos - ly * sin;
                float wy = Y + lx * sin + ly * cos;
                int ex = (int)MathF.Round(wx - enemy.X);
                int ey = (int)MathF.Round(wy - enemy.Y);
                if (enemy.Sprite.Mask.Solid(ex, ey))
                    return true;
            }
        }

        return false;
    }

    public void Draw(Clip clip, float time)
    {
        float degrees = (angle + MathF.PI / 4f) * (180f / MathF.PI);
        clip.Draw(X, Y, Width, Height, time, degrees, 255);
    }

    Enemy? Pick(List<Enemy> enemies, Stage stage)
    {
        Enemy? best = null;
        float bestHp = float.MinValue;
        float bestDist = float.MaxValue;
        foreach (Enemy enemy in enemies)
        {
            if (enemy.Fading || enemy.Y + enemy.Height <= 0f || enemy.Y >= stage.Height)
                continue;

            float dx = enemy.X + enemy.Width / 2f - X;
            float dy = enemy.Y + enemy.Height / 2f - Y;
            float dist = dx * dx + dy * dy;
            if (enemy.Hp > bestHp + 0.5f || (MathF.Abs(enemy.Hp - bestHp) <= 0.5f && dist < bestDist))
            {
                best = enemy;
                bestHp = enemy.Hp;
                bestDist = dist;
            }
        }

        return best;
    }

    float Avoid(List<Enemy> enemies, Enemy target)
    {
        if (Skill <= 0.01f)
            return 0f;

        float bias = 0f;
        float hx = MathF.Cos(angle);
        float hy = MathF.Sin(angle);
        foreach (Enemy enemy in enemies)
        {
            if (enemy == target || enemy.Fading)
                continue;

            float dx = enemy.X + enemy.Width / 2f - X;
            float dy = enemy.Y + enemy.Height / 2f - Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            float danger = (enemy.Width + Width) * 0.65f;
            float reach = danger * 2.5f;
            if (dist < 1f || dist > reach)
                continue;

            float ahead = (dx * hx + dy * hy) / dist;
            if (ahead < 0.2f)
                continue;

            float side = hx * dy - hy * dx;
            bias -= MathF.Sign(side) * (1f - dist / reach) * Skill * 1.6f;
        }

        return Math.Clamp(bias, -1.15f, 1.15f);
    }

    static float Wrap(float value)
    {
        while (value > MathF.PI)
            value -= MathF.Tau;
        while (value < -MathF.PI)
            value += MathF.Tau;
        return value;
    }
}
