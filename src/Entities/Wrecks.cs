namespace AsztroFenyegetes;

sealed class Wrecks
{
    readonly List<Bit> bits = new();
    readonly List<Drip> drips = new();

    public void Clear()
    {
        bits.Clear();
        drips.Clear();
    }

    public void Break(Sprite sprite, float x, float y, int width, int height, Vector2 from, Func<float, float, float>? iceAt = null)
    {
        Mask mask = sprite.Mask;
        if (mask.Width <= 0 || mask.Height <= 0 || width <= 0 || height <= 0)
            return;

        int cols = Math.Clamp(width / 28, 2, 4);
        int rows = Math.Clamp(height / 28, 2, 4);
        float cellW = width / (float)cols;
        float cellH = height / (float)rows;
        float cx = x + width * 0.5f;
        float cy = y + height * 0.5f;
        for (int row = 0; row < rows; row++)
        {
            int py0 = row * mask.Height / rows;
            int py1 = Math.Max(py0 + 1, (row + 1) * mask.Height / rows);
            for (int col = 0; col < cols; col++)
            {
                int px0 = col * mask.Width / cols;
                int px1 = Math.Max(px0 + 1, (col + 1) * mask.Width / cols);
                if (!Filled(mask, px0, py0, px1, py1))
                    continue;

                float wx = x + (col + 0.5f) * cellW;
                float wy = y + (row + 0.5f) * cellH;
                float dx = wx - from.X;
                float dy = wy - from.Y;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                if (dist < 1f)
                {
                    dx = wx - cx;
                    dy = wy - cy;
                    dist = MathF.Max(1f, MathF.Sqrt(dx * dx + dy * dy));
                }

                float speed = 55f + Random.Shared.NextSingle() * 130f;
                float life = 0.7f + Random.Shared.NextSingle() * 0.45f;
                float u = Math.Clamp((wx - x) / width, 0f, 1f);
                float v = Math.Clamp((wy - y) / height, 0f, 1f);
                bits.Add(new Bit
                {
                    Texture = sprite.Texture,
                    Source = new Rectangle(px0, py0, px1 - px0, py1 - py0),
                    X = wx,
                    Y = wy,
                    W = cellW,
                    H = cellH,
                    Vx = dx / dist * speed + (Random.Shared.NextSingle() - 0.5f) * 36f,
                    Vy = dy / dist * speed + 24f + Random.Shared.NextSingle() * 40f,
                    Spin = Random.Shared.NextSingle() * 30f,
                    Turn = (Random.Shared.NextSingle() - 0.5f) * 160f,
                    Life = life,
                    Max = life,
                    Ice = iceAt?.Invoke(u, v) ?? 0f,
                });
            }
        }
    }

    public void Update(float dt)
    {
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            Bit bit = bits[i];
            bit.Life -= dt;
            if (bit.Life <= 0f)
            {
                bits.RemoveAt(i);
                continue;
            }

            bit.Vy += 140f * dt;
            bit.X += bit.Vx * dt;
            bit.Y += bit.Vy * dt;
            bit.Spin += bit.Turn * dt;
            if (bit.Ice > 0f)
            {
                bit.Ice = MathF.Max(0f, bit.Ice - dt * 1.7f);
                if (bit.Ice > 0.15f && drips.Count < 70 && Random.Shared.NextSingle() < dt * 7f * bit.Ice)
                {
                    drips.Add(new Drip
                    {
                        X = bit.X + (Random.Shared.NextSingle() - 0.5f) * bit.W * 0.4f,
                        Y = bit.Y + bit.H * 0.2f,
                        Vx = (Random.Shared.NextSingle() - 0.5f) * 14f,
                        Vy = 20f + Random.Shared.NextSingle() * 30f,
                        Life = 0.35f + Random.Shared.NextSingle() * 0.3f,
                        Size = 1.3f + Random.Shared.NextSingle() * 1.4f,
                    });
                }
            }

            bits[i] = bit;
        }

        for (int i = drips.Count - 1; i >= 0; i--)
        {
            Drip drip = drips[i];
            drip.Life -= dt;
            if (drip.Life <= 0f)
            {
                drips.RemoveAt(i);
                continue;
            }

            drip.Vy += 260f * dt;
            drip.X += drip.Vx * dt;
            drip.Y += drip.Vy * dt;
            drips[i] = drip;
        }
    }

    public void Draw()
    {
        foreach (Bit bit in bits)
        {
            float age = 1f - Math.Clamp(bit.Life / bit.Max, 0f, 1f);
            int alpha = age < 0.35f ? 255 : (int)((1f - (age - 0.35f) / 0.65f) * 255f);
            if (alpha <= 0)
                continue;

            float ice = Math.Clamp(bit.Ice, 0f, 1f);
            var tint = new Color(
                (int)(255 - ice * 58),
                (int)(255 - ice * 16),
                255,
                alpha);
            var dest = new Rectangle(bit.X, bit.Y, bit.W, bit.H);
            DrawTexturePro(
                bit.Texture,
                bit.Source,
                dest,
                new Vector2(bit.W * 0.5f, bit.H * 0.5f),
                bit.Spin,
                tint);
        }

        foreach (Drip drip in drips)
        {
            float fade = Math.Clamp(drip.Life / 0.45f, 0f, 1f);
            int tone = (int)(fade * 210f);
            if (tone <= 0)
                continue;

            float drop = drip.Size * (0.8f + (1f - fade) * 2.4f);
            DrawRectangleRec(
                new Rectangle(drip.X - drip.Size * 0.28f, drip.Y, drip.Size * 0.56f, drop),
                new Color(186, 220, 238, tone));
        }
    }

    static bool Filled(Mask mask, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y < y1; y++)
        {
            for (int x = x0; x < x1; x++)
            {
                if (mask.Solid(x, y))
                    return true;
            }
        }

        return false;
    }

    struct Bit
    {
        public Texture2D Texture;
        public Rectangle Source;
        public float X;
        public float Y;
        public float W;
        public float H;
        public float Vx;
        public float Vy;
        public float Spin;
        public float Turn;
        public float Life;
        public float Max;
        public float Ice;
    }

    struct Drip
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Life;
        public float Size;
    }
}
