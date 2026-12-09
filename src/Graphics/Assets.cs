namespace AsztroFenyegetes;

sealed class Assets
{
    public SpriteCache Sprites { get; }
    public Glyphs Glyphs { get; }
    public Font Font => Glyphs.Small;
    public Sprite PlayerBullet { get; }
    public Sprite EnemyBullet { get; }
    public Clip Fire { get; }
    public Clip Explosion { get; }
    public Clip RocketAnim { get; }

    Assets(SpriteCache sprites, Glyphs glyphs, Sprite playerBullet, Sprite enemyBullet, Clip fire, Clip explosion, Clip rocketAnim)
    {
        Sprites = sprites;
        Glyphs = glyphs;
        PlayerBullet = playerBullet;
        EnemyBullet = enemyBullet;
        Fire = fire;
        Explosion = explosion;
        RocketAnim = rocketAnim;
    }

    public static Assets Load(Stage stage)
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "assets");
        var sprites = new SpriteCache(directory);
        string fontPath = Path.Combine(directory, "fonts", "Inter-Bold.ttf");
        int uiHeight = Math.Max(1, GetScreenHeight());
        int small = Math.Clamp((int)(uiHeight * 0.022f), 22, 32);
        int large = Math.Clamp((int)(uiHeight * 0.052f), 40, 68);
        Glyphs glyphs = new(LoadFont(fontPath, small), LoadFont(fontPath, large));

        string fx = Path.Combine(directory, "fx");
        return new Assets(
            sprites,
            glyphs,
            sprites.Get("player-bullet.png", stage.BulletWidth, stage.BulletHeight),
            sprites.Get("enemy-bullet.png", stage.BulletWidth, stage.BulletHeight),
            Clip.Load(Path.Combine(fx, "fire"), 10f),
            Clip.Load(Path.Combine(fx, "explosion"), 16f),
            Clip.Load(Path.Combine(fx, "rocket"), 10f));
    }

    public void Unload()
    {
        Sprites.Unload();
        Fire.Unload();
        Explosion.Unload();
        RocketAnim.Unload();
        Glyphs.Unload();
    }

    static Font LoadFont(string path, int fontSize)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Could not load font '{path}'.", path);

        int[] codepoints = Codepoints();
        Font font = LoadFontEx(path, fontSize, codepoints, codepoints.Length);
        if (!IsFontValid(font))
            throw new InvalidOperationException($"Could not load font '{path}'.");
        SetTextureFilter(font.Texture, TextureFilter.Bilinear);
        return font;
    }

    static int[] Codepoints()
    {
        var codes = new int[256 - 32 + 4];
        int count = 0;
        for (int code = 32; code <= 255; code++)
            codes[count++] = code;
        codes[count++] = 0x0150;
        codes[count++] = 0x0151;
        codes[count++] = 0x0170;
        codes[count++] = 0x0171;
        return codes;
    }
}

sealed class Glyphs
{
    public Font Small { get; }
    public Font Large { get; }

    public Glyphs(Font small, Font large)
    {
        Small = small;
        Large = large;
    }

    public Font For(float size) => size >= 30f ? Large : Small;

    public void Unload()
    {
        if (IsFontValid(Small))
            UnloadFont(Small);
        if (IsFontValid(Large))
            UnloadFont(Large);
    }
}
