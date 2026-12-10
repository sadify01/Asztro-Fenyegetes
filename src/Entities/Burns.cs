namespace AsztroFenyegetes;

sealed class Burns
{
    readonly List<Mark> marks = new();
    readonly Ember[] embers = new Ember[180];
    int emberCount;

    public void Quench()
    {
        for (int i = 0; i < marks.Count; i++)
        {
            Mark mark = marks[i];
            mark.Fuel = 0f;
            marks[i] = mark;
        }

        emberCount = 0;
    }

    public void Quench(Func<float, float, float> iceAt)
    {
        for (int i = 0; i < marks.Count; i++)
        {
            Mark mark = marks[i];
            if (iceAt(mark.U, mark.V) <= 0.12f)
                continue;

            mark.Fuel = 0f;
            marks[i] = mark;
        }

        int keep = 0;
        for (int i = 0; i < emberCount; i++)
        {
            if (iceAt(embers[i].U, embers[i].V) > 0.12f)
                continue;
            embers[keep++] = embers[i];
        }

        emberCount = keep;
    }

    public void Ignite(float u, float v, Mask mask, float amount, float span = 0f)
    {
        if (!Place(mask, u, v, out u, out v) || amount <= 0f)
            return;

        int cap = span <= 1f ? 8 : Math.Clamp(6 + (int)(span / 48f), 6, 16);
        float merge = span > 220f ? 0.07f : 0.11f;
        int found = Near(u, v, merge);
        if (found < 0)
        {
        int lit = 0;
        int dead = -1;
        for (int i = 0; i < marks.Count; i++)
        {
            if (marks[i].Fuel > 0.01f)
                lit++;
            else
                dead = i;
        }

        if (lit >= cap)
        {
            if (dead < 0)
                return;

            marks[dead] = new Mark
            {
                U = u,
                V = v,
                Fuel = MathF.Min(1.5f, amount),
                Phase = Random.Shared.NextSingle() * 6f,
            };
            return;
        }

        marks.Add(new Mark
            {
                U = u,
                V = v,
                Fuel = MathF.Min(1.5f, amount),
                Phase = Random.Shared.NextSingle() * 6f,
            });
            return;
        }

        Mark mark = marks[found];
        mark.Fuel = MathF.Min(1.5f, mark.Fuel + amount);
        marks[found] = mark;
    }

    public float Apply(float u, float v, float damage, int hitsToLight, float radius, Mask mask)
    {
        if (!Place(mask, u, v, out u, out v))
            return damage;

        int found = Near(u, v, radius);
        Ignite(u, v, mask, hitsToLight <= 1 ? 0.55f : 0.2f);
        if (found < 0)
            return damage;

        Mark mark = marks[found];
        mark.Hits++;
        marks[found] = mark;
        float bonus = 1f + 0.5f * Math.Min(mark.Hits - 1, 4);
        return damage * bonus;
    }

    public void Update(float dt, Mask mask, float width, float height)
    {
        float detail = Math.Clamp(GameSettings.Detail, 0.35f, 2f);
        float span = MathF.Max(width, height);
        int burst = Math.Max(1, (int)MathF.Round((span > 260f ? 4 : span > 150f ? 3 : 2) * detail));
        for (int i = marks.Count - 1; i >= 0; i--)
        {
            Mark mark = marks[i];
            if (mark.Fuel > 0f)
                mark.Fuel = MathF.Max(0f, mark.Fuel - dt * 0.14f);
            if (mark.Fuel <= 0f)
            {
                mark.Fuel = 0f;
                marks[i] = mark;
                if (mark.Hits <= 0)
                    marks.RemoveAt(i);
                continue;
            }

            marks[i] = mark;
            float chance = dt * (9f + mark.Fuel * 8f) * detail;
            for (int n = 0; n < burst; n++)
            {
                if (Random.Shared.NextSingle() < chance)
                    Spawn(mark, mask, span);
            }
        }

        int keep = 0;
        for (int i = 0; i < emberCount; i++)
        {
            Ember ember = embers[i];
            ember.Life -= dt;
            if (ember.Life <= 0f)
                continue;

            float u = ember.U;
            float v = ember.V - dt * 0.22f;
            if (!On(mask, u, v))
            {
                ember.Life -= dt * 3f;
                if (ember.Life <= 0f)
                    continue;
            }
            else
            {
                ember.U = u;
                ember.V = v;
            }

            embers[keep++] = ember;
        }

        emberCount = keep;
    }

