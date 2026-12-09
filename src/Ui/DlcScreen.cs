namespace AsztroFenyegetes;

enum DlcAction
{
    None,
    Back,
}

sealed class DlcScreen
{
    public int Selected;
    UiFrame frame = null!;
    bool fromPointer;
    int pointed = -1;

    public void Layout(Stage stage)
    {
        frame = UiFrame.Create(stage, 2, separateLast: true);
    }

    public DlcAction Update(GameSettings settings)
    {
        Selected = Math.Clamp(Selected, 0, 1);
        if (IsKeyPressed(KeyboardKey.Escape))
        {
            UiSfx.PlayBack();
            return DlcAction.Back;
        }

        int before = Selected;
        bool steered = IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.W)
            || IsKeyPressed(KeyboardKey.Down) || IsKeyPressed(KeyboardKey.S);
        if (steered)
        {
            fromPointer = false;
            Selected = 1 - Selected;
        }

        Vector2 mouse = GetMousePosition();
        int over = -1;
        for (int i = 0; i < frame.Buttons.Length; i++)
        {
            if (CheckCollisionPointRec(mouse, frame.Buttons[i]))
                over = i;
        }

        bool entered = !steered && over >= 0 && over != pointed;
        pointed = over;
        if (over >= 0 && !steered)
        {
            fromPointer = true;
            Selected = over;
        }

        bool shown = over >= 0 || !fromPointer;
        bool horizontal = shown && (IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.Right)
            || IsKeyPressed(KeyboardKey.A) || IsKeyPressed(KeyboardKey.D));
        bool activate = shown && (IsKeyPressed(KeyboardKey.Enter) || IsKeyPressed(KeyboardKey.Space)
            || (IsMouseButtonPressed(MouseButton.Left) && over == Selected));
        if (!horizontal && !activate)
        {
            if (entered || Selected != before)
                UiSfx.PlayMove();
            return DlcAction.None;
        }

        if (Selected == 1)
        {
            if (activate)
                UiSfx.PlayConfirm();
            return activate ? DlcAction.Back : DlcAction.None;
        }

        UiSfx.PlayConfirm();
        settings.Mlg = !settings.Mlg;
        return DlcAction.None;
    }

    public void Draw(Glyphs font, GameSettings settings)
    {
        frame.DrawChrome(font, settings.Mlg ? "MLG DLC" : "DLC", 230, Color.White);
        Vector2 mouse = GetMousePosition();
        int over = -1;
        for (int i = 0; i < frame.Buttons.Length; i++)
        {
            if (CheckCollisionPointRec(mouse, frame.Buttons[i]))
                over = i;
        }

        bool Hot(int index) => fromPointer ? index == over : index == Selected;
        Ui.Setting(frame.Buttons[0], "MLG DLC", settings.Mlg ? "Be" : "Ki", font, frame.BodySize, Hot(0));
        Ui.Button(frame.Buttons[1], "Vissza", font, frame.BodySize, Hot(1));
        frame.DrawHint(font, "Bekapcsolva tárgyak potyognak a pályán");
    }
}
