namespace AsztroFenyegetes;

// A pixel is solid when its alpha is above 127, matching pygame.mask.from_surface.
sealed class Mask
{
    public int Width { get; }
    public int Height { get; }
    readonly bool[] solid;

    Mask(int width, int height, bool[] solid)
    {
        Width = width;
        Height = height;
        this.solid = solid;
    }

    public static unsafe Mask FromImage(Image image)
    {
        int width = image.Width;
        int height = image.Height;
        int count = width * height;
        var solid = new bool[count];
        Color* colors = LoadImageColors(image);
        if (colors == null)
            throw new InvalidOperationException("Could not read image pixels for a hit mask.");

        try
        {
            for (int i = 0; i < count; i++)
                solid[i] = colors[i].A > 127;
        }
        finally
        {
            UnloadImageColors(colors);
        }

        return new Mask(width, height, solid);
    }

    public bool Solid(int x, int y)
    {
        return x >= 0 && y >= 0 && x < Width && y < Height && solid[y * Width + x];
    }

    public Mask Fit(int width, int height)
    {
        width = Math.Max(1, width);
        height = Math.Max(1, height);
        if (width == Width && height == Height)
            return this;

        var bits = new bool[width * height];
        for (int y = 0; y < height; y++)
        {
            int top = y * Height / height;
            int bottom = Math.Max(top + 1, (y + 1) * Height / height);
            for (int x = 0; x < width; x++)
            {
                int left = x * Width / width;
                int right = Math.Max(left + 1, (x + 1) * Width / width);
                bool on = false;
                for (int sy = top; sy < bottom && !on; sy++)
                {
                    int row = sy * Width;
                    for (int sx = left; sx < right; sx++)
                    {
                        if (!solid[row + sx])
                            continue;
                        on = true;
                        break;
                    }
                }

                bits[y * width + x] = on;
            }
        }

        return new Mask(width, height, bits);
    }

    public bool Overlaps(int x, int y, Mask other, int otherX, int otherY)
    {
        int offsetX = otherX - x;
        int offsetY = otherY - y;
        int x1 = Math.Max(0, offsetX);
        int y1 = Math.Max(0, offsetY);
        int x2 = Math.Min(Width, offsetX + other.Width);
        int y2 = Math.Min(Height, offsetY + other.Height);

        for (int py = y1; py < y2; py++)
        {
            int row = py * Width;
            int otherRow = (py - offsetY) * other.Width;
            for (int px = x1; px < x2; px++)
            {
                if (solid[row + px] && other.solid[otherRow + (px - offsetX)])
                    return true;
            }
        }

        return false;
    }
}
