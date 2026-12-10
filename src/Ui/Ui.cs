namespace AsztroFenyegetes;

static class UiSfx
{
    public static Action? Move;
    public static Action? MoveSoft;
    public static Action? Confirm;
    public static Action? Back;
    public static Action? Pause;
    public static Action? Short;
    static double moveSoftAt;

    public static void PlayMove() => Move?.Invoke();

    public static void PlayMoveSoft()
    {
        double now = GetTime();
        if (now - moveSoftAt < 0.07)
            return;

        moveSoftAt = now;
        MoveSoft?.Invoke();
    }

    public static void PlayConfirm() => Confirm?.Invoke();

    public static void PlayBack() => Back?.Invoke();

    public static void PlayPause() => Pause?.Invoke();

    public static void PlayShort() => Short?.Invoke();
}

static class Ui
{
    public static void Text(Glyphs font, string text, float centerX, float centerY, float size, Color color)
    {
        float spacing = Spacing(size);
        Font face = font.For(size);
        Vector2 measured = MeasureTextEx(face, text, size, spacing);
        DrawTextEx(face, text, new Vector2(centerX - measured.X / 2f, centerY - measured.Y / 2f), size, spacing, color);
    }

    public static void Rainbow(Glyphs font, string text, float x, float y, float size, float phase)
    {
        float spacing = Spacing(size);
        Font face = font.For(size);
        float width = MeasureTextEx(face, text, size, spacing).X;
        int strips = Math.Max(8, (int)MathF.Ceiling(width / 2f));
        int screenH = Math.Max(1, GetScreenHeight());
        for (int i = 0; i < strips; i++)
        {
            float t = (i + 0.5f) / strips;
            int left = (int)MathF.Floor(x + width * i / strips);
            int right = (int)MathF.Ceiling(x + width * (i + 1) / strips);
            BeginScissorMode(left, 0, Math.Max(1, right - left), screenH);
            DrawTextEx(face, text, new Vector2(x, y), size, spacing, Hue(t + phase));
            EndScissorMode();
        }
    }

    static Color Hue(float t)
    {
        t = (t % 1f + 1f) % 1f;
        float h = t * 6f;
        int band = (int)h;
        float f = h - band;
        float q = 1f - f;
        float r = 0f;
        float g = 0f;
        float b = 0f;
        switch (band)
        {
            case 0: r = 1f; g = f; break;
            case 1: r = q; g = 1f; break;
            case 2: g = 1f; b = f; break;
            case 3: g = q; b = 1f; break;
            case 4: r = f; b = 1f; break;
            default: r = 1f; b = q; break;
        }

        return new Color((int)(r * 255f), (int)(g * 255f), (int)(b * 255f), 255);
    }

    public static void TextIn(Glyphs font, string text, Rectangle bounds, float size, Color color)
    {
        Text(font, text, bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f, Fit(font, text, size, bounds.Width - size), color);
    }

    public static float Fit(Glyphs font, string text, float size, float maxWidth)
    {
        float spacing = Spacing(size);
        float width = MeasureTextEx(font.For(size), text, size, spacing).X;
        return width > maxWidth && width > 0 ? size * maxWidth / width : size;
    }

    public static float Spacing(float size) => MathF.Max(1f, size * 0.035f);

    public static void Backdrop(byte veil)
    {
        DrawRectangle(0, 0, GetScreenWidth(), GetScreenHeight(), new Color(8, 10, 14, (int)veil));
    }

    public static void Button(Rectangle bounds, string label, Glyphs font, float size, bool selected)
    {
        Button(bounds, label, font, size, selected, selected ? ButtonKind.Solid : ButtonKind.Ghost);
    }

