namespace AsztroFenyegetes;

enum Drop
{
    Airhorn,
    Doritos,
    Dew,
    Illuminati,
    Sanic,
    FrogWeed,
    Weed,
}

sealed class DropInfo
{
    public string Sprite = "";
    public string? Mark;
    public float Seconds = 6f;
    public float Shake;
    public float Enemy = 1f;
    public float Player = 1f;
    public float Scroll = 1f;
    public float Zoom;
    public float Roll;
    public string? Track;
    public float TrackSeconds = 12f;
    public string[] Words = [];
    public Color Tint = Color.White;
}

static class DropCatalog
{
    public static DropInfo Get(Drop drop) => table[drop];

    static readonly Dictionary<Drop, DropInfo> table = new()
    {
        [Drop.Airhorn] = new()
        {
            Sprite = "mlg/airhorn.png",
            Seconds = 6f,
            Shake = 0.48f,
            Enemy = 1.15f,
            Scroll = 1.2f,
            Zoom = 0.02f,
            Track = "airhorn.mp3",
            TrackSeconds = 2.97f,
            Words = ["AIRHORN", "MLG"],
            Tint = new Color(255, 50, 40, 255),
        },
        [Drop.Doritos] = new()
        {
            Sprite = "mlg/doritos.png",
            Mark = "mlg/doritos-logo.png",
            Seconds = 18f,
            Shake = 0.95f,
            Enemy = 1.75f,
            Player = 1.1f,
            Scroll = 1.5f,
            Zoom = 0.08f,
            Roll = 5f,
            Track = "doritos.mp3",
            TrackSeconds = 7.47f,
            Words = ["DROP THE BASS", "DORITOS"],
            Tint = new Color(255, 140, 20, 255),
        },
        [Drop.Dew] = new()
        {
            Sprite = "mlg/dew.png",
            Mark = "mlg/dew-logo.png",
            Seconds = 16f,
            Shake = 0.82f,
            Enemy = 2.05f,
            Player = 1.45f,
            Scroll = 1.75f,
            Zoom = 0.06f,
            Roll = 3f,
            Track = "dew.mp3",
            TrackSeconds = 6.31f,
            Words = ["TURN DOWN", "DEW"],
            Tint = new Color(40, 220, 60, 255),
        },
        [Drop.Illuminati] = new()
        {
            Sprite = "mlg/illuminati.png",
            Seconds = 13f,
            Shake = 0.7f,
            Enemy = 1.4f,
            Scroll = 1.3f,
            Zoom = 0.05f,
            Roll = 16f,
            Track = "illuminati.mp3",
            TrackSeconds = 13.26f,
            Words = ["ILLUMINATI", "WOMBO COMBO"],
            Tint = new Color(70, 255, 90, 255),
        },
        [Drop.Sanic] = new()
        {
            Sprite = "mlg/sanic.png",
            Seconds = 8f,
            Shake = 0.28f,
            Enemy = 2.6f,
            Player = 1.85f,
            Scroll = 2.35f,
            Track = "sanic.mp3",
            TrackSeconds = 17.14f,
            Words = ["SANIC", "GOTTA GO", "WOW"],
            Tint = new Color(40, 140, 255, 255),
        },
        [Drop.FrogWeed] = new()
        {
            Sprite = "mlg/frog-weed.png",
            Seconds = 15f,
            Shake = 0.34f,
            Enemy = 0.85f,
            Player = 0.9f,
            Scroll = 0.8f,
            Track = "frog.mp3",
            TrackSeconds = 14.44f,
            Words = ["DAMN SON", "NICE MEMES"],
            Tint = new Color(180, 40, 255, 255),
        },
        [Drop.Weed] = new()
        {
            Sprite = "mlg/weed.png",
            Mark = "mlg/joint.png",
            Seconds = 4f,
            Shake = 0.2f,
            Enemy = 0.75f,
            Player = 0.85f,
            Scroll = 0.72f,
            Zoom = 0.02f,
            Track = "weed.mp3",
            TrackSeconds = 2.50f,
            Words = ["SMOKE WEED EVERY DAY"],
            Tint = new Color(64, 170, 48, 255),
        },
    };
}

sealed class Pickup
{
    public Drop Kind { get; }
    public float X;
    public float Y;
    public float Speed;
    public int Width { get; private set; }
    public int Height { get; private set; }
    public Sprite Sprite { get; private set; }
    readonly float phase;
    float sway;
    readonly float tumble;
    readonly float bob;
    readonly float spinRate;
    readonly float direction;
    float limit;

