namespace AsztroFenyegetes;

sealed class HealthBar
{
    static readonly Color Green = new(0, 128, 0, 255);
    static readonly Color Yellow = new(255, 255, 0, 255);
    static readonly Color Red = new(255, 0, 0, 255);
    static readonly Color Track = new(105, 105, 105, 255);

    public float X;
    public float Y;
    public float Width;
    public float Height;
    public float Hp;
    public float MaxHp;
    Color fill = Green;

    public HealthBar(float x, float y, float width, float height, float maxHp)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Hp = maxHp;
        MaxHp = maxHp;
    }

    public void Update()
    {
        fill = Hp > MaxHp * 0.5f ? Green
            : Hp > MaxHp * 0.25f ? Yellow
            : Red;
    }

    public void Draw()
    {
        float ratio = MaxHp <= 0 ? 0 : Math.Clamp(Hp / MaxHp, 0, 1);
        DrawRectangleRec(new Rectangle(X, Y, Width, Height), Track);
        DrawRectangleRec(new Rectangle(X, Y, Width * ratio, Height), fill);
    }
}