    public static void Button(Rectangle bounds, string label, Glyphs font, float size, bool selected, ButtonKind kind)
    {
        const float round = 0.46f;
        if (kind == ButtonKind.Text)
        {
            TextIn(font, label, bounds, size, selected ? Color.White : new Color(196, 204, 216, 170));
            return;
        }

        if (kind == ButtonKind.Locked)
        {
            DrawRectangleRoundedLinesEx(bounds, round, 16, 1.25f, new Color(170, 176, 186, selected ? 80 : 36));
            TextIn(font, label, bounds, size, new Color(150, 156, 166, selected ? 150 : 88));
            return;
        }

        if (kind == ButtonKind.Solid)
            DrawRectangleRounded(bounds, round, 16, selected ? new Color(236, 240, 246, 255) : new Color(236, 240, 246, 230));
        else
            DrawRectangleRoundedLinesEx(bounds, round, 16, 1.25f, selected ? new Color(236, 240, 246, 230) : new Color(220, 226, 234, 70));

        TextIn(font, label, bounds, size, kind == ButtonKind.Solid ? new Color(16, 18, 22, 255) : Color.White);
    }

    public static void Setting(Rectangle bounds, string label, string value, Glyphs font, float size, bool selected)
    {
        if (selected)
            DrawRectangleRounded(bounds, 0.46f, 16, new Color(236, 240, 246, 42));

        float spacing = Spacing(size);
        float pad = bounds.Height * 0.42f;
        Font face = font.For(size);
        Vector2 labelSize = MeasureTextEx(face, label, size, spacing);
        float room = bounds.Width - pad * 2.4f - labelSize.X;
        float valueSizePx = MeasureTextEx(face, value, size, spacing).X;
        float valueSize = valueSizePx > room && valueSizePx > 0f ? size * room / valueSizePx : size;
        Vector2 measured = MeasureTextEx(face, value, valueSize, Spacing(valueSize));
        float y = bounds.Y + (bounds.Height - labelSize.Y) / 2f;
        DrawTextEx(face, label, new Vector2(bounds.X + pad, y), size, spacing, Color.White);
        DrawTextEx(face, value, new Vector2(bounds.X + bounds.Width - pad - measured.X, bounds.Y + (bounds.Height - measured.Y) / 2f), valueSize, Spacing(valueSize), new Color(176, 186, 202, 220));
    }

    public static void Hud(Glyphs font, string text, Stage stage)
    {
        float size = Math.Clamp(stage.Height * 0.026f, 16f, 28f);
        float spacing = Spacing(size);
        Font face = font.For(size);
        Vector2 measured = MeasureTextEx(face, text, size, spacing);
        float padX = size * 0.85f;
        float padY = size * 0.38f;
        var chip = new Rectangle(
            stage.Width / 2f - measured.X / 2f - padX,
            stage.Height * 0.028f,
            measured.X + padX * 2f,
            measured.Y + padY * 2f);
        DrawRectangleRounded(chip, 0.35f, 8, new Color(16, 20, 28, 120));
        DrawTextEx(face, text, new Vector2(chip.X + padX, chip.Y + padY), size, spacing, new Color(230, 234, 240, 230));
    }
}

enum ButtonKind
{
    Solid,
    Ghost,
    Text,
    Locked,
}

sealed class UiFrame
{
    public Rectangle Panel { get; }
    public Rectangle[] Buttons { get; }
    public float TitleSize { get; }
    public float BodySize { get; }
    public float HintSize { get; }
    public float TitleY { get; }

    UiFrame(Rectangle panel, Rectangle[] buttons, float titleSize, float bodySize, float hintSize, float titleY)
    {
        Panel = panel;
        Buttons = buttons;
        TitleSize = titleSize;
        BodySize = bodySize;
        HintSize = hintSize;
        TitleY = titleY;
    }

    public static int RowsThatFit(Stage stage)
    {
        float buttonH = Math.Clamp(stage.Height * 0.072f, 50f, 68f);
        float gap = buttonH * 0.22f;
        int rows = (int)((stage.Height - buttonH * 3.4f) / (buttonH + gap));
        return Math.Clamp(rows, 4, 8);
    }

