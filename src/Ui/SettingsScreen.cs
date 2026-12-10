namespace AsztroFenyegetes;

enum SettingsAction
{
    None,
    Back,
    DisplayChanged,
}

sealed class GameSettings
{
    public bool Fullscreen = true;
    public bool Mlg;
    public int Difficulty = 1;
    public int Shake = 2;
    public int Master = 80;
    public int Effects = 100;
    public int Music = 100;
    public int Ui = 100;
    public int WindowSize = -1;
    public int Fps;
    public bool ShowFps;
    public int Particles = 1;
    public static float Detail { get; private set; } = 1f;
    public readonly List<(int Width, int Height)> Modes = [];

    public (int Width, int Height) Window
    {
        get
        {
            if (Modes.Count == 0)
                return (1280, 720);

            var mode = Modes[Math.Clamp(WindowSize, 0, Modes.Count - 1)];
            return (mode.Width, mode.Height);
        }
    }

    public string WindowLabel
    {
        get
        {
            var mode = Window;
            return $"{mode.Width}×{mode.Height}";
        }
    }

    public (int Width, int Height) Output
    {
        get
        {
            if (Modes.Count == 0)
                return (1280, 720);

            int screenW = Math.Max(1, GetMonitorWidth(GetCurrentMonitor()));
            int screenH = Math.Max(1, GetMonitorHeight(GetCurrentMonitor()));
            (int Width, int Height) best = Modes[0];
            foreach ((int Width, int Height) mode in Modes)
            {
                if (mode.Width <= screenW - 80 && mode.Height <= screenH - 80)
                    best = mode;
            }

            return best;
        }
    }

    public void RefreshModes()
    {
        int chosen = WindowSize >= 0 && WindowSize < Modes.Count ? Modes[WindowSize].Width : -1;
        Modes.Clear();
        int monitor = GetCurrentMonitor();
        int screenW = Math.Max(1, GetMonitorWidth(monitor));
        int screenH = Math.Max(1, GetMonitorHeight(monitor));
        (int W, int H)[] presets = [(1280, 720), (1600, 900), (1920, 1080), (2560, 1440), (3840, 2160)];
        foreach ((int W, int H) preset in presets)
        {
            if (preset.W <= screenW && preset.H <= screenH)
                Modes.Add((preset.W, preset.H));
        }

        int fitH = Math.Min(screenH, screenW * 9 / 16) / 9 * 9;
        int fitW = fitH / 9 * 16;
        if (fitW >= 640 && fitH >= 360 && !Modes.Exists(mode => mode.Width == fitW && mode.Height == fitH))
            Modes.Add((fitW, fitH));

        Modes.Sort((a, b) => a.Width.CompareTo(b.Width));
        if (Modes.Count == 0)
            Modes.Add((1280, 720));

        int index = Modes.FindIndex(mode => mode.Width == chosen);
        WindowSize = index >= 0 ? index : Modes.Count - 1;
    }

    public float ShakeScale => ScaleOf(Shake);

    public float ParticleScale => Particles switch
    {
        0 => 0.45f,
        2 => 1.7f,
        _ => 1f,
    };

    public void PublishDetail() => Detail = ParticleScale;

    public static string ParticleName(int level) => level switch
    {
        0 => "Alacsony",
        2 => "Magas",
        _ => "Közepes",
    };

    public string ShakeName => NameOf(Shake);

    public string ShakeHint => HintOf(Shake);

    public static float ScaleOf(int shake) => shake switch
    {
        0 => 0f,
        1 => 0.45f,
        3 => 1.7f,
        4 => 2.5f,
        _ => 1f,
    };

    public static string NameOf(int shake) => shake switch
    {
        0 => "Ki",
        1 => "Enyhe",
        3 => "Durva",
        4 => "Őrült",
        _ => "Közepes",
    };

