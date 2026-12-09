namespace AsztroFenyegetes;

sealed class Level
{
    public string Name { get; }
    public float SpeedScale { get; }
    readonly Group[] groups;

    Level(string name, float speedScale, Group[] groups)
    {
        Name = name;
        SpeedScale = speedScale;
        this.groups = groups;
    }

    public static IReadOnlyList<Level> All { get; } =
    [
        new("Őrjárat", 1f,
        [
            new(0, 18, 1, 25, 100, "ship-1.png", false),
            new(20, 1, 2, 250, 500, "boss-1.png", true),
        ]),
        new("Rajzás", 1.15f,
        [
            new(0, 24, 1, 50, 150, "ship-2.png", false),
            new(26, 1, 3, 500, 1000, "boss-2.png", true),
        ]),
        new("Ostrom", 1.05f,
        [
            new(0, 12, 1, 100, 200, "ship-3.png", false),
            new(12, 10, 1, 50, 150, "ship-2.png", false),
            new(24, 1, 4, 1000, 2000, "boss-3.png", true),
        ]),
        new("Kozmikus büfé", 1.05f,
        [
            new(0, 20, 1, 30, 90, "ship-1.png", false),
            new(22, 1, 2, 220, 450, "boss-1.png", true),
        ]),
        new("Anyu hív", 1.4f,
        [
            new(0, 18, 1, 40, 80, "ship-2.png", false),
        ]),
        new("Kóbor hűtő", 0.95f,
        [
            new(0, 10, 1, 35, 120, "ship-1.png", false),
            new(12, 1, 3, 480, 1100, "boss-2.png", true),
        ]),
        new("Rossz kijárat", 1.2f,
        [
            new(0, 10, 1, 90, 180, "ship-3.png", false),
            new(10, 14, 1, 55, 140, "ship-2.png", false),
        ]),
        new("Holdi menza", 1f,
        [
            new(0, 28, 1, 20, 70, "ship-1.png", false),
            new(30, 1, 2, 260, 520, "boss-1.png", true),
        ]),
        new("Túl sok lézer", 1.25f,
        [
            new(0, 22, 1, 110, 210, "ship-3.png", false),
            new(24, 1, 3, 520, 1200, "boss-2.png", true),
        ]),
        new("A szomszéd ufója", 1.1f,
        [
            new(0, 14, 1, 60, 160, "ship-2.png", false),
            new(16, 1, 3, 900, 1800, "boss-3.png", true),
        ]),
        new("Elveszett a GPS", 1.3f,
        [
            new(0, 12, 1, 40, 110, "ship-1.png", false),
            new(12, 12, 1, 100, 190, "ship-3.png", false),
            new(26, 1, 2.5f, 400, 900, "boss-2.png", true),
        ]),
        new("Péntek a Holdon", 1.15f,
        [
            new(0, 12, 1, 120, 220, "ship-3.png", false),
            new(12, 12, 1, 70, 160, "ship-2.png", false),
            new(26, 1, 3.5f, 1100, 1900, "boss-3.png", true),
        ]),
        new("Teljes küldetés", 1f,
        [
            new(0, 28, 1, 25, 100, "ship-1.png", false),
            new(30, 1, 2, 250, 500, "boss-1.png", true),
            new(32, 24, 1, 50, 150, "ship-2.png", false),
            new(58, 1, 4, 500, 1000, "boss-2.png", true),
            new(60, 22, 1, 100, 200, "ship-3.png", false),
            new(84, 1, 4, 1000, 2000, "boss-3.png", true),
        ]),
    ];