    public static UiFrame Create(Stage stage, int buttonCount, bool separateLast)
    {
        float buttonH = Math.Clamp(stage.Height * 0.072f, 50f, 68f);
        float buttonW = Math.Clamp(stage.Width * 0.24f, 250f, 360f);
        float gap = buttonH * 0.22f;
        float pad = buttonH * 0.72f;
        float titleSize = buttonH * 0.72f;
        float bodySize = buttonH * 0.38f;
        float hintSize = buttonH * 0.28f;
        float titleBlock = titleSize * 1.45f;
        float extra = separateLast && buttonCount > 1 ? buttonH * 0.38f : 0f;
        float innerH = titleBlock + buttonH * 0.28f + buttonCount * buttonH + Math.Max(0, buttonCount - 1) * gap + extra;
        float panelW = buttonW + pad * 2f;
        float panelH = innerH + pad * 1.35f;
        float panelX = (stage.Width - panelW) / 2f;
        float panelY = (stage.Height - panelH) / 2f - hintSize * 0.4f;
        var buttons = new Rectangle[buttonCount];
        float y = panelY + pad + titleBlock;
        for (int i = 0; i < buttonCount; i++)
        {
            if (separateLast && i == buttonCount - 1)
                y += extra;
            buttons[i] = new Rectangle(panelX + pad, y, buttonW, buttonH);
            y += buttonH + gap;
        }

        return new UiFrame(new Rectangle(panelX, panelY, panelW, panelH), buttons, titleSize, bodySize, hintSize, panelY + pad + titleSize * 0.15f);
    }

    public void DrawChrome(Glyphs font, string title, byte veil, Color titleColor)
    {
        Ui.Backdrop(veil);
        Ui.Text(font, title, Panel.X + Panel.Width / 2f, TitleY + TitleSize / 2f, TitleSize, titleColor);
    }

    public void DrawHint(Glyphs font, string hint)
    {
        Ui.Text(font, hint, Panel.X + Panel.Width / 2f, Panel.Y + Panel.Height + HintSize, HintSize, new Color(186, 194, 206, 150));
    }
}

sealed class MenuList
{
    public int Selected;
    readonly string[] labels;
    bool fromPointer;
    int pointed = -1;
    readonly UiFrame frame;
    readonly bool scrolling;
    int scroll;

    public MenuList(Stage stage, params string[] labels)
    {
        this.labels = labels;
        int visible = Math.Min(labels.Length, UiFrame.RowsThatFit(stage));
        scrolling = visible < labels.Length;
        frame = UiFrame.Create(stage, visible, separateLast: !scrolling);
    }

    public int Update()
    {
        int before = Selected;
        bool steered = IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.W)
            || IsKeyPressed(KeyboardKey.Down) || IsKeyPressed(KeyboardKey.S);
        if (steered)
        {
            fromPointer = false;
            if (IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.W))
                Selected = (Selected + labels.Length - 1) % labels.Length;
            if (IsKeyPressed(KeyboardKey.Down) || IsKeyPressed(KeyboardKey.S))
                Selected = (Selected + 1) % labels.Length;
        }

        int wheel = 0;
        if (scrolling)
        {
            wheel = (int)MathF.Round(GetMouseWheelMove());
            if (wheel != 0)
            {
                int maxScroll = Math.Max(0, labels.Length - frame.Buttons.Length);
                scroll = Math.Clamp(scroll - wheel, 0, maxScroll);
            }
        }

        int hovered = Hovered();
        bool entered = !steered && hovered >= 0 && hovered != pointed;
        pointed = hovered;
        if (hovered >= 0 && !steered)
        {
            fromPointer = true;
            Selected = hovered;
        }
        else if (wheel != 0)
        {
            fromPointer = false;
            int last = Math.Min(labels.Length, scroll + frame.Buttons.Length) - 1;
            Selected = Math.Clamp(Selected, scroll, Math.Max(scroll, last));
        }
        else if (!fromPointer)
            Reveal();

        bool key = (IsKeyPressed(KeyboardKey.Enter) || IsKeyPressed(KeyboardKey.Space)) && (hovered >= 0 || !fromPointer);
        bool click = IsMouseButtonPressed(MouseButton.Left) && hovered == Selected && hovered >= 0;
        if (key || click)
            UiSfx.PlayConfirm();
        else if (entered || Selected != before)
            UiSfx.PlayMove();
        return key || click ? Selected : -1;
    }

    public void Draw(Glyphs font, string title, string? hint = null, byte veil = 145, Color? titleColor = null)
    {
        frame.DrawChrome(font, title, veil, titleColor ?? new Color(232, 238, 248, 255));
        int over = Hovered();
        for (int slot = 0; slot < frame.Buttons.Length; slot++)
        {
            int index = scroll + slot;
            if (index >= labels.Length)
                break;
            bool on = fromPointer ? index == over : index == Selected;
            Ui.Button(frame.Buttons[slot], labels[index], font, frame.BodySize, on, on ? ButtonKind.Solid : ButtonKind.Text);
        }

        if (hint != null)
            frame.DrawHint(font, hint);
        else if (scrolling)
            frame.DrawHint(font, $"{scroll + 1}-{Math.Min(scroll + frame.Buttons.Length, labels.Length)} / {labels.Length}");
    }

    int Hovered()
    {
        Vector2 mouse = GetMousePosition();
        for (int slot = 0; slot < frame.Buttons.Length; slot++)
        {
            int index = scroll + slot;
            if (index < labels.Length && CheckCollisionPointRec(mouse, frame.Buttons[slot]))
                return index;
        }

        return -1;
    }

    public bool PointerOverControl() => Hovered() >= 0;

    void Reveal()
    {
        if (Selected < scroll)
            scroll = Selected;
        else if (Selected >= scroll + frame.Buttons.Length)
            scroll = Selected - frame.Buttons.Length + 1;
    }
}