    public static string HintOf(int shake) => shake switch
    {
        0 => "Nincs rázás. A hang és a képek megmaradnak",
        1 => "Apró lökés robbanáskor és találatkor",
        3 => "Erősebb rázás robbanáskor és találatkor",
        4 => "A kamera alig marad a helyén",
        _ => "Robbanás és találat megrázza a kamerát",
    };

    public float EnemyScale => Difficulty switch
    {
        0 => 0.7f,
        2 => 1.45f,
        _ => 1f,
    };

    public string FpsName => FpsNameOf(Fps);

    public static string FpsNameOf(int fps) => fps switch
    {
        0 => "Monitor",
        < 0 => "Korlátlan",
        _ => fps.ToString(),
    };

    public static int StepFps(int fps, int direction)
    {
        int[] choices = [0, 30, 60, 75, 90, 120, 144, 165, 180, 240, 360, -1];
        int index = Array.IndexOf(choices, fps);
        if (index < 0)
            index = 0;
        return choices[(index + direction + choices.Length) % choices.Length];
    }

    public string DifficultyName => Difficulty switch
    {
        0 => "Könnyű",
        2 => "Nehéz",
        _ => "Normál",
    };
}

sealed class SettingsScreen
{
    enum RowKind
    {
        Fullscreen,
        Window,
        Fps,
        ShowFps,
        Particles,
        Master,
        Effects,
        Music,
        Ui,
        Difficulty,
        Shake,
        Apply,
        Undo,
        Back,
    }

    public int Selected;
    readonly List<Rectangle> rows = [];
    readonly List<RowKind> kinds = [];
    float width;
    float height;
    float rowH;
    float rowW;
    float gap;
    float body;
    float title;
    float header;
    float hint;
    Vector2 mouse;
    Vector2 lastMouse;
    bool pointerMoved;
    int dragRow = -1;
    bool ready;
    bool fromPointer;
    int pointed = -1;
    SettingsDraft draft;
    SettingsDraft applied;

    public void Layout(Stage stage)
    {
        width = stage.Width;
        height = stage.Height;
        rowH = Math.Clamp(height * 0.058f, 44f, 56f);
        rowW = Math.Clamp(width * 0.34f, 360f, 520f);
        gap = rowH * 0.18f;
        body = rowH * 0.36f;
        title = Math.Clamp(height * 0.046f, 32f, 52f);
        header = rowH * 0.4f;
        hint = rowH * 0.3f;
    }

