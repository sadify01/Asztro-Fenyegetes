namespace AsztroFenyegetes;

sealed class Burns
{
    readonly List<Mark> marks = new();

    public float Apply(float u, float v, float damage, int hitsToLight, float radius)
    {
        const float inset = 0.12f;
        u = Math.Clamp(u, inset, 1f - inset);
        v = Math.Clamp(v, inset, 1f - inset);
        int found = -1;
        float best = radius * radius;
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

        if (found < 0)
        {
            marks.Add(new Mark
            {
                U = u,
                V = v,
                Hits = 1,
                Need = Math.Max(1, hitsToLight),
                Lit = hitsToLight <= 1,
                Phase = Random.Shared.NextSingle() * 5f,
            });
            return damage;
        }

        Mark mark = marks[found];
        mark.Hits++;
        mark.Lit = mark.Hits >= mark.Need;
        marks[found] = mark;
        float bonus = 1f + 0.5f * Math.Min(mark.Hits - 1, 4);
        return damage * bonus;
    }

    public void Draw(float x, float y, float width, float height, float alpha, Clip fire, float time)
    {
        int tone = (int)(Math.Clamp(alpha, 0f, 1f) * 255f);
        if (tone <= 0)
            return;

        foreach (Mark mark in marks)
        {
            if (!mark.Lit)
                continue;

            float longest = MathF.Min(width, height) * 0.42f;
            float scale = longest / MathF.Max(fire.FrameWidth, fire.FrameHeight);
            fire.Draw(
                x + mark.U * width,
                y + mark.V * height,
                fire.FrameWidth * scale,
                fire.FrameHeight * scale,
                time + mark.Phase,
                0f,
                tone);
        }
    }

    struct Mark
    {
        public float U;
        public float V;
        public int Hits;
        public int Need;
        public bool Lit;
        public float Phase;
    }
}
