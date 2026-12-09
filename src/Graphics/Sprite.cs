namespace AsztroFenyegetes;

sealed class Sprite
{
    public Texture2D Texture { get; }
    public Mask Mask { get; }
    readonly Rectangle source;

    Sprite(Texture2D texture, Mask mask)
    {
        Texture = texture;
        Mask = mask;
        source = new Rectangle(0, 0, texture.Width, texture.Height);
    }

    public static Sprite Load(string path, int width, int height)
    {
        Image image = LoadImage(path);
        if (!IsImageValid(image))
            throw new InvalidOperationException($"Could not decode image '{path}'.");

        try
        {
            ImageResizeNN(ref image, width, height);
            Texture2D texture = LoadTextureFromImage(image);
            SetTextureFilter(texture, TextureFilter.Point);
            return new Sprite(texture, Mask.FromImage(image));
        }
        finally
        {
            UnloadImage(image);
        }
    }

    public static Sprite LoadFitted(string path, int maxSize)
    {
        Image image = LoadImage(path);
        if (!IsImageValid(image))
            throw new InvalidOperationException($"Could not decode image '{path}'.");

        try
        {
            float longest = Math.Max(image.Width, image.Height);
            float scale = maxSize / Math.Max(1f, longest);
            int width = Math.Max(1, (int)(image.Width * scale));
            int height = Math.Max(1, (int)(image.Height * scale));
            ImageResizeNN(ref image, width, height);
            Texture2D texture = LoadTextureFromImage(image);
            SetTextureFilter(texture, TextureFilter.Bilinear);
            return new Sprite(texture, Mask.FromImage(image));
        }
        finally
        {
            UnloadImage(image);
        }
    }

    public void Draw(float x, float y)
    {
        Draw(x, y, Color.White);
    }

    public void Draw(float x, float y, Color tint)
    {
        var dest = new Rectangle(x, y, source.Width, source.Height);
        DrawTexturePro(Texture, source, dest, Vector2.Zero, 0, tint);
    }

    public void Draw(float centerX, float centerY, float width, float height, float rotation, Color tint)
    {
        var dest = new Rectangle(centerX, centerY, width, height);
        DrawTexturePro(Texture, source, dest, new Vector2(width / 2f, height / 2f), rotation, tint);
    }
}

sealed class SpriteCache
{
    readonly Dictionary<(string file, int width, int height), Sprite> cache = new();
    readonly Dictionary<(string file, int maxSize), Sprite> fitted = new();
    readonly string directory;

    public SpriteCache(string directory)
    {
        this.directory = directory;
    }

    public Sprite Get(string file, int width, int height)
    {
        var key = (file, width, height);
        if (cache.TryGetValue(key, out Sprite? sprite))
            return sprite;

        sprite = Sprite.Load(Path.Combine(directory, file), width, height);
        cache[key] = sprite;
        return sprite;
    }

    public Sprite GetFitted(string file, int maxSize)
    {
        var key = (file, maxSize);
        if (fitted.TryGetValue(key, out Sprite? sprite))
            return sprite;

        sprite = Sprite.LoadFitted(Path.Combine(directory, file), maxSize);
        fitted[key] = sprite;
        return sprite;
    }

    public void Unload()
    {
        foreach (Sprite sprite in cache.Values)
            UnloadTexture(sprite.Texture);
        foreach (Sprite sprite in fitted.Values)
            UnloadTexture(sprite.Texture);
        cache.Clear();
        fitted.Clear();
    }
}