    public SettingsAction Update(Glyphs font, GameSettings settings)
    {
        Ensure(settings);
        Place();
        if (IsKeyPressed(KeyboardKey.Escape))
        {
            UiSfx.PlayBack();
            draft = applied;
            return SettingsAction.Back;
        }

        CapturePointer();
        if (dragRow >= 0)
        {
            if (!IsMouseButtonDown(MouseButton.Left))
                dragRow = -1;
            else if (dragRow < kinds.Count)
            {
                Selected = dragRow;
                RowKind sliding = kinds[dragRow];
                int next = Reading(font, rows[dragRow], Label(sliding));
                if (next != Volume(sliding))
                {
                    SetVolume(sliding, next);
                    UiSfx.PlayMoveSoft();
                }

                pointed = Hovered();
                return SettingsAction.None;
            }
        }

        int before = Selected;
        bool steered = IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.Down)
            || IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.Right)
            || IsKeyPressed(KeyboardKey.W) || IsKeyPressed(KeyboardKey.S)
            || IsKeyPressed(KeyboardKey.A) || IsKeyPressed(KeyboardKey.D);
        if (steered)
        {
            fromPointer = false;
            if (IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.W))
                Selected = (Selected + kinds.Count - 1) % kinds.Count;
            if (IsKeyPressed(KeyboardKey.Down) || IsKeyPressed(KeyboardKey.S))
                Selected = (Selected + 1) % kinds.Count;
        }

        int hovered = Hovered();
        bool entered = !steered && hovered >= 0 && hovered != pointed;
        pointed = hovered;
        bool click = IsMouseButtonPressed(MouseButton.Left) && hovered >= 0;
        if (!steered && hovered >= 0)
        {
            fromPointer = true;
            Selected = hovered;
        }

        if (fromPointer && hovered < 0 && dragRow < 0)
            return SettingsAction.None;

        bool horizontal = IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.Right)
            || IsKeyPressed(KeyboardKey.A) || IsKeyPressed(KeyboardKey.D);
        bool activate = IsKeyPressed(KeyboardKey.Enter) || IsKeyPressed(KeyboardKey.Space) || click;
        if (activate)
            UiSfx.PlayConfirm();
        else if (entered || Selected != before || horizontal)
            UiSfx.PlayMove();
        if (!horizontal && !activate)
            return SettingsAction.None;

        RowKind kind = kinds[Selected];
        if (kind == RowKind.Back)
        {
            if (!activate)
                return SettingsAction.None;

            draft = applied;
            return SettingsAction.Back;
        }

        if (kind == RowKind.Apply)
        {
            if (horizontal && !activate)
            {
                Selected++;
                return SettingsAction.None;
            }

            return activate ? Commit(settings) : SettingsAction.None;
        }

        if (kind == RowKind.Undo)
        {
            if (horizontal && !activate)
            {
                Selected--;
                return SettingsAction.None;
            }

            if (activate)
                Revert();
            return SettingsAction.None;
        }

        if (IsVolume(kind))
        {
            if (click && OnTrack(font, rows[Selected], Label(kind)))
            {
                dragRow = Selected;
                int next = Reading(font, rows[Selected], Label(kind));
                if (next != Volume(kind))
                {
                    SetVolume(kind, next);
                    UiSfx.PlayMoveSoft();
                }

                return SettingsAction.None;
            }

            if (!horizontal)
                return SettingsAction.None;

            int step = IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.A) ? -5 : 5;
            SetVolume(kind, Volume(kind) + step);
            return SettingsAction.None;
        }

        int direction = IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.A) ? -1 : 1;
        switch (kind)
        {
            case RowKind.Fullscreen:
                draft.Fullscreen = !draft.Fullscreen;
                return SettingsAction.None;
            case RowKind.Window:
                int count = Math.Max(1, settings.Modes.Count);
                draft.WindowSize = (draft.WindowSize + direction + count) % count;
                return SettingsAction.None;
            case RowKind.Shake:
                draft.Shake = (draft.Shake + direction + 5) % 5;
                return SettingsAction.None;
            case RowKind.Fps:
                draft.Fps = GameSettings.StepFps(draft.Fps, direction);
                return SettingsAction.None;
            case RowKind.ShowFps:
                draft.ShowFps = !draft.ShowFps;
                return SettingsAction.None;
            case RowKind.Particles:
                draft.Particles = (draft.Particles + direction + 3) % 3;
                return SettingsAction.None;
            default:
                draft.Difficulty = (draft.Difficulty + direction + 3) % 3;
                return SettingsAction.None;
        }
    }

    SettingsAction Commit(GameSettings settings)
    {
        bool display = draft.Fullscreen != applied.Fullscreen || draft.WindowSize != applied.WindowSize;
        draft.CopyTo(settings);
        applied = draft;
        return display ? SettingsAction.DisplayChanged : SettingsAction.None;
    }

    void Revert()
    {
        draft = applied;
    }

    void Ensure(GameSettings settings)
    {
        if (settings.Modes.Count == 0)
            settings.RefreshModes();
        if (ready)
            return;

        applied = SettingsDraft.From(settings);
        draft = applied;
        ready = true;
    }

    public void Draw(Glyphs font, GameSettings settings, bool cover = true)
    {
        Ensure(settings);
        Place();
        if (cover)
            Ui.Backdrop(230);
        Ui.Text(font, "Beállítások", width / 2f, height * 0.1f, title, Color.White);
        var quiet = new Color(196, 204, 216, 170);
        float x = (width - rowW) / 2f;
        Ui.Text(font, "Videó", x + rowW / 2f, rows[kinds.IndexOf(RowKind.Fullscreen)].Y - header * 1.15f, header, quiet);
        Ui.Text(font, "Hang", x + rowW / 2f, rows[kinds.IndexOf(RowKind.Master)].Y - header * 1.15f, header, quiet);
        Ui.Text(font, "Játék", x + rowW / 2f, rows[kinds.IndexOf(RowKind.Difficulty)].Y - header * 1.15f, header, quiet);

        int over = Hovered();
        int shown = dragRow >= 0 ? dragRow : fromPointer ? over : Selected;
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == shown;
            if (kinds[i] == RowKind.Back)
            {
                Ui.Button(rows[i], "Vissza", font, body, on, on ? ButtonKind.Solid : ButtonKind.Ghost);
                continue;
            }

            if (kinds[i] is RowKind.Apply or RowKind.Undo)
            {
                bool dirty = !draft.Same(applied);
                bool solid = on || dirty;
                string name = kinds[i] == RowKind.Apply ? "Alkalmaz" : "Visszavon";
                Ui.Button(rows[i], name, font, body, on, solid ? ButtonKind.Solid : ButtonKind.Ghost);
                continue;
            }

            if (IsVolume(kinds[i]))
                DrawSlider(font, rows[i], Label(kinds[i]), Volume(kinds[i]), on);
            else
                Ui.Setting(rows[i], Label(kinds[i]), Value(settings, kinds[i]), font, body, on);
        }

        float hintY = rows[^1].Y + rows[^1].Height + hint * 1.8f;
        if (hintY < height - hint)
        {
            int focus = fromPointer ? over : Selected;
            string note = !draft.Same(applied)
                ? "Alkalmaz menti, Visszavon eldobja"
                : focus >= 0 && focus < kinds.Count && kinds[focus] == RowKind.Shake
                    ? GameSettings.HintOf(draft.Shake)
                    : focus >= 0 && focus < kinds.Count && kinds[focus] == RowKind.Window
                    ? "A pálya pixelmérete. A menü és a HUD marad"
                    : focus >= 0 && focus < kinds.Count && kinds[focus] == RowKind.Fps
                    ? "A sebesség és a méret ettől nem változik"
                    : focus >= 0 && focus < kinds.Count && kinds[focus] == RowKind.ShowFps
                    ? "A képkockaszám a bal felső sarokban, játék közben"
                    : focus >= 0 && focus < kinds.Count && kinds[focus] == RowKind.Particles
                    ? "Mennyi szikra, láng és jég jelenik meg"
                    : focus >= 0 && focus < kinds.Count && kinds[focus] == RowKind.Ui
                        ? "A menük és a gombok hangereje"
                    : focus >= 0 && focus < kinds.Count && IsVolume(kinds[focus])
                        ? "0 és 100% között. A fő hangerő az első"
                        : "Balra vagy jobbra vált";
            Ui.Text(font, note, width / 2f, hintY, hint, new Color(186, 194, 206, 150));
        }
    }

    void Place()
    {
        rows.Clear();
        kinds.Clear();
        float x = (width - rowW) / 2f;
        float y = height * 0.2f;
        Add(x, ref y, RowKind.Fullscreen);
        Add(x, ref y, RowKind.Window);
        Add(x, ref y, RowKind.Fps);
        Add(x, ref y, RowKind.ShowFps);
        Add(x, ref y, RowKind.Particles);
        y += header * 1.15f;
        Add(x, ref y, RowKind.Master);
        Add(x, ref y, RowKind.Effects);
        Add(x, ref y, RowKind.Music);
        Add(x, ref y, RowKind.Ui);
        y += header * 1.15f;
        Add(x, ref y, RowKind.Difficulty);
        Add(x, ref y, RowKind.Shake);
        y += gap;
        float buttonW = (rowW - gap) / 2f;
        rows.Add(new Rectangle(x, y, buttonW, rowH));
        kinds.Add(RowKind.Apply);
        rows.Add(new Rectangle(x + buttonW + gap, y, buttonW, rowH));
        kinds.Add(RowKind.Undo);
        y += rowH + gap;
        float backW = rowW * 0.62f;
        rows.Add(new Rectangle((width - backW) / 2f, y, backW, rowH));
        kinds.Add(RowKind.Back);
        Selected = Math.Clamp(Selected, 0, kinds.Count - 1);
    }

    void Add(float x, ref float y, RowKind kind)
    {
        rows.Add(new Rectangle(x, y, rowW, rowH));
        kinds.Add(kind);
        y += rowH + gap;
    }

    static string Label(RowKind kind) => kind switch
    {
        RowKind.Fullscreen => "Teljes képernyő",
        RowKind.Window => "Felbontás",
        RowKind.Fps => "Képkocka",
        RowKind.ShowFps => "FPS kijelzés",
        RowKind.Particles => "Részecskék",
        RowKind.Master => "Fő hangerő",
        RowKind.Effects => "Effektek",
        RowKind.Music => "Zene",
        RowKind.Ui => "Felület",
        RowKind.Shake => "Rázás",
        _ => "Nehézség",
    };

    string Value(GameSettings settings, RowKind kind) => kind switch
    {
        RowKind.Fullscreen => draft.Fullscreen ? "Be" : "Ki",
        RowKind.Window => WindowText(settings),
        RowKind.Fps => GameSettings.FpsNameOf(draft.Fps),
        RowKind.ShowFps => draft.ShowFps ? "Be" : "Ki",
        RowKind.Particles => GameSettings.ParticleName(draft.Particles),
        RowKind.Shake => GameSettings.NameOf(draft.Shake),
        _ => draft.Difficulty switch
        {
            0 => "Könnyű",
            2 => "Nehéz",
            _ => "Normál",
        },
    };

    string WindowText(GameSettings settings)
    {
        if (settings.Modes.Count == 0)
            return settings.WindowLabel;

        var mode = settings.Modes[Math.Clamp(draft.WindowSize, 0, settings.Modes.Count - 1)];
        return $"{mode.Width}×{mode.Height}";
    }

    static bool IsVolume(RowKind kind) => kind is RowKind.Master or RowKind.Effects or RowKind.Music or RowKind.Ui;

    int Volume(RowKind kind) => kind switch
    {
        RowKind.Effects => draft.Effects,
        RowKind.Music => draft.Music,
        RowKind.Ui => draft.Ui,
        _ => draft.Master,
    };

    void SetVolume(RowKind kind, int value)
    {
        value = Math.Clamp(value, 0, 100);
        switch (kind)
        {
            case RowKind.Effects:
                draft.Effects = value;
                break;
            case RowKind.Music:
                draft.Music = value;
                break;
            case RowKind.Ui:
                draft.Ui = value;
                break;
            default:
                draft.Master = value;
                break;
        }
    }

    int Reading(Glyphs font, Rectangle row, string label)
    {
        Rectangle track = SliderTrack(font, row, label);
        float along = track.Width <= 1f ? 0f : (mouse.X - track.X) / track.Width;
        return Math.Clamp((int)MathF.Round(along * 100f), 0, 100);
    }

    bool OnTrack(Glyphs font, Rectangle row, string label)
    {
        Rectangle track = SliderTrack(font, row, label);
        var hit = new Rectangle(track.X, row.Y, track.Width, row.Height);
        return CheckCollisionPointRec(mouse, hit);
    }

    Rectangle SliderTrack(Glyphs font, Rectangle row, string label)
    {
        float size = body;
        Font face = font.For(size);
        float spacing = Ui.Spacing(size);
        float pad = row.Height * 0.28f;
        float labelW = 0f;
        foreach (string name in new[] { "Fő hangerő", "Effektek", "Zene", "Felület" })
            labelW = MathF.Max(labelW, MeasureTextEx(face, name, size, spacing).X);
        float numberW = MeasureTextEx(face, "100%", size, spacing).X;
        float x = row.X + pad + labelW + pad * 1.6f;
        float right = row.X + row.Width - pad - numberW - pad * 1.6f;
        float h = 2f;
        return new Rectangle(x, row.Y + (row.Height - h) / 2f, MathF.Max(8f, right - x), h);
    }

    void DrawSlider(Glyphs font, Rectangle row, string label, int value, bool selected)
    {
        if (selected)
            DrawRectangleRounded(row, 0.46f, 16, new Color(236, 240, 246, 28));

        float size = body;
        Font face = font.For(size);
        float spacing = Ui.Spacing(size);
        float pad = row.Height * 0.28f;
        Vector2 labelSize = MeasureTextEx(face, label, size, spacing);
        float textY = row.Y + (row.Height - labelSize.Y) / 2f;
        DrawTextEx(face, label, new Vector2(row.X + pad, textY), size, spacing, Color.White);

        string number = $"{value}%";
        Vector2 numberSize = MeasureTextEx(face, number, size, spacing);
        DrawTextEx(face, number, new Vector2(row.X + row.Width - pad - numberSize.X, textY), size, spacing, Color.White);

        Rectangle track = SliderTrack(font, row, label);
        DrawRectangleRec(track, new Color(236, 240, 246, 36));
        float fillW = track.Width * (value / 100f);
        if (fillW > 0.5f)
            DrawRectangleRec(new Rectangle(track.X, track.Y, fillW, track.Height), new Color(236, 240, 246, 210));

        float markW = 2f;
        float markH = row.Height * 0.32f;
        float markX = Math.Clamp(track.X + fillW - markW / 2f, track.X, track.X + track.Width - markW);
        DrawRectangleRec(new Rectangle(markX, row.Y + (row.Height - markH) / 2f, markW, markH), Color.White);
    }

    void CapturePointer()
    {
        Vector2 now = GetMousePosition();
        pointerMoved = now != lastMouse;
        lastMouse = now;
        mouse = now;
    }

    int Hovered()
    {
        Vector2 point = GetMousePosition();
        for (int i = 0; i < rows.Count; i++)
        {
            if (CheckCollisionPointRec(point, rows[i]))
                return i;
        }

        return -1;
    }

    public bool PreviewingShake
    {
        get
        {
            int focus = fromPointer ? Hovered() : Selected;
            return ready && focus >= 0 && focus < kinds.Count && kinds[focus] == RowKind.Shake && draft.Shake > 0;
        }
    }

    public float PreviewShakeScale => GameSettings.ScaleOf(draft.Shake);
}