sealed class HomeMenu
{
    public int Selected;
    readonly Rectangle play;
    readonly Rectangle shop;
    readonly Rectangle gear;
    readonly Rectangle settings;
    readonly Rectangle dlc;
    readonly Rectangle exit;
    int pointed = -1;
    readonly float titleSize;
    readonly float subtitleSize;
    readonly float bodySize;
    readonly float navSize;
    readonly float titleY;
    readonly float subtitleY;
    readonly float centerX;
    bool fromPointer;

    public HomeMenu(Stage stage)
    {
        float height = stage.Height;
        float width = stage.Width;
        float buttonH = Math.Clamp(height * 0.072f, 50f, 68f);
        float buttonW = Math.Clamp(width * 0.24f, 250f, 360f);
        float gap = Math.Clamp(height * 0.014f, 10f, 16f);
        float x = (width - buttonW) / 2f;
        float y = height * 0.4f;
        play = new Rectangle(x, y, buttonW, buttonH);
        shop = new Rectangle(x, y + (buttonH + gap), buttonW, buttonH);
        gear = new Rectangle(x, y + (buttonH + gap) * 2f, buttonW, buttonH);
        settings = new Rectangle(x, y + (buttonH + gap) * 3f, buttonW, buttonH);
        titleSize = Math.Clamp(height * 0.052f, 34f, 62f);
        subtitleSize = titleSize * 0.34f;
        bodySize = buttonH * 0.34f;
        navSize = Math.Clamp(height * 0.022f, 15f, 20f);
        titleY = height * 0.2f;
        subtitleY = titleY + titleSize * 0.95f;
        centerX = width / 2f;

        float navY = height * 0.9f;
        float slot = Math.Clamp(width * 0.14f, 140f, 200f);
        float navGap = Math.Clamp(width * 0.04f, 28f, 64f);
        float navX = centerX - slot - navGap / 2f;
        float hitH = navSize * 2.6f;
        dlc = new Rectangle(navX, navY, slot, hitH);
        exit = new Rectangle(navX + slot + navGap, navY, slot, hitH);
    }

