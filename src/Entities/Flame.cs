namespace AsztroFenyegetes;

sealed class FlameJet
{
    const int Cap = 200;
    readonly Mote[] motes = new Mote[Cap];
    int count;

    public void Clear() => count = 0;

    public bool Busy => count > 0;

    public void Tick(float dt, bool on, float ox, float oy, float length, float muzzle)
    {
        int keep = 0;
        for (int i = 0; i < count; i++)
        {
            Mote mote = motes[i];
            mote.Life -= dt;
            if (mote.Life <= 0f)
                continue;

            float age = 1f - Math.Clamp(mote.Life / MathF.Max(0.05f, mote.Max), 0f, 1f);
            float coast = 0.62f - age * 0.55f;
            mote.Vy += (mote.Birth * coast - mote.Vy) * MathF.Min(1f, dt * (1.4f + age * 2.8f));
            mote.Y += mote.Vy * dt;
            motes[keep++] = mote;
        }

        count = keep;
        if (!on || length <= 1f)
            return;

        float speed = length / 0.34f;
        float births = dt * 150f * Math.Clamp(GameSettings.Detail, 0.35f, 2f);
        int spawn = (int)births;
        if (Random.Shared.NextSingle() < births - spawn)
            spawn++;
        spawn = Math.Min(spawn, 9);
        for (int i = 0; i < spawn; i++)
            Emit(ox, oy, length, muzzle, speed);
    }

    public void Draw(float time)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            for (int i = 0; i < count; i++)
                DrawMote(motes[i], time, pass);
        }
    }

    public bool Touch(float left, float top, float right, float bottom, out float power, out float hitX, out float hitY, out float reach)
    {
        power = 0f;
        hitX = (left + right) * 0.5f;
        hitY = bottom;
        reach = 0f;
        float best = 0f;
        for (int i = 0; i < count; i++)
        {
            Mote mote = motes[i];
            float age = 1f - Math.Clamp(mote.Life / MathF.Max(0.05f, mote.Max), 0f, 1f);
            float radius = Radius(mote, age);
            float nearestX = Math.Clamp(mote.X, left, right);
            float nearestY = Math.Clamp(mote.Y, top, bottom);
            float dx = mote.X - nearestX;
            float dy = mote.Y - nearestY;
            if (dx * dx + dy * dy > radius * radius)
                continue;

            float heat = (1f - age) * (0.5f + 0.5f * mote.Heat);
            if (heat <= best)
                continue;

            best = heat;
            hitX = nearestX;
            hitY = nearestY;
            reach = radius;
        }

        if (best <= 0.05f)
            return false;

        power = Math.Clamp(0.4f + best * 0.6f, 0.4f, 1f);
        return true;
    }

    static float Radius(Mote mote, float age) => mote.Size * (0.42f + age * 1.05f);

    void DrawMote(Mote mote, float time, int pass)
    {
        float age = 1f - Math.Clamp(mote.Life / MathF.Max(0.05f, mote.Max), 0f, 1f);
        float fade = age < 0.06f ? age / 0.06f : 1f - Smooth(MathF.Max(0f, age - 0.58f) / 0.42f);
        if (fade <= 0.02f)
            return;

        float flicker = 0.9f + 0.1f * MathF.Sin(time * 22f + mote.Phase);
        float radius = mote.Size * (0.74f + age * 1.05f) * flicker;
        float stretch = radius * (0.85f + (1f - age) * 0.45f);
        if (pass == 0)
        {
            if (age < 0.7f)
                return;

            int alpha = (int)(36f * fade);
            DrawCircleGradient(new Vector2(mote.X, mote.Y), radius * 1.05f, new Color(40, 26, 20, Math.Clamp(alpha, 0, 255)), new Color(16, 10, 8, 0));
            return;
        }

        if (pass == 1)
        {
            int green = (int)(188f - age * 140f);
            int alpha = (int)(150f * fade);
            var body = new Color(255, Math.Clamp(green, 36, 255), (int)(28f * (1f - age)), Math.Clamp(alpha, 0, 255));
            DrawCircleGradient(new Vector2(mote.X, mote.Y), radius, body, new Color(160, 36, 6, 0));
            if (stretch > 2f)
                DrawCircleGradient(new Vector2(mote.X, mote.Y - stretch * 0.35f), radius * 0.72f, body, new Color(160, 36, 6, 0));
            return;
        }

        if (age > 0.38f || mote.Heat < 0.6f)
            return;

        int coreAlpha = (int)(200f * fade * mote.Heat);
        DrawCircleGradient(new Vector2(mote.X, mote.Y - stretch * 0.15f), radius * 0.42f, new Color(255, 236, 190, Math.Clamp(coreAlpha, 0, 255)), new Color(255, 160, 40, 0));
    }

    void Emit(float ox, float oy, float length, float muzzle, float speed)
    {
        bool core = Random.Shared.NextSingle() < 0.72f;
        float side = (Random.Shared.NextSingle() - 0.5f) * muzzle * 0.4f;
        float tongue = 0.72f + Random.Shared.NextSingle() * 0.36f;
        float life = length / speed * tongue;
        float pace = speed * (0.82f + Random.Shared.NextSingle() * 0.22f);
        float size = muzzle * (core ? 0.74f : 1.02f);
        Add(
            ox + side,
            oy - Random.Shared.NextSingle() * 2f,
            -pace,
            life,
            size,
            core ? 0.75f + Random.Shared.NextSingle() * 0.25f : 0.45f + Random.Shared.NextSingle() * 0.2f,
            Random.Shared.NextSingle() * 6f);
    }

    static float Smooth(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    void Add(float x, float y, float vy, float life, float size, float heat, float phase)
    {
        int slot = count;
        if (slot >= motes.Length)
        {
            slot = 0;
            float oldest = -1f;
            for (int i = 0; i < motes.Length; i++)
            {
                float age = motes[i].Max <= 0f ? 1f : 1f - motes[i].Life / motes[i].Max;
                if (age <= oldest)
                    continue;
                oldest = age;
                slot = i;
            }
        }
        else
        {
            count++;
        }

        motes[slot] = new Mote
        {
            X = x,
            Y = y,
            Vy = vy,
            Birth = vy,
            Life = life,
            Max = life,
            Size = size,
            Heat = heat,
            Phase = phase,
        };
    }

    struct Mote
    {
        public float X;
        public float Y;
        public float Vy;
        public float Birth;
        public float Life;
        public float Max;
        public float Size;
        public float Heat;
        public float Phase;
    }
}