struct SettingsDraft
{
    public bool Fullscreen;
    public int Difficulty;
    public int Shake;
    public int Master;
    public int Effects;
    public int Music;
    public int Ui;
    public int WindowSize;
    public int Fps;
    public bool ShowFps;
    public int Particles;

    public static SettingsDraft From(GameSettings settings) => new()
    {
        Fullscreen = settings.Fullscreen,
        Difficulty = settings.Difficulty,
        Shake = settings.Shake,
        Master = settings.Master,
        Effects = settings.Effects,
        Music = settings.Music,
        Ui = settings.Ui,
        WindowSize = settings.WindowSize,
        Fps = settings.Fps,
        ShowFps = settings.ShowFps,
        Particles = settings.Particles,
    };

    public void CopyTo(GameSettings settings)
    {
        settings.Fullscreen = Fullscreen;
        settings.Difficulty = Difficulty;
        settings.Shake = Shake;
        settings.Master = Master;
        settings.Effects = Effects;
        settings.Music = Music;
        settings.Ui = Ui;
        settings.WindowSize = WindowSize;
        settings.Fps = Fps;
        settings.ShowFps = ShowFps;
        settings.Particles = Particles;
    }

    public bool Same(SettingsDraft other) =>
        Fullscreen == other.Fullscreen
        && Difficulty == other.Difficulty
        && Shake == other.Shake
        && Master == other.Master
        && Effects == other.Effects
        && Music == other.Music
        && Ui == other.Ui
        && WindowSize == other.WindowSize
        && Fps == other.Fps
        && ShowFps == other.ShowFps
        && Particles == other.Particles;
}