    public float ShownX => Math.Clamp(X + MathF.Sin(Y * bob + phase) * sway, 0, Math.Max(0, limit - Width));

    Pickup(Stage stage, Assets assets, Drop kind, float speed)
    {
        Kind = kind;
        Speed = speed * (0.82f + Random.Shared.NextSingle() * 0.36f);
        phase = Random.Shared.NextSingle() * MathF.Tau;
        direction = Random.Shared.Next(2) == 0 ? -1f : 1f;
        sway = stage.Ship * kind switch
        {
            Drop.Sanic => 1.55f,
            Drop.Dew => 1.05f,
            Drop.Doritos => 0.7f,
            Drop.Illuminati => 0.45f,
            Drop.FrogWeed => 0.9f,
            Drop.Weed => 0.6f,
            _ => 0.35f,
        } * (0.75f + Random.Shared.NextSingle() * 0.5f);
        bob = kind switch
        {
            Drop.Sanic => 0.012f,
            Drop.Dew => 0.02f,
            Drop.Doritos => 0.008f,
            Drop.Illuminati => 0.03f,
            Drop.FrogWeed => 0.016f,
            Drop.Weed => 0.01f,
            _ => 0.024f,
        };
        tumble = kind switch
        {
            Drop.Sanic => 8f,
            Drop.Airhorn => 22f,
            Drop.FrogWeed => 14f,
            Drop.Weed => 9f,
            _ => 6f,
        } * (0.7f + Random.Shared.NextSingle() * 0.6f);
        spinRate = kind switch
        {
            Drop.Doritos => 0.42f,
            Drop.Dew => 0.18f,
            Drop.Illuminati => 0.55f,
            Drop.Sanic => 0.05f,
            Drop.FrogWeed => 0.1f,
            Drop.Weed => 0.14f,
            _ => 0.22f,
        };
        limit = stage.Width;
        Sprite = assets.Sprites.GetFitted(DropCatalog.Get(kind).Sprite, Stage.Pixels(stage.Ship * 1.2f));
        Width = Sprite.Texture.Width;
        Height = Sprite.Texture.Height;
    }

    public void Refit(Stage stage, Assets assets, float scale)
    {
        X *= scale;
        Y *= scale;
        Speed *= scale;
        sway *= scale;
        limit = stage.Width;
        Sprite = assets.Sprites.GetFitted(DropCatalog.Get(Kind).Sprite, Stage.Pixels(stage.Ship * 1.2f));
        Width = Sprite.Texture.Width;
        Height = Sprite.Texture.Height;
    }

    public static List<Pickup> Scatter(Stage stage, Assets assets, IReadOnlyList<Arrival> arrivals, float speedScale)
    {
        var list = new List<Pickup>();
        if (arrivals.Count == 0)
            return list;

        Drop[] kinds = Enum.GetValues<Drop>();
        int stride = Math.Clamp(arrivals.Count / 12, 2, 3);
        int spawned = 0;
        for (int i = 1; i < arrivals.Count; i += stride)
        {
            Drop kind = kinds[spawned % kinds.Length];
            spawned++;
            var pickup = new Pickup(stage, assets, kind, stage.EnemySpeed * speedScale);
            pickup.X = Math.Clamp(stage.RandomX(), 0, Math.Max(0, stage.Width - pickup.Width));
            pickup.Y = arrivals[i].Y - stage.Ship;
            list.Add(pickup);
        }

        return list;
    }

    public void Update(float dt) => Y += Speed * dt;

    public void Draw()
    {
        float x = ShownX;
        float rotation = direction * (Y * spinRate + tumble * MathF.Sin(Y * bob + phase));
        Sprite.Draw(x + Width / 2f, Y + Height / 2f, Width, Height, rotation, Color.White);
    }

    public bool Hits(Bullet bullet) => bullet.Hits(ShownX, Y, Width, Height, Sprite.Mask);

    public bool Touches(Player player)
    {
        float x = ShownX;
        if (player.X >= x + Width || player.X + player.Width <= x || player.Y >= Y + Height || player.Y + player.Height <= Y)
            return false;

        return player.Sprite.Mask.Overlaps((int)player.X, (int)player.Y, Sprite.Mask, (int)x, (int)Y);
    }
}