    public void Draw(float x, float y, float width, float height, float alpha, float time, Mask mask)
    {
        int veil = (int)(Math.Clamp(alpha, 0f, 1f) * 255f);
        if (veil <= 0 || mask.Width <= 0)
            return;

        for (int i = 0; i < marks.Count; i++)
        {
            Mark mark = marks[i];
            if (!World(mark.U, mark.V, x, y, width, height, mask, out float cx, out float cy, out float room))
                continue;

            if (mark.Fuel <= 0.02f)
                continue;

            float flicker = 0.82f + 0.18f * MathF.Sin(time * 17f + mark.Phase);
            float wanted = (13f + mark.Fuel * 8f) * flicker;
            float radius = room <= 0f ? wanted : MathF.Min(wanted, MathF.Max(10f, fit(room, mask.Width, width) * 2.4f));
            int charAlpha = (int)(150f * Math.Clamp(mark.Fuel, 0.3f, 1f) * alpha);
            DrawCircleGradient(new Vector2(cx, cy + radius * 0.08f), radius * 0.72f, new Color(36, 14, 8, Math.Clamp(charAlpha, 0, 255)), new Color(12, 6, 4, 0));
            int hot = (int)(170f * Math.Clamp(mark.Fuel, 0.25f, 1f) * alpha);
            DrawCircleGradient(new Vector2(cx, cy - radius * 0.12f), radius * 0.62f, new Color(255, 92, 18, Math.Clamp(hot, 0, 255)), new Color(120, 18, 4, 0));
            int core = (int)(210f * Math.Clamp(mark.Fuel, 0f, 1f) * alpha);
            DrawCircleGradient(new Vector2(cx, cy - radius * 0.28f), radius * 0.28f, new Color(255, 236, 180, Math.Clamp(core, 0, 255)), new Color(255, 120, 24, 0));
        }

        for (int i = 0; i < emberCount; i++)
        {
            Ember ember = embers[i];
            if (!World(ember.U, ember.V, x, y, width, height, mask, out float cx, out float cy, out float room))
                continue;

            float fade = Math.Clamp(ember.Life / MathF.Max(0.05f, ember.Max), 0f, 1f);
            float age = 1f - fade;
            float radius = room <= 0f ? ember.Size : MathF.Min(ember.Size * (1f - age * 0.25f), MathF.Max(6f, fit(room, mask.Width, width) * 2.2f));
            int red = 255;
            int green = (int)(230f - age * 170f);
            int blue = (int)(160f * (1f - age) * ember.Heat);
            int tone = (int)(210f * fade * alpha);
            DrawCircleGradient(
                new Vector2(cx, cy),
                radius,
                new Color(red, Math.Clamp(green, 24, 255), Math.Clamp(blue, 0, 255), Math.Clamp(tone, 0, 255)),
                new Color(90, 16, 4, 0));
        }
    }

    void Spawn(Mark mark, Mask mask, float span)
    {
        float scatter = span > 220f ? 0.09f : 0.06f;
        float u = mark.U + (Random.Shared.NextSingle() - 0.5f) * scatter;
        float v = mark.V + (Random.Shared.NextSingle() - 0.5f) * scatter * 0.8f;
        if (!Place(mask, u, v, out u, out v))
            return;

        float life = 0.34f + Random.Shared.NextSingle() * 0.38f;
        int slot = emberCount;
        if (slot >= embers.Length)
            slot = Random.Shared.Next(embers.Length);
        else
            emberCount++;

        embers[slot] = new Ember
        {
            U = u,
            V = v,
            Life = life,
            Max = life,
            Size = 8f + Random.Shared.NextSingle() * 6f,
            Heat = 0.35f + Random.Shared.NextSingle() * 0.65f,
        };
    }

    static float fit(float room, int maskWidth, float width) => room / Math.Max(1, maskWidth) * width;