    public int Update()
    {
        int before = Selected;
        bool steered = IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.Right)
            || IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.Down)
            || IsKeyPressed(KeyboardKey.A) || IsKeyPressed(KeyboardKey.D)
            || IsKeyPressed(KeyboardKey.W) || IsKeyPressed(KeyboardKey.S);
        if (steered)
        {
            fromPointer = false;
            if (IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.A))
                Move(-1, horizontal: true);
            if (IsKeyPressed(KeyboardKey.Right) || IsKeyPressed(KeyboardKey.D))
                Move(1, horizontal: true);
            if (IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.W))
                Move(-1, horizontal: false);
            if (IsKeyPressed(KeyboardKey.Down) || IsKeyPressed(KeyboardKey.S))
                Move(1, horizontal: false);
        }

        int hovered = Hovered();
        bool entered = !steered && hovered >= 0 && hovered != pointed;
        pointed = hovered;
        if (hovered >= 0 && !steered)
        {
            fromPointer = true;
            Selected = hovered;
        }

        bool key = (IsKeyPressed(KeyboardKey.Enter) || IsKeyPressed(KeyboardKey.Space)) && (hovered >= 0 || !fromPointer);
        bool click = IsMouseButtonPressed(MouseButton.Left) && hovered == Selected && hovered >= 0;
        if (key || click)
            UiSfx.PlayConfirm();
        else if (entered || Selected != before)
            UiSfx.PlayMove();
        return key || click ? Selected : -1;
    }

    public void Draw(Glyphs font, string title, string subtitle)
    {
        Ui.Backdrop(230);
        DrawTitle(font, title);
        Ui.Text(font, subtitle, centerX, subtitleY, subtitleSize, new Color(196, 204, 216, 160));
        int over = Hovered();
        bool Hot(int index) => fromPointer ? index == over : index == Selected;
        Ui.Button(play, "Játék", font, bodySize, Hot(0), ButtonKind.Solid);
        Ui.Button(shop, "Bolt", font, bodySize, Hot(1), ButtonKind.Ghost);
        Ui.Button(gear, "Felszerelés", font, bodySize, Hot(2), ButtonKind.Ghost);
        Ui.Button(settings, "Beállítások", font, bodySize, Hot(3), ButtonKind.Ghost);
        Ui.Button(dlc, "DLC", font, navSize, Hot(4), ButtonKind.Text);
        Ui.Button(exit, "Kilépés", font, navSize, Hot(5), ButtonKind.Text);
    }

    void DrawTitle(Glyphs font, string title)
    {
        const string mark = "MLG";
        if (!title.StartsWith(mark, StringComparison.Ordinal))
        {
            Ui.Text(font, title, centerX, titleY, titleSize, Color.White);
            return;
        }

        string rest = title[mark.Length..];
        float spacing = Ui.Spacing(titleSize);
        Font face = font.For(titleSize);
        Vector2 full = MeasureTextEx(face, title, titleSize, spacing);
        float markW = MeasureTextEx(face, mark, titleSize, spacing).X;
        float x = centerX - full.X / 2f;
        float y = titleY - full.Y / 2f;
        Ui.Rainbow(font, mark, x, y, titleSize, (float)GetTime() * 0.18f);
        if (rest.Length > 0)
            DrawTextEx(face, rest, new Vector2(x + markW, y), titleSize, spacing, Color.White);
    }

    void Move(int direction, bool horizontal)
    {
        if (horizontal)
        {
            if (Selected == 4)
                Selected = direction > 0 ? 5 : 4;
            else if (Selected == 5)
                Selected = direction < 0 ? 4 : 5;
            return;
        }

        if (direction > 0)
        {
            Selected = Selected switch
            {
                4 or 5 => 0,
                _ => Selected + 1,
            };
            return;
        }

        Selected = Selected switch
        {
            0 => 4,
            4 or 5 => 3,
            _ => Selected - 1,
        };
    }

    int Hovered()
    {
        Vector2 mouse = GetMousePosition();
        if (CheckCollisionPointRec(mouse, play))
            return 0;
        if (CheckCollisionPointRec(mouse, shop))
            return 1;
        if (CheckCollisionPointRec(mouse, gear))
            return 2;
        if (CheckCollisionPointRec(mouse, settings))
            return 3;
        if (CheckCollisionPointRec(mouse, dlc))
            return 4;
        if (CheckCollisionPointRec(mouse, exit))
            return 5;
        return -1;
    }
}