    public List<Arrival> Arrange(Stage stage, float difficulty, int levelIndex)
    {
        float pressure = levelIndex / (float)Math.Max(1, All.Count - 1);
        float shotCooldown = 2f * (1f - pressure * 0.28f);
        float bulletScale = 1f + pressure * 0.22f;
        bool shaped = levelIndex >= 3;
        bool mixed = levelIndex >= 4;
        var arrivals = new List<Arrival>();
        foreach (Group group in groups)
        {
            int count = group.Count;
            if (shaped && !group.Centered)
                count += (int)MathF.Round(group.Count * pressure * 0.5f);

            Formation formation = group.Centered || !shaped ? Formation.Random : Shape(levelIndex, group.Index);
            int waveSize = formation == Formation.Random ? 1 : WaveSize(formation);
            int waves = (count + waveSize - 1) / waveSize;
            float size = stage.Ship * group.Scale;
            for (int wave = 0; wave < waves; wave++)
            {
                int members = Math.Min(waveSize, count - wave * waveSize);
                int slot = group.Index + wave * (formation == Formation.Random ? 1 : 3);
                float yBase = -stage.Ship - slot * stage.Ship * 2.45f;
                for (int i = 0; i < members; i++)
                {
                    int n = wave * waveSize + i;
                    float x;
                    float yOffset;
                    if (group.Centered)
                    {
                        x = stage.Width / 2f - size / 2f;
                        yOffset = 0f;
                    }
                    else
                        Place(formation, i, members, stage, size, out x, out yOffset);
                    arrivals.Add(new Arrival
                    {
                        X = x,
                        Y = yBase + yOffset,
                        Size = size,
                        Pixels = Stage.Pixels(size),
                        Damage = group.Damage * difficulty,
                        MaxHp = group.MaxHp * difficulty,
                        Speed = stage.EnemySpeed * SpeedScale,
                        SpeedScale = SpeedScale,
                        Image = mixed && !group.Centered ? Mix(group.Image, levelIndex, n) : group.Image,
                        ShotCooldown = shotCooldown,
                        BulletSpeedScale = bulletScale,
                    });
                }
            }
        }

        return arrivals;
    }

    static Formation Shape(int levelIndex, int slot)
    {
        Formation[] shapes = [Formation.Line, Formation.Vee, Formation.Grid, Formation.Diamond, Formation.Ring];
        return shapes[(levelIndex + slot) % shapes.Length];
    }

    static int WaveSize(Formation formation) => formation switch
    {
        Formation.Diamond => 4,
        Formation.Ring or Formation.Grid => 6,
        _ => 5,
    };

    static string Mix(string image, int levelIndex, int n)
    {
        if (n % 3 == 0)
            return image;

        string[] small = ["ship-1.png", "ship-2.png", "ship-3.png"];
        return small[(levelIndex + n) % small.Length];
    }

    static void Place(Formation formation, int index, int count, Stage stage, float size, out float x, out float yOffset)
    {
        float ship = stage.Ship;
        float ox;
        float oy;
        switch (formation)
        {
            case Formation.Line:
                ox = (index - (count - 1) * 0.5f) * ship * 1.35f;
                oy = 0f;
                break;
            case Formation.Vee:
                int wing = (index + 1) / 2;
                int side = index == 0 ? 0 : index % 2 == 0 ? -1 : 1;
                ox = side * wing * ship * 1.15f;
                oy = -wing * ship * 0.85f;
                break;
            case Formation.Diamond:
                (ox, oy) = (index % 4) switch
                {
                    0 => (0f, ship * 0.35f),
                    1 => (-ship * 1.25f, -ship * 0.45f),
                    2 => (ship * 1.25f, -ship * 0.45f),
                    _ => (0f, -ship * 1.35f),
                };
                break;
            case Formation.Ring:
                float angle = -MathF.PI * 0.5f + index * MathF.Tau / Math.Max(1, count);
                ox = MathF.Cos(angle) * ship * 1.65f;
                oy = MathF.Sin(angle) * ship * 1.05f;
                break;
            case Formation.Grid:
                int cols = Math.Min(3, count);
                ox = (index % cols - (cols - 1) * 0.5f) * ship * 1.4f;
                oy = -(index / cols) * ship * 1.3f;
                break;
            default:
                x = stage.RandomX();
                yOffset = 0f;
                return;
        }

        float reach = stage.Width * 0.5f - size;
        float limit = MathF.Max(MathF.Abs(ox), 1f);
        if (limit > reach)
            ox *= reach / limit;

        x = Math.Clamp(stage.Width * 0.5f + ox - size * 0.5f, ship, Math.Max(ship, stage.Width - size - ship));
        yOffset = oy;
    }

    enum Formation
    {
        Random,
        Line,
        Vee,
        Diamond,
        Ring,
        Grid,
    }

    readonly record struct Group(int Index, int Count, float Scale, float Damage, float MaxHp, string Image, bool Centered);
}

sealed class Arrival
{
    public float X;
    public float Y;
    public float Size;
    public int Pixels;
    public float Damage;
    public float MaxHp;
    public float Speed;
    public float SpeedScale;
    public float ShotCooldown = 2f;
    public float BulletSpeedScale = 1f;
    public string Image = "";
}
