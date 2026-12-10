namespace AsztroFenyegetes;

enum BulletOwner
{
    Player,
    Enemy,
}

struct Bullet
{
    public float X;
    public float Y;
    public int Width;
    public int Height;
    public float Speed;
    public float Direction;
    public BulletOwner Owner;
    public float Damage;
    public float Drift;
    public float DrawScale;
    public int PierceId;
    public Color Tint;
    public Sprite Sprite;

    public Bullet(float x, float y, int width, int height, float speed, float direction, BulletOwner owner, float damage, Sprite sprite)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Speed = speed;
        Direction = direction;
        Owner = owner;
        Damage = damage;
        Tint = Color.White;
        Sprite = sprite;
    }

    public readonly void Draw()
    {
        float scale = DrawScale > 0f ? DrawScale : 1f;
        if (Drift == 0f && scale == 1f)
        {
            Sprite.Draw(X, Y, Tint);
            return;
        }

        float degrees = Drift == 0f ? 0f : MathF.Atan2(Drift, Speed) * (180f / MathF.PI);
        Sprite.Draw(X + Width / 2f, Y + Height / 2f, Width * scale, Height * scale, degrees, Tint);
    }

    public readonly bool Hits(float otherX, float otherY, int otherWidth, int otherHeight, Mask otherMask)
    {
        if (X >= otherX + otherWidth || X + Width <= otherX || Y >= otherY + otherHeight || Y + Height <= otherY)
            return false;

        return Sprite.Mask.Overlaps(
            (int)MathF.Round(X),
            (int)MathF.Round(Y),
            otherMask,
            (int)MathF.Round(otherX),
            (int)MathF.Round(otherY));
    }
}
