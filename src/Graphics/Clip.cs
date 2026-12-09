namespace AsztroFenyegetes;

sealed class Clip
{
    readonly Texture2D[] frames;
    public float Rate { get; }
    public Mask FrameMask { get; }
    public int FrameWidth => frames.Length == 0 ? 1 : frames[0].Width;
    public int FrameHeight => frames.Length == 0 ? 1 : frames[0].Height;

    Clip(Texture2D[] frames, float rate, Mask frameMask)
    {
        this.frames = frames;
        Rate = rate;
        FrameMask = frameMask;
    }

    public static Clip Load(string directory, float rate)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException($"Could not load animation '{directory}'.");

        string[] files = Directory.GetFiles(directory, "*.png").OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        if (files.Length == 0)
            throw new FileNotFoundException($"Could not load animation '{directory}'.");

        var frames = new Texture2D[files.Length];
        Mask? mask = null;
        for (int i = 0; i < files.Length; i++)
        {
            Image image = LoadImage(files[i]);
            if (!IsImageValid(image))
                throw new InvalidOperationException($"Could not decode image '{files[i]}'.");

            if (i == 0)
                mask = Mask.FromImage(image);
            frames[i] = LoadTextureFromImage(image);
            SetTextureFilter(frames[i], TextureFilter.Bilinear);
            UnloadImage(image);
        }

        return new Clip(frames, rate, mask!);
    }

    public void Draw(float centerX, float centerY, float width, float height, float time, float rotation, int alpha)
    {
        DrawFrame(centerX, centerY, width, height, FrameIndex(time, false), rotation, alpha);
    }

    public void DrawOnce(float centerX, float centerY, float width, float height, float progress, float rotation, int alpha)
    {
        DrawFrame(centerX, centerY, width, height, FrameIndex(progress, true), rotation, alpha);
    }

    public void Unload()
    {
        foreach (Texture2D frame in frames)
            UnloadTexture(frame);
    }

    void DrawFrame(float centerX, float centerY, float width, float height, int index, float rotation, int alpha)
    {
        Texture2D frame = frames[index];
        var source = new Rectangle(0, 0, frame.Width, frame.Height);
        var dest = new Rectangle(centerX, centerY, width, height);
        DrawTexturePro(frame, source, dest, new Vector2(width / 2f, height / 2f), rotation, new Color(255, 255, 255, alpha));
    }

    int FrameIndex(float time, bool once)
    {
        if (frames.Length == 1)
            return 0;
        if (once)
            return (int)(Math.Clamp(time, 0f, 0.999f) * frames.Length);

        int index = (int)(time * Rate) % frames.Length;
        return index < 0 ? index + frames.Length : index;
    }
}
