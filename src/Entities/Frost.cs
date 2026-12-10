namespace AsztroFenyegetes;

sealed class Frost
{
    const int Grid = 28;
    readonly float[] ice = new float[Grid * Grid];
    readonly float[] next = new float[Grid * Grid];
    readonly float[] grain = new float[Grid * Grid];
    int grainSalt;
    bool grainOn;
    readonly Flake[] flakes = new Flake[160];
    int flakeCount;
    float hitU = 0.5f;
    float hitV = 0.5f;
    bool alive;
    bool melting;
    Texture2D sheet;
    Color[] pixels = [];
    int sheetW;
    int sheetH;
    bool sheetOn;
    float drag;
    float meltCharge;
    bool waveHeld;

    public bool Alive => alive;
    public float Cover { get; private set; }

    public float IceAt(float u, float v) => alive ? Sample(u, v) : 0f;

    public void Release()
    {
        if (!sheetOn)
            return;

        UnloadTexture(sheet);
        sheetOn = false;
        pixels = [];
        sheetW = 0;
        sheetH = 0;
    }

    public void Seed(float u, float v, Mask mask, bool first)
    {
        alive = true;
        melting = false;
        if (!NearestHull(mask, u, v, out hitU, out hitV))
        {
            hitU = Math.Clamp(u, 0f, 1f);
            hitV = Math.Clamp(v, 0f, 1f);
        }

        drag = 0f;
        meltCharge = 0f;
        waveHeld = false;
        EnsureGrain();
        Stamp(hitU, hitV);
        Scrub(mask);
        EnsureSeed(mask);
        Cover = Average(mask);
        Burst(hitU, hitV, first ? 7 : 3);
    }

    public void Scorch(float dt, float u, float v, float reach, float originX, float originY, float width, float height, Mask mask, float freezePower)
    {
        float strength = Math.Clamp(freezePower, 0f, 1f);
        float resist = Math.Clamp(0.28f + strength * (1.05f - Cover), 0.28f, 1.15f);
        if (!waveHeld)
        {
            float gain = 1.6f + (1f - resist) * 1.1f;
            drag = MathF.Min(1f, drag + dt * gain);
            if (drag >= 0.98f)
            {
                drag = 1f;
                waveHeld = true;
                meltCharge = MathF.Min(1f, meltCharge + dt * 4.6f);
            }
        }
        else
            meltCharge = MathF.Min(1f, meltCharge + dt * 4.6f);

        if (!alive)
            return;

        float melt = waveHeld ? Smooth(meltCharge) : 0f;
        if (melt <= 0.001f)
            return;

        float hx = originX + Math.Clamp(u, 0f, 1f) * width;
        float hy = originY + Math.Clamp(v, 0f, 1f) * height;
        float touch = MathF.Max(reach, MathF.Max(width, height) * 0.22f);
        float warmReach = touch + MathF.Max(width, height) * 0.55f;
        int drips = 0;
        for (int y = 0; y < Grid; y++)
        {
            for (int x = 0; x < Grid; x++)
            {
                int i = y * Grid + x;
                float here = ice[i];
                if (here <= 0f || !OnHull(mask, x, y))
                    continue;

                float cx = originX + (x + 0.5f) / Grid * width;
                float cy = originY + (y + 0.5f) / Grid * height;
                float dx = cx - hx;
                float dy = cy - hy;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                if (dist >= warmReach)
                    continue;

                float direct = dist <= touch ? 1f - Smooth(dist / touch) : 0f;
                float span = MathF.Max(1f, warmReach - touch * 0.35f);
                float warm = 1f - Smooth(MathF.Max(0f, dist - touch * 0.35f) / span);
                float rate = (direct * 5.2f + (1f - direct) * warm * 2.1f) * MathF.Max(melt, 0.55f);
                ice[i] = MathF.Max(0f, here - dt * rate);
                if (melt > 0.35f && direct > 0.45f && here > 0.45f && drips < 2 && Random.Shared.NextSingle() < dt * 2.2f)
                {
                    SpawnDrip(originX, originY, width, height, x, y);
                    drips++;
                }
            }
        }

        Cover = Average(mask);
    }

