namespace AsztroFenyegetes;

sealed class Background
{
    readonly Star[] far;
    readonly Star[] mid;
    readonly Star[] near;
    int width;
    int height;
    float time;

    public Background(Stage stage)
    {
        width = stage.Width;
        height = stage.Height;
        float pixel = width / 1920f;
        far = Field(210, 0.9f * pixel, 1.3f * pixel, 150, 0.35f);
        mid = Field(102, 1.3f * pixel, 1.9f * pixel, 200, 0.7f);
        near = Field(42, 1.8f * pixel, 2.6f * pixel, 235, 1f);
    }

    public void Refit(Stage stage)
    {
        float sx = width <= 0 ? 1f : stage.Width / (float)width;
        float sy = height <= 0 ? 1f : stage.Height / (float)height;
        width = stage.Width;
        height = stage.Height;
        Scale(far, sx, sy);
        Scale(mid, sx, sy);
        Scale(near, sx, sy);
    }

    public void Update(float baseSpeed, float dt)
    {
        time += dt;
        Drift(far, baseSpeed * 0.022f, dt);
        Drift(mid, baseSpeed * 0.055f, dt);
        Drift(near, baseSpeed * 0.12f, dt);
    }

    public void Draw(Color? tint = null)
    {
        int pad = Math.Max(width, height) * 3;
        if (tint is Color color)
            DrawRectangle(-pad, -pad, width + pad * 2, height + pad * 2, color);
        else
            DrawRectangle(-pad, -pad, width + pad * 2, height + pad * 2, new Color(0, 0, 0, 255));
        DrawLayer(far, glow: false);
        DrawLayer(mid, glow: false);
        DrawLayer(near, glow: true);
    }

    Star[] Field(int count, float minSize, float maxSize, int alpha, float warmth)
    {
        var stars = new Star[count];
        for (int i = 0; i < count; i++)
        {
            float tint = Random.Shared.NextSingle();
            byte r = 210;
            byte g = 218;
            byte b = 232;
            if (tint > 0.82f)
            {
                r = 186;
                g = 206;
                b = 255;
            }
            else if (tint < warmth * 0.12f)
            {
                r = 255;
                g = 228;
                b = 196;
            }

            stars[i] = new Star
            {
                X = Random.Shared.NextSingle() * width,
                Y = Random.Shared.NextSingle() * height,
                Size = minSize + Random.Shared.NextSingle() * (maxSize - minSize),
                Alpha = (byte)(alpha - Random.Shared.Next(0, 46)),
                R = r,
                G = g,
                B = b,
                Phase = Random.Shared.NextSingle() * MathF.Tau,
                Speed = 0.62f + Random.Shared.NextSingle() * 0.76f,
            };
        }

        return stars;
    }

    static void Scale(Star[] stars, float sx, float sy)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            Star star = stars[i];
            star.X *= sx;
            star.Y *= sy;
            star.Size *= sx;
            stars[i] = star;
        }
    }

    void Drift(Star[] stars, float speed, float dt)
    {
        float step = speed * dt;
        for (int i = 0; i < stars.Length; i++)
        {
            Star star = stars[i];
            star.Y += step * star.Speed;
            if (star.Y > height + 6f)
            {
                star.Y = -6f;
                star.X = Random.Shared.NextSingle() * width;
            }

            stars[i] = star;
        }
    }

    void DrawLayer(Star[] stars, bool glow)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            Star star = stars[i];
            float pulse = 0.84f + 0.16f * MathF.Sin(time * (glow ? 1.5f : 0.62f) + star.Phase);
            int alpha = (int)(star.Alpha * pulse);
            if (glow)
            {
                DrawCircleV(new Vector2(star.X, star.Y), star.Size * 1.9f, new Color((int)star.R, (int)star.G, (int)star.B, alpha / 5));
                DrawCircleV(new Vector2(star.X, star.Y), star.Size * 0.55f, new Color(255, 255, 255, alpha));
            }
            else
            {
                DrawCircleV(new Vector2(star.X, star.Y), star.Size * 0.5f, new Color((int)star.R, (int)star.G, (int)star.B, alpha));
            }
        }
    }

    struct Star
    {
        public float X;
        public float Y;
        public float Size;
        public float Phase;
        public float Speed;
        public byte R;
        public byte G;
        public byte B;
        public byte Alpha;
    }
}
