namespace AsztroFenyegetes;

sealed class Stage
{
    public int Width { get; }
    public int Height { get; }
    public float Unit { get; }
    public float Ship => Unit;
    public int ShipPixels { get; }
    public float BaseSpeed { get; }
    public float EnemySpeed => BaseSpeed / 5f;
    public float BulletSpeed => BaseSpeed * 2f;
    public int BulletWidth { get; }
    public int BulletHeight { get; }
    public int FontSize { get; }
    readonly int spawnMinX;
    readonly int spawnMaxX;

    Stage(int width, int height)
    {
        Width = width;
        Height = height;
        Unit = width * 0.05f;
        ShipPixels = Pixels(Unit);
        BaseSpeed = 100f * width / 750f;
        BulletWidth = Pixels(Unit * 0.05f);
        BulletHeight = Pixels(Unit * 0.3f);
        FontSize = Pixels(Unit);
        spawnMinX = (int)(Unit * 2);
        spawnMaxX = Math.Max(spawnMinX, (int)(width - Unit * 3 - Unit / 15f * 2));
    }

    public static Stage Of(int width, int height) => new(Math.Max(1, width), Math.Max(1, height));

    public static Stage FromWindow() => Of(GetScreenWidth(), GetScreenHeight());

    public float RandomX() => Random.Shared.Next(spawnMinX, spawnMaxX + 1);

    public static int Pixels(float value) => Math.Max(1, (int)value);
}