    public void Update(float dt, bool freezing, float originX, float originY, float width, float height, float spread, Mask mask)
    {
        if (!alive)
            return;

        melting = !freezing;
        float spreadScale = waveHeld ? 0f : 1f - Smooth(drag);
        float cell = MathF.Max(width, height) / Grid;
        float rate = spread / MathF.Max(1f, cell);
        int drips = 0;
        for (int y = 0; y < Grid; y++)
        {
            for (int x = 0; x < Grid; x++)
            {
                int i = y * Grid + x;
                if (!OnHull(mask, x, y))
                {
                    next[i] = 0f;
                    continue;
                }

                float here = ice[i];
                if (freezing)
                {
                    float best = 0f;
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        int ny = y + oy;
                        if ((uint)ny >= Grid)
                            continue;
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox;
                            if ((uint)nx >= Grid || (ox == 0 && oy == 0))
                                continue;
                            float reach = ice[ny * Grid + nx];
                            if (ox != 0 && oy != 0)
                                reach *= 0.82f;
                            best = MathF.Max(best, reach);
                        }
                    }

                    float vein = grainOn ? grain[i] : 0.5f;
                    float pace = 0.38f + vein * 1.45f;
                    float gate = 0.62f - vein * 0.5f;
                    float grown = here;
                    if (here > 0.05f || best > gate)
                        grown = MathF.Min(1f, here + dt * rate * 0.2f * pace * spreadScale);
                    next[i] = grown;
                }
                else
                {
                    bool edge = Edge(mask, x, y);
                    float loss = dt * (edge ? 2.2f : 1.05f);
                    next[i] = MathF.Max(0f, here - loss);
                    if (edge && here > 0.4f && drips < 3 && Random.Shared.NextSingle() < dt * 3.4f)
                    {
                        SpawnDrip(originX, originY, width, height, x, y);
                        drips++;
                    }
                }
            }
        }

        Array.Copy(next, ice, ice.Length);
        if (freezing)
            SpawnFreeze(mask, dt, width, height, spreadScale);
        TickFlakes(dt);
        Cover = Average(mask);
        if (!freezing && Cover < 0.02f && flakeCount == 0)
        {
            alive = false;
            Cover = 0f;
            grainOn = false;
            Array.Clear(ice);
        }
    }

    public void Draw(float x, float y, float width, float height, float alpha, Mask mask)
    {
        if (!alive || alpha <= 0f || mask.Width <= 0 || mask.Height <= 0)
            return;

        float fade = Math.Clamp(alpha, 0f, 1f);
        if (Cover > 0f)
        {
            EnsureSheet(mask.Width, mask.Height);
            Paint(pixels, mask, fade);
            Upload(sheet, pixels);
            var source = new Rectangle(0f, 0f, mask.Width, mask.Height);
            var dest = new Rectangle(x, y, width, height);
            DrawTexturePro(sheet, source, dest, Vector2.Zero, 0f, Color.White);
        }

        for (int i = 0; i < flakeCount; i++)
        {
            if (flakes[i].Kind != 2)
                DrawFlake(flakes[i], x, y, width, height, fade);
        }

        for (int i = 0; i < flakeCount; i++)
        {
            if (flakes[i].Kind == 2)
                DrawFlake(flakes[i], x, y, width, height, fade);
        }
    }

    void Paint(Color[] target, Mask mask, float fade)
    {
        float gloss = melting ? 0.75f : 1f;
        float blur = 0.55f / Grid;
        for (int py = 0; py < mask.Height; py++)
        {
            float v = (py + 0.5f) / mask.Height;
            int row = py * mask.Width;
            for (int px = 0; px < mask.Width; px++)
            {
                int index = row + px;
                if (!mask.Solid(px, py))
                {
                    target[index] = default;
                    continue;
                }

                float u = (px + 0.5f) / mask.Width;
                float t = Sample(u, v) * 0.52f
                    + Sample(u - blur, v) * 0.12f
                    + Sample(u + blur, v) * 0.12f
                    + Sample(u, v - blur) * 0.12f
                    + Sample(u, v + blur) * 0.12f;
                float body = Smooth((t - 0.03f) / 0.42f);
                if (body <= 0.004f)
                {
                    target[index] = default;
                    continue;
                }

                float thick = Smooth((t - 0.22f) / 0.7f);
                float plates = Noise(u * 5.2f, v * 5.2f);
                float nx = Noise(u * 5.2f + 0.18f, v * 5.2f) - plates;
                float ny = Noise(u * 5.2f, v * 5.2f + 0.18f) - plates;
                float light = Math.Clamp(0.5f + nx * 7.5f - ny * 5.5f, 0f, 1f);
                float face = Smooth(plates);
                float depth = Math.Clamp(face * 0.42f + (1f - light) * 0.58f, 0f, 1f);
                depth = depth * 0.82f + thick * 0.18f;
                int red = (int)(214 - depth * 148);
                int green = (int)(238 - depth * 112);
                int blue = (int)(250 - depth * 58);
                float groove = Math.Clamp((MathF.Abs(nx) + MathF.Abs(ny)) * 9f, 0f, 1f) * thick;
                red = (int)(red - groove * 36f);
                green = (int)(green - groove * 28f);
                blue = (int)(blue - groove * 12f);
                float grains = Noise(u * 17f + 3.1f, v * 17f + 8.4f);
                float glint = grains > 0.84f ? (grains - 0.84f) / 0.16f * light * thick : 0f;
                red = (int)(red + glint * 36f);
                green = (int)(green + glint * 24f);
                blue = (int)(blue + glint * 12f);
                int tone = (int)(fade * gloss * body * (196f + (1f - depth) * 28f + groove * 12f));
                target[index] = new Color(
                    Math.Clamp(red, 0, 255),
                    Math.Clamp(green, 0, 255),
                    Math.Clamp(blue, 0, 255),
                    Math.Clamp(tone, 0, 238));
            }
        }
    }

    void EnsureGrain()
    {
        if (grainOn)
            return;

        grainSalt = Random.Shared.Next(1, 100000);
        const int step = 5;
        for (int y = 0; y < Grid; y++)
        {
            int y0 = y / step * step;
            int y1 = Math.Min(Grid - 1, y0 + step);
            float ty = (y - y0) / (float)Math.Max(1, y1 - y0);
            for (int x = 0; x < Grid; x++)
            {
                int x0 = x / step * step;
                int x1 = Math.Min(Grid - 1, x0 + step);
                float tx = (x - x0) / (float)Math.Max(1, x1 - x0);
                float a = Hash01(x0, y0, grainSalt);
                float b = Hash01(x1, y0, grainSalt);
                float c = Hash01(x0, y1, grainSalt);
                float d = Hash01(x1, y1, grainSalt);
                float top = a + (b - a) * tx;
                float bottom = c + (d - c) * tx;
                grain[y * Grid + x] = top + (bottom - top) * ty;
            }
        }

        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = 0; y < Grid; y++)
            {
                for (int x = 0; x < Grid; x++)
                {
                    float sum = grain[y * Grid + x] * 2f;
                    int n = 2;
                    if (x > 0)
                    {
                        sum += grain[y * Grid + x - 1];
                        n++;
                    }
                    if (x + 1 < Grid)
                    {
                        sum += grain[y * Grid + x + 1];
                        n++;
                    }
                    if (y > 0)
                    {
                        sum += grain[(y - 1) * Grid + x];
                        n++;
                    }
                    if (y + 1 < Grid)
                    {
                        sum += grain[(y + 1) * Grid + x];
                        n++;
                    }

                    next[y * Grid + x] = sum / n;
                }
            }

            Array.Copy(next, grain, grain.Length);
        }

        grainOn = true;
    }

    static float Hash01(int x, int y, int salt)
    {
        int n = x * 374761393 + y * 668265263 + salt * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        return (n & 255) / 255f;
    }

    float Noise(float x, float y)
    {
        int x0 = (int)MathF.Floor(x);
        int y0 = (int)MathF.Floor(y);
        float tx = Smooth(x - x0);
        float ty = Smooth(y - y0);
        float a = Hash01(x0, y0, grainSalt);
        float b = Hash01(x0 + 1, y0, grainSalt);
        float c = Hash01(x0, y0 + 1, grainSalt);
        float d = Hash01(x0 + 1, y0 + 1, grainSalt);
        float top = a + (b - a) * tx;
        float bottom = c + (d - c) * tx;
        return top + (bottom - top) * ty;
    }

    static float Crack(float noise, float at)
    {
        float band = MathF.Abs(noise - at);
        if (band >= 0.055f)
            return 0f;

        float t = 1f - band / 0.055f;
        return t * t;
    }

    float Sample(float u, float v)
    {
        float gx = Math.Clamp(u, 0f, 1f) * (Grid - 1);
        float gy = Math.Clamp(v, 0f, 1f) * (Grid - 1);
        int x0 = (int)gx;
        int y0 = (int)gy;
        int x1 = Math.Min(Grid - 1, x0 + 1);
        int y1 = Math.Min(Grid - 1, y0 + 1);
        float tx = gx - x0;
        float ty = gy - y0;
        float top = ice[y0 * Grid + x0] + (ice[y0 * Grid + x1] - ice[y0 * Grid + x0]) * tx;
        float bottom = ice[y1 * Grid + x0] + (ice[y1 * Grid + x1] - ice[y1 * Grid + x0]) * tx;
        return top + (bottom - top) * ty;
    }

    static float Smooth(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    void DrawFlake(Flake flake, float originX, float originY, float width, float height, float fade)
    {
        float life = 1f - Math.Clamp(flake.Age / Math.Max(0.05f, flake.Life), 0f, 1f);
        int tone = (int)(fade * life * (flake.Kind == 2 ? 200f : 235f));
        if (tone <= 0)
            return;

        float px = flake.Kind == 2 ? flake.X : originX + flake.X * width;
        float py = flake.Kind == 2 ? flake.Y : originY + flake.Y * height;
        if (flake.Kind == 2)
        {
            float drop = flake.Size * (0.65f + flake.Age * 2.6f);
            DrawRectangleRec(new Rectangle(px - flake.Size * 0.28f, py, flake.Size * 0.56f, drop), new Color(186, 220, 238, tone));
            return;
        }

        var color = new Color(226, 244, 255, tone);
        float arm = flake.Size * 1.12f;
        DrawRectangleRec(new Rectangle(px - arm * 0.5f, py - arm * 0.22f, arm, arm * 0.44f), color);
        DrawRectangleRec(new Rectangle(px - arm * 0.22f, py - arm * 0.5f, arm * 0.44f, arm), color);
    }

    void Stamp(float u, float v)
    {
        float cx = u * (Grid - 1);
        float cy = v * (Grid - 1);
        for (int y = 0; y < Grid; y++)
        {
            for (int x = 0; x < Grid; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                if (dist > 1.35f)
                    continue;

                int i = y * Grid + x;
                ice[i] = MathF.Max(ice[i], 1f - dist / 1.35f);
            }
        }
    }

    void EnsureSeed(Mask mask)
    {
        float cx = hitU * (Grid - 1);
        float cy = hitV * (Grid - 1);
        float best = float.MaxValue;
        int pick = -1;
        for (int y = 0; y < Grid; y++)
        {
            for (int x = 0; x < Grid; x++)
            {
                if (!OnHull(mask, x, y))
                    continue;

                float dx = x - cx;
                float dy = y - cy;
                float dist = dx * dx + dy * dy;
                if (dist >= best)
                    continue;

                best = dist;
                pick = y * Grid + x;
            }
        }

        if (pick >= 0)
            ice[pick] = MathF.Max(ice[pick], 1f);
    }

    void Scrub(Mask mask)
    {
        for (int y = 0; y < Grid; y++)
        {
            for (int x = 0; x < Grid; x++)
            {
                if (!OnHull(mask, x, y))
                    ice[y * Grid + x] = 0f;
            }
        }
    }

    void SpawnFreeze(Mask mask, float dt, float width, float height, float spreadScale)
    {
        if (spreadScale <= 0.05f)
            return;

        float span = MathF.Max(width, height);
        const float spark = 2.8f;
        float rate = Math.Clamp(18f + span * 0.16f, 18f, 110f) * spreadScale * Math.Clamp(GameSettings.Detail, 0.35f, 2f);
        int budget = Math.Max(1, (int)MathF.Round(dt * rate));
        int tries = span > 160f ? 48 : 22;
        int spawned = 0;
        for (int n = 0; n < tries && spawned < budget; n++)
        {
            int x = Random.Shared.Next(Grid);
            int y = Random.Shared.Next(Grid);
            if (!OnHull(mask, x, y))
                continue;

            float here = ice[y * Grid + x];
            if (here < 0.18f || here > 0.86f || !Front(mask, x, y, here))
                continue;

            float u = (x + 0.5f) / Grid;
            float v = (y + 0.5f) / Grid;
            float angle = MathF.Atan2(v - hitV, u - hitU) + (Random.Shared.NextSingle() - 0.5f) * 0.7f;
            float speed = 0.04f + Random.Shared.NextSingle() * 0.06f;
            Add(u, v, MathF.Cos(angle) * speed, MathF.Sin(angle) * speed, 0.22f + Random.Shared.NextSingle() * 0.16f, spark, 0f, 0);
            spawned++;
        }
    }

    bool Front(Mask mask, int x, int y, float here)
    {
        for (int oy = -1; oy <= 1; oy++)
        {
            int ny = y + oy;
            if ((uint)ny >= Grid)
                continue;
            for (int ox = -1; ox <= 1; ox++)
            {
                if (ox == 0 && oy == 0)
                    continue;
                int nx = x + ox;
                if ((uint)nx >= Grid || !OnHull(mask, nx, ny))
                    continue;
                if (ice[ny * Grid + nx] < here - 0.22f)
                    return true;
            }
        }

        return false;
    }

    void Burst(float u, float v, int count)
    {
        count = Math.Max(1, (int)MathF.Round(count * Math.Clamp(GameSettings.Detail, 0.35f, 2f)));
        const float spark = 2.8f;
        for (int i = 0; i < count; i++)
        {
            float angle = (i + 0.5f) / count * MathF.PI * 2f;
            float speed = 0.05f + Random.Shared.NextSingle() * 0.07f;
            Add(u, v, MathF.Cos(angle) * speed, MathF.Sin(angle) * speed, 0.2f + Random.Shared.NextSingle() * 0.14f, spark, 0f, 0);
        }
    }

    void SpawnDrip(float originX, float originY, float width, float height, int x, int y)
    {
        float px = originX + (x + 0.5f) / Grid * width;
        float py = originY + (y + 0.85f) / Grid * height;
        Add(px, py, (Random.Shared.NextSingle() - 0.5f) * 16f, 18f + Random.Shared.NextSingle() * 34f, 0.4f + Random.Shared.NextSingle() * 0.35f, 1.2f + Random.Shared.NextSingle() * 1.3f, 0f, 2);
    }

    void Add(float x, float y, float vx, float vy, float life, float size, float spin, byte kind)
    {
        int slot = flakeCount;
        if (slot >= flakes.Length)
        {
            slot = 0;
            float oldest = -1f;
            for (int i = 0; i < flakes.Length; i++)
            {
                float age = flakes[i].Age / MathF.Max(0.05f, flakes[i].Life);
                if (age <= oldest)
                    continue;
                oldest = age;
                slot = i;
            }
        }
        else
        {
            flakeCount++;
        }

        flakes[slot] = new Flake
        {
            X = x,
            Y = y,
            Vx = vx,
            Vy = vy,
            Life = life,
            Size = size,
            Spin = spin,
            Kind = kind,
        };
    }

    void TickFlakes(float dt)
    {
        int keep = 0;
        for (int i = 0; i < flakeCount; i++)
        {
            Flake flake = flakes[i];
            flake.Age += dt;
            if (flake.Age >= flake.Life)
                continue;

            flake.X += flake.Vx * dt;
            flake.Y += flake.Vy * dt;
            if (flake.Kind != 2 && (flake.X < -0.08f || flake.X > 1.08f || flake.Y < -0.08f || flake.Y > 1.08f))
                continue;
            if (flake.Kind == 2)
                flake.Vy += 280f * dt;
            flake.Spin += dt * 50f;
            flakes[keep++] = flake;
        }

        flakeCount = keep;
    }

    float Average(Mask mask)
    {
        float sum = 0f;
        int count = 0;
        for (int y = 0; y < Grid; y++)
        {
            for (int x = 0; x < Grid; x++)
            {
                if (!OnHull(mask, x, y))
                    continue;
                sum += ice[y * Grid + x];
                count++;
            }
        }

        return count == 0 ? 0f : sum / count;
    }

    bool Edge(Mask mask, int x, int y)
    {
        for (int oy = -1; oy <= 1; oy++)
        {
            for (int ox = -1; ox <= 1; ox++)
            {
                if (ox == 0 && oy == 0)
                    continue;
                int nx = x + ox;
                int ny = y + oy;
                if ((uint)nx >= Grid || (uint)ny >= Grid || !OnHull(mask, nx, ny) || ice[ny * Grid + nx] < 0.12f)
                    return true;
            }
        }

        return false;
    }

    bool NearestHull(Mask mask, float u, float v, out float su, out float sv)
    {
        su = 0.5f;
        sv = 0.5f;
        float best = float.MaxValue;
        bool found = false;
        for (int y = 0; y < Grid; y++)
        {
            for (int x = 0; x < Grid; x++)
            {
                if (!OnHull(mask, x, y))
                    continue;

                float cu = (x + 0.5f) / Grid;
                float cv = (y + 0.5f) / Grid;
                float dx = cu - u;
                float dy = cv - v;
                float dist = dx * dx + dy * dy;
                if (dist >= best)
                    continue;

                best = dist;
                su = cu;
                sv = cv;
                found = true;
            }
        }

        return found;
    }

    static bool OnHull(Mask mask, int x, int y)
    {
        if (mask.Width <= 0 || mask.Height <= 0)
            return false;

        int x0 = x * mask.Width / Grid;
        int x1 = Math.Max(x0 + 1, (x + 1) * mask.Width / Grid);
        int y0 = y * mask.Height / Grid;
        int y1 = Math.Max(y0 + 1, (y + 1) * mask.Height / Grid);
        x1 = Math.Min(mask.Width, x1);
        y1 = Math.Min(mask.Height, y1);
        for (int py = y0; py < y1; py++)
        {
            for (int px = x0; px < x1; px++)
            {
                if (mask.Solid(px, py))
                    return true;
            }
        }

        return false;
    }

    void EnsureSheet(int width, int height)
    {
        if (sheetOn && sheetW == width && sheetH == height)
            return;

        Release();
        Image image = GenImageColor(width, height, new Color(0, 0, 0, 0));
        sheet = LoadTextureFromImage(image);
        UnloadImage(image);
        SetTextureFilter(sheet, TextureFilter.Bilinear);
        pixels = new Color[width * height];
        sheetW = width;
        sheetH = height;
        sheetOn = true;
    }

    static unsafe void Upload(Texture2D texture, Color[] pixels)
    {
        fixed (Color* ptr = pixels)
            UpdateTexture(texture, ptr);
    }

    struct Flake
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Life;
        public float Age;
        public float Size;
        public float Spin;
        public byte Kind;
    }
}