    int Near(float u, float v, float radius)
    {
        float best = radius * radius;
        int found = -1;
        for (int i = 0; i < marks.Count; i++)
        {
            float dx = marks[i].U - u;
            float dy = marks[i].V - v;
            float dist = dx * dx + dy * dy;
            if (dist > best)
                continue;

            best = dist;
            found = i;
        }

        return found;
    }

    static bool On(Mask mask, float u, float v)
    {
        int x = (int)(u * mask.Width);
        int y = (int)(v * mask.Height);
        return mask.Solid(x, y);
    }

    static bool World(float u, float v, float x, float y, float width, float height, Mask mask, out float cx, out float cy, out float room)
    {
        cx = x + u * width;
        cy = y + v * height;
        room = 0f;
        if (!Snap(mask, x, y, width, height, ref cx, ref cy))
            return false;

        int px = (int)((cx - x) / width * mask.Width);
        int py = (int)((cy - y) / height * mask.Height);
        room = Clearance(mask, px, py, 10);
        return true;
    }

    static bool Place(Mask mask, float u, float v, out float hu, out float hv)
    {
        hu = u;
        hv = v;
        if (mask.Width <= 0 || mask.Height <= 0)
            return false;

        float x = u * mask.Width;
        float y = v * mask.Height;
        if (!Snap(mask, 0f, 0f, mask.Width, mask.Height, ref x, ref y))
            return false;

        hu = Math.Clamp(x / mask.Width, 0f, 1f);
        hv = Math.Clamp(y / mask.Height, 0f, 1f);
        return true;
    }

    static bool Snap(Mask mask, float originX, float originY, float width, float height, ref float x, ref float y)
    {
        int px = (int)((x - originX) / Math.Max(1f, width) * mask.Width);
        int py = (int)((y - originY) / Math.Max(1f, height) * mask.Height);
        px = Math.Clamp(px, 0, mask.Width - 1);
        py = Math.Clamp(py, 0, mask.Height - 1);
        if (mask.Solid(px, py))
        {
            x = originX + (px + 0.5f) / mask.Width * width;
            y = originY + (py + 0.5f) / mask.Height * height;
            return true;
        }

        int best = int.MaxValue;
        int bx = px;
        int by = py;
        bool found = false;
        int reach = Math.Min(24, Math.Max(mask.Width, mask.Height));
        for (int r = 1; r <= reach && !found; r++)
        {
            for (int oy = -r; oy <= r; oy++)
            {
                int sy = py + oy;
                if ((uint)sy >= (uint)mask.Height)
                    continue;
                for (int ox = -r; ox <= r; ox++)
                {
                    if (Math.Max(Math.Abs(ox), Math.Abs(oy)) != r)
                        continue;
                    int sx = px + ox;
                    if ((uint)sx >= (uint)mask.Width || !mask.Solid(sx, sy))
                        continue;
                    int dist = ox * ox + oy * oy;
                    if (dist >= best)
                        continue;
                    best = dist;
                    bx = sx;
                    by = sy;
                    found = true;
                }
            }
        }

        if (!found)
            return false;

        x = originX + (bx + 0.5f) / mask.Width * width;
        y = originY + (by + 0.5f) / mask.Height * height;
        return true;
    }

    static int Clearance(Mask mask, int px, int py, int max)
    {
        px = Math.Clamp(px, 0, mask.Width - 1);
        py = Math.Clamp(py, 0, mask.Height - 1);
        for (int r = 1; r <= max; r++)
        {
            int x0 = px - r;
            int x1 = px + r;
            int y0 = py - r;
            int y1 = py + r;
            for (int x = x0; x <= x1; x++)
            {
                if (!mask.Solid(x, y0) || !mask.Solid(x, y1))
                    return r - 1;
            }

            for (int y = y0 + 1; y < y1; y++)
            {
                if (!mask.Solid(x0, y) || !mask.Solid(x1, y))
                    return r - 1;
            }
        }

        return max;
    }

    struct Mark
    {
        public float U;
        public float V;
        public float Fuel;
        public int Hits;
        public float Phase;
    }

    struct Ember
    {
        public float U;
        public float V;
        public float Life;
        public float Max;
        public float Size;
        public float Heat;
    }
}
