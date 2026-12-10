namespace AsztroFenyegetes;

enum Screen
{
    Menu,
    Levels,
    Shop,
    Dlc,
    Settings,
    Play,
}

sealed class Game
{
    public const string Version = "0.9.0";

    Stage stage = null!;
    Stage ui = null!;
    Assets assets = null!;
    Background background = null!;
    HomeMenu mainMenu = null!;
    MenuList levelMenu = null!;
    SettingsScreen settingsScreen = null!;
    DlcScreen dlcScreen = null!;
    ShopScreen shopScreen = null!;
    Mlg mlg = null!;
    MenuList? resultMenu;
    readonly GameSettings settings = new();
    readonly Loadout loadout = new();
    readonly List<Bullet> bullets = new(64);
    readonly List<Rocket> rockets = new(8);
    readonly List<Mine> mines = new(8);
    readonly double[] nextFire = new double[2];
    readonly float[] gunHeat = new float[2];
    readonly float[] gunLock = new float[2];
    readonly FlameJet[] flames = [new(), new()];
    readonly bool[] flameOn = new bool[2];
    readonly Wrecks wrecks = new();
    List<Enemy> enemies = [];
    List<Arrival> incoming = [];
    List<Pickup> pickups = [];
    Player player = null!;
    Screen screen = Screen.Menu;
    int levelIndex;
    bool lost;
    bool won;
    bool playing;
    bool paused;
    bool effectsHeld;
    bool confirmQuit;
    bool playerDying;
    float playerFade = 1f;
    Screen settingsBack = Screen.Menu;
    MenuList? pauseMenu;
    MenuList? quitMenu;
    int pierceSerial;
    bool quit;
    bool displayChanged;
    RenderTexture2D frame;
    RenderTexture2D view;
    RenderTexture2D blurMid;
    RenderTexture2D blurSoft;
    Shader blurShader;
    int blurDirLoc;
    bool frameOn;
    bool viewOn;
    bool blurOn;
    bool blurShaderOn;
    float pauseBlur;

    public void Run()
    {
        SetConfigFlags(ConfigFlags.VSyncHint | ConfigFlags.Msaa4xHint | ConfigFlags.HighDpiWindow | ConfigFlags.AlwaysRunWindow);
        InitWindow(1280, 720, "Asztro Fenyegetés");
        ApplyWindowIcon();
        SetExitKey(KeyboardKey.Null);
        SetTargetFpsToMonitor();

        try
        {
            settings.RefreshModes();
            if (settings.Fullscreen)
                EnterFullscreen();
            else
                LeaveFullscreen();
            mlg = new Mlg();
            mlg.Load();
            UiSfx.Move = mlg.UiMove;
            UiSfx.MoveSoft = mlg.UiMoveSoft;
            UiSfx.Confirm = mlg.UiConfirm;
            UiSfx.Back = mlg.UiBack;
            UiSfx.Pause = mlg.UiPause;
            UiSfx.Short = mlg.UiShort;
            mlg.ApplyAudio(settings.Master / 100f, settings.Effects / 100f, settings.Music / 100f, settings.Ui / 100f);
            Reload();

            while (!WindowShouldClose() && !quit)
            {
                bool menuOpen = screen == Screen.Menu;
                ApplyFps();
                float dt = MathF.Min(GetFrameTime(), 0.05f);
                bool previewShake = screen == Screen.Settings && settingsScreen.PreviewingShake;
                float shakeScale = previewShake ? settingsScreen.PreviewShakeScale : settings.ShakeScale;
                bool mission = MissionLive();
                bool camera = mission || settings.Mlg || previewShake;
                mlg.ApplyAudio(settings.Master / 100f, settings.Effects / 100f, settings.Music / 100f, settings.Ui / 100f);
                settings.PublishDetail();
                mlg.Update(dt, settings.Mlg, previewShake, ui);
                float scroll = stage.BaseSpeed * (settings.Mlg ? mlg.ScrollScale : 1f);
                if (paused)
                    scroll *= 0.045f;
                background.Update(scroll, dt);
                UpdatePauseBlur(dt);
                Camera2D worldCam = camera ? mlg.View(stage, shakeScale) : default;

                BeginTextureMode(frame);
                ClearBackground(Color.Black);
                if (camera)
                    BeginMode2D(worldCam);
                background.Draw(mlg.BackdropTint());
                if (mission)
                    SimulateMission(dt);
                if (settings.Mlg && !mission)
                    mlg.DrawMenuFloaters(assets, stage);
                if (camera)
                    EndMode2D();
                if (!mission && mlg.WantsOverlay)
                    mlg.DrawWorldFx(assets, stage);
                EndTextureMode();
                if (mission)
                    ComposeMission(worldCam);
                if (pauseBlur > 0.001f)
                    CaptureBlur(mission ? view.Texture : frame.Texture);

                BeginDrawing();
                ClearBackground(Color.Black);
                if (mission)
                    DrawView();
                else
                    BlitFrame();
                if (pauseBlur > 0.001f && screen is Screen.Play or Screen.Settings)
                    Ui.Backdrop((byte)(EasedPause() * 156f));
                if (mlg.WantsOverlay)
                    mlg.DrawInterface(assets.Glyphs, ui);
                switch (screen)
                {
                    case Screen.Menu:
                        DrawMenu(menuOpen);
                        break;
                    case Screen.Levels:
                        DrawLevels();
                        break;
                    case Screen.Shop:
                        DrawShop();
                        break;
                    case Screen.Dlc:
                        DrawDlc();
                        break;
                    case Screen.Settings:
                        displayChanged = DrawSettings();
                        break;
                    case Screen.Play:
                        DrawMissionUi();
                        break;
                }

                EndDrawing();
                if (!displayChanged)
                    continue;

                ApplyDisplay();
                Reload();
                displayChanged = false;
            }
        }
        finally
        {
            if (frameOn)
                UnloadRenderTexture(frame);
            if (viewOn)
                UnloadRenderTexture(view);
            if (blurOn)
            {
                UnloadRenderTexture(blurMid);
                UnloadRenderTexture(blurSoft);
            }
            if (blurShaderOn)
                UnloadShader(blurShader);
            assets?.Unload();
            mlg?.Unload();
            CloseWindow();
        }
    }

    void Reload()
    {
        bool live = MissionLive();
        Stage previous = stage;
        wrecks.Clear();
        assets?.Unload();
        var size = settings.Window;
        stage = Stage.Of(size.Width, size.Height);
        ui = Stage.Of(GetScreenWidth(), GetScreenHeight());
        EnsureFrame();
        assets = Assets.Load(stage);
        if (background == null)
            background = new Background(stage);
        else
            background.Refit(stage);
        mainMenu = new HomeMenu(ui);
        levelMenu = new MenuList(ui, Level.All.Select((level, index) => $"{index + 1}    {level.Name}").Append("Vissza").ToArray());
        int settingsRow = settingsScreen?.Selected ?? 0;
        settingsScreen = new SettingsScreen();
        settingsScreen.Selected = settingsRow;
        settingsScreen.Layout(ui);
        dlcScreen = new DlcScreen();
        dlcScreen.Layout(ui);
        shopScreen = new ShopScreen();
        shopScreen.Layout(ui);
        resultMenu = null;
        pauseMenu = null;
        quitMenu = null;
        if (live)
            RefitMission(previous, stage);
    }

    void RefitMission(Stage previous, Stage next)
    {
        float scale = previous.Width <= 0 ? 1f : next.Width / (float)previous.Width;
        player.Refit(next, assets, scale);
        foreach (Enemy enemy in enemies)
            enemy.Refit(next, assets, scale);
        for (int i = 0; i < bullets.Count; i++)
        {
            Bullet bullet = bullets[i];
            bullet.X *= scale;
            bullet.Y *= scale;
            bullet.Speed *= scale;
            bullet.Drift *= scale;
            bullet.Width = Math.Max(1, (int)MathF.Round(bullet.Width * scale));
            bullet.Height = Math.Max(1, (int)MathF.Round(bullet.Height * scale));
            string file = bullet.Owner == BulletOwner.Player ? "player-bullet.png" : "enemy-bullet.png";
            bullet.Sprite = assets.Sprites.Get(file, bullet.Width, bullet.Height);
            bullets[i] = bullet;
        }

        foreach (Rocket rocket in rockets)
            rocket.Refit(next, assets, scale);
        foreach (Pickup pickup in pickups)
            pickup.Refit(next, assets, scale);
        foreach (Arrival arrival in incoming)
        {
            arrival.X *= scale;
            arrival.Y *= scale;
            arrival.Size *= scale;
            arrival.Pixels = Stage.Pixels(arrival.Size);
            arrival.Speed *= scale;
        }

        for (int i = 0; i < mines.Count; i++)
        {
            Mine mine = mines[i];
            mine.X *= scale;
            mine.Y *= scale;
            mine.Radius *= scale;
            mines[i] = mine;
        }

        mlg.ScaleSpace(scale);
    }

    void DrawMenu(bool allowExit)
    {
        ShowCursor();
        bool asking = confirmQuit;
        if (allowExit && !confirmQuit && IsKeyPressed(KeyboardKey.Escape))
        {
            UiSfx.PlayBack();
            confirmQuit = true;
            quitMenu = new MenuList(ui, "Igen", "Nem");
        }

        if (confirmQuit)
        {
            quitMenu ??= new MenuList(ui, "Igen", "Nem");
            quitMenu.Draw(assets.Glyphs, "Biztosan kilépsz?");
            if (asking && IsKeyPressed(KeyboardKey.Escape))
            {
                UiSfx.PlayBack();
                confirmQuit = false;
                quitMenu = null;
                return;
            }

            int answer = quitMenu.Update();
            if (answer == 0)
                quit = true;
            else if (answer == 1)
            {
                confirmQuit = false;
                quitMenu = null;
            }

            return;
        }

        mainMenu.Draw(assets.Glyphs, settings.Mlg ? "MLG FENYEGETÉS" : "Asztro Fenyegetés", "Függőleges küldetések");
        float versionSize = Math.Clamp(GetScreenHeight() * 0.018f, 13f, 18f);
        DrawTextEx(assets.Glyphs.For(versionSize), Version, new Vector2(22f, GetScreenHeight() - versionSize - 18f), versionSize, 1f, new Color(176, 184, 196, 150));
        int choice = mainMenu.Update();
        switch (choice)
        {
            case 0:
                screen = Screen.Levels;
                break;
            case 1:
                shopScreen.ShowShop();
                screen = Screen.Shop;
                break;
            case 2:
                shopScreen.ShowGear();
                screen = Screen.Shop;
                break;
            case 3:
                settingsBack = Screen.Menu;
                screen = Screen.Settings;
                break;
            case 4:
                screen = Screen.Dlc;
                break;
            case 5:
                confirmQuit = true;
                quitMenu = new MenuList(ui, "Igen", "Nem");
                break;
        }
    }

    void DrawLevels()
    {
        ShowCursor();
        levelMenu.Draw(assets.Glyphs, "Szintek");
        if (IsKeyPressed(KeyboardKey.Escape))
        {
            UiSfx.PlayBack();
            screen = Screen.Menu;
            return;
        }

        int choice = levelMenu.Update();
        if (choice < 0)
            return;
        if (choice == Level.All.Count)
            screen = Screen.Menu;
        else
            StartMission(choice);
    }

    bool DrawSettings()
    {
        ShowCursor();
        settingsScreen.Draw(assets.Glyphs, settings, cover: !paused);
        switch (settingsScreen.Update(assets.Glyphs, settings))
        {
            case SettingsAction.Back:
                screen = settingsBack;
                break;
            case SettingsAction.DisplayChanged:
                return true;
        }

        return false;
    }

    void DrawShop()
    {
        ShowCursor();
        ShopAction action = shopScreen.Update(loadout);
        shopScreen.Draw(assets.Glyphs, assets, loadout);
        switch (action)
        {
            case ShopAction.Back:
                screen = Screen.Menu;
                break;
        }
    }

    void DrawDlc()
    {
        ShowCursor();
        dlcScreen.Draw(assets.Glyphs, settings);
        if (dlcScreen.Update(settings) == DlcAction.Back)
            screen = Screen.Menu;
    }

    bool MissionLive() =>
        player != null && (screen == Screen.Play || paused || (screen == Screen.Settings && settingsBack == Screen.Play));

    void SimulateMission(float dt)
    {
        if (paused || screen == Screen.Settings)
            return;

        double now = GetTime();
        if (!playing)
        {
            if (!IsKeyPressed(KeyboardKey.Space))
                return;

            playing = true;
        }

        bool settled = won || lost;
        float pace = settings.Mlg ? mlg.EnemyScale : 1f;
        bool clear = incoming.Count == 0 && !LivingEnemy();
        bool ending = settled || playerDying || player.Hp <= 0 || clear;
        if (ending && !effectsHeld)
        {
            effectsHeld = true;
            if (!playerDying && player.Hp > 0f)
                mlg.ClearRush();
        }

        if (playerDying)
            playerFade = MathF.Max(0f, playerFade - dt);

        MoveBullets(dt);
        wrecks.Update(dt);
        MoveRockets(dt);
        MoveMines();
        MovePickups(dt * pace);
        ReleaseIncoming(dt * pace);
        MoveEnemies(dt * pace, now, allowShots: !ending);
        bool overResult = won && resultMenu != null && resultMenu.PointerOverControl();
        if (!playerDying)
        {
            player.Update(dt, (settings.Mlg ? mlg.PlayerScale : 1f) * loadout.MoveScale);
            UpdateGuns(dt);
            if (playing && (!ending || won) && !overResult)
            {
                FireSlot(0, MouseButton.Left, now);
                FireSlot(1, MouseButton.Right, now);
            }
        }

        UpdateFlames(dt, !playerDying && playing && (!ending || won) && !overResult);

        ResolvePickups();
        ResolveHits();
        KeepBulletsOnScreen();
        CullPickups();
        CullEnemies();

        bool bulletsGone = bullets.Count == 0;
        bool died = playerDying || player.Hp <= 0;
        if (!settled && died && playerFade <= 0f && bulletsGone)
            lost = true;
        else if (!settled && !died && clear && bulletsGone)
        {
            won = true;
            if (settings.Mlg)
                mlg.Win();
        }
    }

    void DrawBattlefield()
    {
        float time = (float)GetTime();
        DrawBullets();
        DrawMines();
        DrawEnemies(time);
        DrawPickups();
        DrawRockets(time);
        DrawFlames(time);
        if (!playerDying)
            player.Draw(time);
        wrecks.Draw();
        if (!playerDying)
            DrawHeat();
    }

    void DrawMissionUi()
    {
        bool frozen = won || lost;
        bool openedPause = false;
        if (!frozen && IsKeyPressed(KeyboardKey.Escape))
        {
            paused = !paused;
            openedPause = paused;
            if (paused)
            {
                UiSfx.PlayPause();
                pauseMenu = new MenuList(ui, "Folytatás", "Beállítások", "Kilépés");
            }
            else
                UiSfx.PlayConfirm();
        }

        if (paused || frozen || !IsWindowFocused())
            ShowCursor();
        else
            HideCursor();

        if (paused)
        {
            pauseMenu ??= new MenuList(ui, "Folytatás", "Beállítások", "Kilépés");
            pauseMenu.Draw(assets.Glyphs, "Szünet", veil: 0);
            if (openedPause)
                return;

            int pauseChoice = pauseMenu.Update();
            if (pauseChoice == 0)
                paused = false;
            else if (pauseChoice == 1)
            {
                settingsBack = Screen.Play;
                screen = Screen.Settings;
            }
            else if (pauseChoice == 2)
            {
                mlg.ClearRush();
                SilenceRockets();
                paused = false;
                pauseMenu = null;
                screen = Screen.Menu;
            }

            return;
        }

        if (settings.ShowFps)
            DrawFps();
        DrawCoins();
        DrawPlayerHealth();
        if (!playing)
        {
            float prompt = Math.Clamp(ui.Height * 0.08f, 52f, 92f);
            Ui.Text(assets.Glyphs, "Nyomd meg az ŰR gombot", ui.Width / 2f, ui.Height / 2f, prompt, Color.White);
        }
        if (!frozen)
        {
            string prefix = settings.Mlg ? "MLG   " : "";
            string label = settings.Mlg ? mlg.Label : "";
            string extra = label.Length > 0 ? $"   {label}" : "";
            Ui.Hud(assets.Glyphs, $"{prefix}{levelIndex + 1}   {Level.All[levelIndex].Name}{extra}", ui);
            return;
        }

        resultMenu ??= ResultMenu();
        resultMenu.Draw(
            assets.Glyphs,
            won ? "Sikeres misszió" : "Sikertelen misszió",
            veil: 168,
            titleColor: won ? new Color(176, 236, 190, 255) : new Color(255, 186, 186, 255));

        int choice = resultMenu.Update();
        if (choice < 0)
            return;

        bool hasNext = won && levelIndex < Level.All.Count - 1;
        if (hasNext && choice == 0)
            StartMission(levelIndex + 1);
        else if (choice == (hasNext ? 1 : 0))
            StartMission(levelIndex);
        else if (choice == (hasNext ? 2 : 1))
        {
            settingsBack = Screen.Play;
            screen = Screen.Settings;
        }
        else
        {
            mlg.ClearRush();
            SilenceRockets();
            screen = Screen.Menu;
        }
    }

    MenuList ResultMenu()
    {
        bool hasNext = won && levelIndex < Level.All.Count - 1;
        var menu = hasNext
            ? new MenuList(ui, "Következő", "Újra", "Beállítások", "Menü")
            : new MenuList(ui, "Újra", "Beállítások", "Menü");
        return menu;
    }

    void StartMission(int index)
    {
        levelIndex = index;
        paused = false;
        pauseMenu = null;
        effectsHeld = false;
        mlg.ClearRush();
        mlg.ClearExplosions();
        player = new Player(stage, assets, loadout.MaxHp);
        incoming = Level.All[index].Arrange(stage, settings.EnemyScale, index);
        foreach (Enemy enemy in enemies)
            enemy.Release();
        enemies = [];
        pickups = settings.Mlg
            ? Pickup.Scatter(stage, assets, incoming, Level.All[index].SpeedScale)
            : [];
        bullets.Clear();
        SilenceRockets();
        mines.Clear();
        nextFire[0] = 0;
        nextFire[1] = 0;
        gunHeat[0] = gunHeat[1] = 0f;
        gunLock[0] = gunLock[1] = 0f;
        flames[0].Clear();
        flames[1].Clear();
        flameOn[0] = flameOn[1] = false;
        wrecks.Clear();
        playerDying = false;
        playerFade = 1f;
        lost = false;
        won = false;
        playing = false;
        resultMenu = null;
        screen = Screen.Play;
    }

    void FireSlot(int slot, MouseButton button, double now)
    {
        if (!IsMouseButtonDown(button) || now < nextFire[slot])
            return;

        switch (loadout.SlotWeapon(slot))
        {
            case 0:
                nextFire[slot] = now + loadout.FireCooldown;
                bullets.Add(player.Shoot(stage.BulletSpeed * loadout.ShotSpeedScale, loadout.ShotDamageAmount));
                PlayGun();
                break;
            case 1:
                nextFire[slot] = now + loadout.SpreadCooldown;
                FireSpread();
                PlayGun();
                break;
            case 2:
                nextFire[slot] = now + loadout.PierceCooldown;
                FirePierce();
                PlayGun();
                break;
            case 3:
                nextFire[slot] = now + loadout.RocketReloadTime;
                Rocket rocket = Rocket.Launch(player, stage, assets, loadout);
                rocket.LaunchSlot = mlg.PlayRocketLaunch();
                rockets.Add(rocket);
                break;
            case 4:
                if (mines.Count >= loadout.MineCap)
                    return;
                nextFire[slot] = now + loadout.MineCooldown;
                mines.Add(new Mine
                {
                    X = player.X + player.Width / 2f,
                    Y = player.Y + player.Height * 0.2f,
                    Radius = stage.Ship * loadout.MineRadius,
                    Damage = loadout.MineDamage,
                });
                break;
            case (int)Weapon.Machine:
                if (gunLock[slot] > 0f)
                    return;
                nextFire[slot] = now + loadout.GunInterval;
                bullets.Add(player.Shoot(stage.BulletSpeed * 1.15f, loadout.GunDamage, 0f, 0f, loadout.GunScale));
                gunHeat[slot] = MathF.Min(1f, gunHeat[slot] + loadout.GunInterval / loadout.GunSprayTime);
                if (gunHeat[slot] >= 1f)
                    gunLock[slot] = loadout.GunRecover;
                mlg.Gun();
                break;
            case (int)Weapon.Laser:
                nextFire[slot] = now + loadout.LaserInterval;
                FireLaser(slot);
                mlg.Laser();
                break;
        }
    }

    void FireLaser(int slot)
    {
        int width = Math.Max(2, (int)MathF.Round(stage.BulletWidth * 1.35f));
        int height = Math.Max(width + 4, (int)MathF.Round(stage.BulletHeight * 2.35f));
        bool pair = loadout.SlotWeapon(0) == (int)Weapon.Laser && loadout.SlotWeapon(1) == (int)Weapon.Laser;
        float across = pair ? player.Width * (slot == 0 ? -0.14f : 0.14f) : 0f;
        Sprite sprite = assets.Sprites.Get("player-bullet.png", width, height);
        bullets.Add(new Bullet(
            player.X + (player.Width - width) / 2f + across,
            player.Y - height * 0.55f,
            width,
            height,
            stage.BulletSpeed * loadout.LaserSpeedScale,
            1,
            BulletOwner.Player,
            loadout.LaserHit,
            sprite)
        {
            Tint = new Color(255, 36, 28, 255),
        });
    }

    void UpdateFlames(float dt, bool allow)
    {
        bool pair = loadout.SlotWeapon(0) == (int)Weapon.Flame && loadout.SlotWeapon(1) == (int)Weapon.Flame;
        for (int slot = 0; slot < 2; slot++)
        {
            bool armed = loadout.SlotWeapon(slot) == (int)Weapon.Flame;
            bool held = allow && armed && IsMouseButtonDown(slot == 0 ? MouseButton.Left : MouseButton.Right);
            flameOn[slot] = held;
            FlameCone(slot, pair, out float ox, out float oy, out float length, out float muzzle, out _);
            flames[slot].Tick(dt, held, ox, oy, length, muzzle);
            if (!armed)
                continue;

            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemies[i];
                if (!flames[slot].Touch(enemy.X, enemy.Y, enemy.X + enemy.Width, enemy.Y + enemy.Height, out float power, out float hitX, out float hitY, out float reach))
                    continue;

                enemy.Sear(hitX, hitY, dt, reach);
                enemy.Hp -= loadout.FlameDps * dt * power;
                if (enemy.Hp <= 0f)
                    Defeat(enemy, new Vector2(hitX, hitY));
            }
        }
    }

    void DrawFlames(float time)
    {
        if (player == null)
            return;

        for (int slot = 0; slot < 2; slot++)
        {
            if (!flameOn[slot] && !flames[slot].Busy)
                continue;

            flames[slot].Draw(time);
        }
    }

    void FlameCone(int slot, bool pair, out float ox, out float oy, out float length, out float muzzle, out float tip)
    {
        float across = pair ? player.Width * (slot == 0 ? -0.18f : 0.18f) : 0f;
        ox = player.X + player.Width / 2f + across;
        oy = player.Y;
        length = player.Height * loadout.FlameReach;
        muzzle = player.Width * 0.2f;
        tip = muzzle + length * 0.3f;
    }

    void UpdateGuns(float dt)
    {
        for (int slot = 0; slot < 2; slot++)
        {
            if (loadout.SlotWeapon(slot) != (int)Weapon.Machine)
            {
                gunHeat[slot] = 0f;
                gunLock[slot] = 0f;
                continue;
            }

            if (gunLock[slot] > 0f)
            {
                gunLock[slot] = MathF.Max(0f, gunLock[slot] - dt);
                if (gunLock[slot] <= 0f)
                    gunHeat[slot] = 0f;
                continue;
            }

            bool held = IsMouseButtonDown(slot == 0 ? MouseButton.Left : MouseButton.Right);
            if (!held)
                gunHeat[slot] = MathF.Max(0f, gunHeat[slot] - dt / 0.45f);
        }
    }

    void DrawHeat()
    {
        int slot = loadout.SlotWeapon(0) == (int)Weapon.Machine ? 0
            : loadout.SlotWeapon(1) == (int)Weapon.Machine ? 1
            : -1;
        if (slot < 0 || playerFade <= 0f)
            return;

        float shown = gunLock[slot] > 0f ? gunLock[slot] / loadout.GunRecover : gunHeat[slot];
        float barW = player.Width * 0.72f;
        float barH = Math.Max(3f, stage.Unit * 0.04f);
        float x = player.X + (player.Width - barW) / 2f;
        float y = player.Y - barH - stage.Unit * 0.08f;
        var track = new Rectangle(x, y, barW, barH);
        DrawRectangleRec(track, new Color(16, 12, 10, 150));
        if (shown <= 0f)
            return;

        var fill = gunLock[slot] > 0f ? new Color(255, 72, 48, 235) : new Color(255, 168, 64, 230);
        track.Width = barW * Math.Clamp(shown, 0f, 1f);
        DrawRectangleRec(track, fill);
    }

    void FireSpread()
    {
        int count = loadout.SpreadCount;
        float speed = stage.BulletSpeed * (0.92f + loadout.SpreadLevel * 0.04f);
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0f : i / (float)(count - 1) * 2f - 1f;
            bullets.Add(player.Shoot(speed, loadout.SpreadDamage, t * speed * loadout.SpreadFan, t * player.Width * 0.28f, loadout.SpreadScale));
        }
    }

    void FirePierce()
    {
        pierceSerial = pierceSerial == int.MaxValue ? 1 : pierceSerial + 1;
        Bullet bullet = player.Shoot(stage.BulletSpeed * loadout.PierceSpeed, loadout.PierceDamage);
        bullet.PierceId = pierceSerial;
        bullet.DrawScale = 1.4f;
        bullets.Add(bullet);
    }

    void PlayGun()
    {
        if (settings.Mlg)
            mlg.Shot();
        else
            mlg.Pistol();
    }

    void MoveMines()
    {
        for (int i = mines.Count - 1; i >= 0; i--)
        {
            Mine mine = mines[i];
            for (int j = enemies.Count - 1; j >= 0; j--)
            {
                Enemy enemy = enemies[j];
                if (enemy.Fading)
                    continue;

                float dx = mine.X - (enemy.X + enemy.Width / 2f);
                float dy = mine.Y - (enemy.Y + enemy.Height / 2f);
                float reach = mine.Radius + MathF.Min(enemy.Width, enemy.Height) * 0.28f;
                if (dx * dx + dy * dy > reach * reach)
                    continue;

                DamageEnemy(enemy, mine.Damage, new Vector2(mine.X, mine.Y), true);
                mines.RemoveAt(i);
                break;
            }
        }
    }

    void DrawMines()
    {
        foreach (Mine mine in mines)
        {
            DrawCircle((int)mine.X, (int)mine.Y, mine.Radius, new Color(250, 196, 48, 230));
            DrawCircle((int)mine.X, (int)mine.Y, mine.Radius * 0.45f, new Color(40, 36, 28, 255));
        }
    }

    void MoveBullets(float dt)
    {
        for (int i = 0; i < bullets.Count; i++)
        {
            Bullet bullet = bullets[i];
            bullet.X += bullet.Drift * dt;
            bullet.Y -= bullet.Speed * dt * bullet.Direction;
            bullets[i] = bullet;
        }
    }

    void KeepBulletsOnScreen()
    {
        int keep = 0;
        for (int i = 0; i < bullets.Count; i++)
        {
            Bullet bullet = bullets[i];
            float margin = stage.Width * (80f / 1920f);
            if (bullet.Y < -bullet.Height || bullet.Y > stage.Height || bullet.X < -margin || bullet.X > stage.Width + margin)
                continue;

            bullets[keep++] = bullet;
        }

        if (keep < bullets.Count)
            bullets.RemoveRange(keep, bullets.Count - keep);
    }

    void DrawBullets()
    {
        foreach (Bullet bullet in bullets)
            bullet.Draw();
    }

    void MovePickups(float dt)
    {
        if (effectsHeld)
        {
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                if (pickups[i].Y + pickups[i].Height <= 0f)
                    pickups.RemoveAt(i);
            }

            return;
        }

        for (int i = 0; i < pickups.Count; i++)
            pickups[i].Update(dt);
    }

    void CullPickups()
    {
        int keep = 0;
        for (int i = 0; i < pickups.Count; i++)
        {
            if (pickups[i].Y > stage.Height)
                continue;

            pickups[keep++] = pickups[i];
        }

        if (keep < pickups.Count)
            pickups.RemoveRange(keep, pickups.Count - keep);
    }

    void DrawPickups()
    {
        foreach (Pickup pickup in pickups)
            pickup.Draw();
    }

    void MoveRockets(float dt)
    {
        for (int i = rockets.Count - 1; i >= 0; i--)
        {
            Rocket rocket = rockets[i];
            rocket.Fly(dt, enemies, stage);
            if (rocket.Offscreen(stage))
            {
                rockets.RemoveAt(i);
                continue;
            }

            Enemy? hit = rocket.Hit(enemies);
            if (hit == null)
                continue;

            DamageEnemy(hit, rocket.Damage, new Vector2(rocket.X + rocket.Width / 2f, rocket.Y + rocket.Height / 2f), true);
            RemoveRocket(i);
        }
    }

    void RemoveRocket(int index)
    {
        mlg.StopRocketLaunch(rockets[index].LaunchSlot);
        rockets.RemoveAt(index);
    }

    void SilenceRockets()
    {
        foreach (Rocket rocket in rockets)
            mlg.StopRocketLaunch(rocket.LaunchSlot);
        rockets.Clear();
    }

    void DrawRockets(float time)
    {
        foreach (Rocket rocket in rockets)
            rocket.Draw(assets.RocketAnim, time);
    }

    void ReleaseIncoming(float dt)
    {
        for (int i = incoming.Count - 1; i >= 0; i--)
        {
            Arrival arrival = incoming[i];
            arrival.Y += arrival.Speed * dt;
            if (arrival.Y + arrival.Pixels < -arrival.Pixels * 0.15f)
                continue;

            enemies.Add(Enemy.Create(
                arrival.X,
                arrival.Y - arrival.Speed * dt,
                arrival.Size,
                arrival.Size,
                arrival.Damage,
                arrival.MaxHp,
                stage,
                assets,
                arrival.Image,
                arrival.SpeedScale,
                arrival.ShotCooldown,
                arrival.BulletSpeedScale));
            incoming.RemoveAt(i);
        }
    }

    void MoveEnemies(float dt, double now, bool allowShots)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            if (enemy.Fading)
            {
                enemy.TickFade(dt);
                continue;
            }

            enemy.Update(dt);
            if (allowShots && enemy.Shoot(now, enemy.Y > -enemy.Height / 1.5f && enemy.Y < stage.Height) is Bullet shot)
            {
                bullets.Add(shot);
                mlg.EnemyShot();
            }
        }
    }

    void FadeEnemies(float dt)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i].Fading)
                enemies[i].TickFade(dt);
        }
    }

    void CullEnemies()
    {
        int keep = 0;
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            if (enemy.Fading)
            {
                if (enemy.Fade <= 0f)
                {
                    enemy.Release();
                    continue;
                }
            }
            else if (enemy.Y > stage.Height)
            {
                enemy.Release();
                continue;
            }

            enemies[keep++] = enemy;
        }

        if (keep < enemies.Count)
            enemies.RemoveRange(keep, enemies.Count - keep);
    }

    void DrawEnemies(float time)
    {
        foreach (Enemy enemy in enemies)
        {
            if (enemy.Fading)
                enemy.Draw(time, enemy.Fade);
        }

        foreach (Enemy enemy in enemies)
        {
            if (!enemy.Fading)
                enemy.Draw(time);
        }
    }

    void DrawShips()
    {
        float time = (float)GetTime();
        DrawBullets();
        DrawMines();
        DrawEnemies(time);
        DrawPickups();
        DrawRockets(time);
        if (playerFade > 0f && !lost)
            player.Draw(time, playerFade);
        DrawHeat();
    }

    void DrawFps()
    {
        string text = $"{GetFPS()} FPS";
        float size = Math.Clamp(ui.Height * 0.022f, 16f, 24f);
        float spacing = Ui.Spacing(size);
        Font face = assets.Glyphs.For(size);
        float x = ui.Unit * 0.35f;
        float y = ui.Unit * 0.22f;
        DrawTextEx(face, text, new Vector2(x, y), size, spacing, new Color(230, 234, 240, 230));
    }

    void DrawCoins()
    {
        int icon = Math.Max(22, ui.ShipPixels / 3);
        Sprite coin = assets.Sprites.GetFitted("coin.png", icon);
        string text = loadout.Coins.ToString();
        float size = Math.Clamp(ui.Height * 0.024f, 16f, 26f);
        float spacing = Ui.Spacing(size);
        Font face = assets.Glyphs.For(size);
        Vector2 measured = MeasureTextEx(face, text, size, spacing);
        float pad = size * 0.45f;
        float chipW = coin.Texture.Width + measured.X + pad * 3f;
        float chipH = Math.Max(coin.Texture.Height, measured.Y) + pad * 1.4f;
        float x = ui.Unit * 0.35f;
        float y = ui.Unit * 0.32f + (settings.ShowFps ? Math.Clamp(ui.Height * 0.03f, 22f, 32f) : 0f);
        DrawRectangleRounded(new Rectangle(x, y, chipW, chipH), 0.35f, 8, new Color(16, 20, 28, 110));
        coin.Draw(x + pad + coin.Texture.Width / 2f, y + chipH / 2f, coin.Texture.Width, coin.Texture.Height, 0, Color.White);
        DrawTextEx(face, text, new Vector2(x + pad * 2f + coin.Texture.Width, y + (chipH - measured.Y) / 2f), size, spacing, new Color(230, 234, 240, 230));
    }

    void DrawPlayerHealth()
    {
        if (playerFade <= 0.99f)
            return;

        float width = ui.Unit * 2f;
        float height = ui.Unit / 15f * 2f;
        player.Health.X = ui.Width - width - ui.Unit * 0.35f;
        player.Health.Y = ui.Unit * 0.32f;
        player.Health.Width = width;
        player.Health.Height = height;
        player.Health.Draw();
    }

    bool LivingEnemy()
    {
        foreach (Enemy enemy in enemies)
        {
            if (!enemy.Fading)
                return true;
        }

        return false;
    }

    bool FadingEnemy()
    {
        foreach (Enemy enemy in enemies)
        {
            if (enemy.Fading)
                return true;
        }

        return false;
    }

    void ResolvePickups()
    {
        if (!settings.Mlg || effectsHeld)
            return;

        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            Pickup pickup = pickups[i];
            bool collected = pickup.Touches(player);
            if (!collected)
            {
                for (int b = bullets.Count - 1; b >= 0; b--)
                {
                    Bullet bullet = bullets[b];
                    if (bullet.Owner != BulletOwner.Player || !pickup.Hits(bullet))
                        continue;

                    RemoveLastSwap(bullets, b);
                    collected = true;
                    break;
                }
            }

            if (!collected)
                continue;

            mlg.Collect(pickup.Kind, new Vector2(pickup.ShownX + pickup.Width / 2f, pickup.Y + pickup.Height / 2f));
            pickups.RemoveAt(i);
        }
    }

    void DamageEnemy(Enemy enemy, float amount, Vector2 hit, bool rocket)
    {
        if (enemy.Fading)
            return;

        if (rocket)
            mlg.Impact();
        else
            mlg.BulletHit();

        bool boss = enemy.Width >= stage.ShipPixels * 1.7f;
        bool huge = enemy.Width >= stage.ShipPixels * 2.6f;
        int hitsToLight = boss ? (enemy.Width >= stage.ShipPixels * 3f ? 4 : 3) : 1;
        enemy.Hp -= enemy.Soak(hit.X, hit.Y, amount, hitsToLight);
        if (enemy.Hp > 0)
        {
            if (rocket)
            {
                float span = 150f * Loadout.Max * 0.38f;
                float t = Math.Clamp((amount - 150f) / span, 0f, 1f);
                mlg.ImpactBlast(hit, stage.ShipPixels * (0.28f + t * 0.62f), settings.Mlg && mlg.Rainbow);
                if (settings.Mlg)
                    mlg.ShowTarget(hit);
            }
            else if (settings.Mlg)
                mlg.Hit(hit);
            if (!rocket)
                enemy.ApplySlow(loadout.SlowPace, loadout.SlowSeconds, hit.X, hit.Y, stage.ShipPixels * 1.12f / loadout.SlowReach);
            return;
        }

        Defeat(enemy, hit);
    }

    void Defeat(Enemy enemy, Vector2 hit)
    {
        if (enemy.Fading)
            return;

        if (settings.Mlg)
            mlg.Kill(hit);

        bool boss = enemy.Width >= stage.ShipPixels * 1.7f;
        bool huge = enemy.Width >= stage.ShipPixels * 2.6f;
        int bursts = 1;
        float spread = 0f;
        if (boss)
        {
            int across = Math.Max(1, (int)MathF.Round(enemy.Width / (float)Math.Max(1, stage.ShipPixels)));
            bursts = Math.Clamp(across + (huge ? 3 : 2), huge ? 5 : 3, 8);
            spread = enemy.Width;
        }

        var at = new Vector2(enemy.X + enemy.Width / 2f, enemy.Y + enemy.Height / 2f);
        wrecks.Break(enemy.Sprite, enemy.X, enemy.Y, enemy.Width, enemy.Height, hit, enemy.IceAt);
        mlg.Explode(at, stage.ShipPixels, bursts, settings.Mlg, boss, huge, settings.Mlg && mlg.Rainbow, spread);
        loadout.Coins += Math.Max(5, (int)(enemy.MaxHp / 15f * loadout.LootScale));
        enemy.Release();
        enemies.Remove(enemy);
    }

    void KillPlayer()
    {
        if (playerDying)
            return;

        player.Hp = 0;
        playerDying = true;
        playerFade = 1f;
        var at = new Vector2(player.X + player.Width / 2f, player.Y + player.Height / 2f);
        wrecks.Break(player.Sprite, player.X, player.Y, player.Width, player.Height, at);
        if (settings.Mlg)
            mlg.Hurt(true);
        mlg.Explode(at, player.Width, 1, settings.Mlg, false, colored: settings.Mlg && mlg.Rainbow);
    }

    void ResolveHits()
    {
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            Bullet bullet = bullets[i];
            if (bullet.Owner == BulletOwner.Player)
            {
                for (int j = enemies.Count - 1; j >= 0; j--)
                {
                    Enemy enemy = enemies[j];
                    if (enemy.Fading || !bullet.Hits(enemy.X, enemy.Y, enemy.Width, enemy.Height, enemy.Sprite.Mask))
                        continue;

                    if (bullet.PierceId != 0 && enemy.PierceSeen == bullet.PierceId)
                        continue;

                    bool pierce = bullet.PierceId != 0;
                    if (pierce)
                        enemy.PierceSeen = bullet.PierceId;
                    DamageEnemy(enemy, bullet.Damage, new Vector2(bullet.X + bullet.Width / 2f, bullet.Y + bullet.Height / 2f), false);
                    if (pierce)
                        continue;

                    RemoveLastSwap(bullets, i);
                    break;
                }
            }
            else if (!playerDying && bullet.Hits(player.X, player.Y, player.Width, player.Height, player.Sprite.Mask))
            {
                RemoveLastSwap(bullets, i);
                player.Hp -= player.Soak(bullet.X + bullet.Width / 2f, bullet.Y + bullet.Height / 2f, bullet.Damage) * loadout.DamageTaken;
                mlg.BulletHit();
                mlg.Nudge(3.2f);
                if (player.Hp <= 0)
                    KillPlayer();
                else if (settings.Mlg)
                    mlg.Hurt(false);
            }
        }
    }

    struct Mine
    {
        public float X;
        public float Y;
        public float Radius;
        public float Damage;
    }

    static void RemoveLastSwap<T>(List<T> list, int index)
    {
        int last = list.Count - 1;
        list[index] = list[last];
        list.RemoveAt(last);
    }

    void EnsureFrame()
    {
        if (frameOn && frame.Texture.Width == stage.Width && frame.Texture.Height == stage.Height)
            return;

        if (frameOn)
            UnloadRenderTexture(frame);

        frame = LoadRenderTexture(stage.Width, stage.Height);
        SetTextureFilter(frame.Texture, TextureFilter.Point);
        frameOn = true;
    }

    (float Scale, float X, float Y, float Width, float Height) FrameFit()
    {
        float screenW = GetScreenWidth();
        float screenH = GetScreenHeight();
        float scale = Math.Min(screenW / stage.Width, screenH / stage.Height);
        float width = stage.Width * scale;
        float height = stage.Height * scale;
        return (scale, (screenW - width) / 2f, (screenH - height) / 2f, width, height);
    }

    void UpdatePauseBlur(float dt)
    {
        if (screen == Screen.Menu)
        {
            pauseBlur = 0f;
            return;
        }

        float target = paused ? 1f : 0f;
        pauseBlur += (target - pauseBlur) * (1f - MathF.Exp(-dt * 8f));
        if (MathF.Abs(target - pauseBlur) < 0.004f)
            pauseBlur = target;
    }

    float EasedPause()
    {
        float t = Math.Clamp(pauseBlur, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    void EnsureView()
    {
        int width = Math.Max(1, GetScreenWidth());
        int height = Math.Max(1, GetScreenHeight());
        if (viewOn && view.Texture.Width == width && view.Texture.Height == height)
            return;

        if (viewOn)
            UnloadRenderTexture(view);

        view = LoadRenderTexture(width, height);
        SetTextureFilter(view.Texture, TextureFilter.Point);
        viewOn = true;
    }

    Camera2D ScreenView(Camera2D world)
    {
        var fit = FrameFit();
        float shakeX = world.Offset.X - stage.Width / 2f;
        float shakeY = world.Offset.Y - stage.Height / 2f;
        return new Camera2D
        {
            Offset = new Vector2(fit.X + fit.Width / 2f + shakeX * fit.Scale, fit.Y + fit.Height / 2f + shakeY * fit.Scale),
            Target = world.Target,
            Rotation = world.Rotation,
            Zoom = fit.Scale * world.Zoom,
        };
    }

    void ComposeMission(Camera2D worldCam)
    {
        EnsureView();
        BeginTextureMode(view);
        ClearBackground(Color.Black);
        var fit = FrameFit();
        SetTextureFilter(frame.Texture, TextureFilter.Point);
        DrawTexturePro(
            frame.Texture,
            new Rectangle(0, 0, frame.Texture.Width, -frame.Texture.Height),
            new Rectangle(fit.X, fit.Y, fit.Width, fit.Height),
            Vector2.Zero,
            0,
            Color.White);
        BeginMode2D(ScreenView(worldCam));
        DrawBattlefield();
        mlg.DrawExplosions(assets);
        mlg.DrawMarkers(assets);
        mlg.DrawWorldFx(assets, stage);
        EndMode2D();
        EndTextureMode();
    }

    void DrawView()
    {
        SetTextureFilter(view.Texture, TextureFilter.Point);
        var source = new Rectangle(0, 0, view.Texture.Width, -view.Texture.Height);
        var dest = new Rectangle(0, 0, GetScreenWidth(), GetScreenHeight());
        DrawTexturePro(view.Texture, source, dest, Vector2.Zero, 0, Color.White);
        DrawBlur(dest);
    }

    void EnsureBlur(int width, int height)
    {
        if (!blurShaderOn)
        {
            blurShader = LoadShaderFromMemory(null, BlurFragment);
            blurDirLoc = GetShaderLocation(blurShader, "direction");
            blurShaderOn = blurShader.Id != 0;
        }

        width = Math.Max(2, width);
        height = Math.Max(2, height);
        if (blurOn && blurMid.Texture.Width == width && blurMid.Texture.Height == height)
            return;

        if (blurOn)
        {
            UnloadRenderTexture(blurMid);
            UnloadRenderTexture(blurSoft);
        }

        blurMid = LoadRenderTexture(width, height);
        blurSoft = LoadRenderTexture(width, height);
        SetTextureFilter(blurMid.Texture, TextureFilter.Bilinear);
        SetTextureFilter(blurSoft.Texture, TextureFilter.Bilinear);
        blurOn = true;
    }

    void CaptureBlur(Texture2D source)
    {
        EnsureBlur(source.Width, source.Height);
        if (!blurShaderOn)
            return;

        SetTextureFilter(source, TextureFilter.Bilinear);
        CopyBlur(source, blurMid);

        float pixel = Math.Max(1f, source.Width / 1920f);
        float[] spacing = [1.1f * pixel, 2.4f * pixel];
        Texture2D current = blurMid.Texture;
        bool inMid = true;
        foreach (float space in spacing)
        {
            BlurAxis(current, inMid ? blurSoft : blurMid, new Vector2(space / source.Width, 0f));
            inMid = !inMid;
            current = inMid ? blurMid.Texture : blurSoft.Texture;
            BlurAxis(current, inMid ? blurSoft : blurMid, new Vector2(0f, space / source.Height));
            inMid = !inMid;
            current = inMid ? blurMid.Texture : blurSoft.Texture;
        }

        SetTextureFilter(source, TextureFilter.Point);
    }

    static void CopyBlur(Texture2D from, RenderTexture2D to)
    {
        BeginTextureMode(to);
        ClearBackground(Color.Black);
        DrawTexturePro(from, new Rectangle(0, 0, from.Width, -from.Height), new Rectangle(0, 0, to.Texture.Width, to.Texture.Height), Vector2.Zero, 0, Color.White);
        EndTextureMode();
    }

    void BlurAxis(Texture2D from, RenderTexture2D to, Vector2 direction)
    {
        SetShaderValue(blurShader, blurDirLoc, direction, ShaderUniformDataType.Vec2);
        SetTextureFilter(from, TextureFilter.Bilinear);
        BeginTextureMode(to);
        ClearBackground(Color.Black);
        BeginShaderMode(blurShader);
        DrawTexturePro(from, new Rectangle(0, 0, from.Width, -from.Height), new Rectangle(0, 0, to.Texture.Width, to.Texture.Height), Vector2.Zero, 0, Color.White);
        EndShaderMode();
        EndTextureMode();
    }

    const string BlurFragment = """
        #version 330
        in vec2 fragTexCoord;
        in vec4 fragColor;
        uniform sampler2D texture0;
        uniform vec4 colDiffuse;
        uniform vec2 direction;
        out vec4 finalColor;
        void main()
        {
            float weight[5] = float[](0.227027, 0.1945946, 0.1216216, 0.054054, 0.016216);
            vec2 uv = fragTexCoord;
            vec4 color = texture(texture0, uv) * weight[0];
            for (int i = 1; i < 5; i++)
            {
                vec2 step = direction * float(i);
                color += texture(texture0, uv + step) * weight[i];
                color += texture(texture0, uv - step) * weight[i];
            }
            finalColor = color * colDiffuse * fragColor;
        }
        """;

    void BlitFrame()
    {
        SetTextureFilter(frame.Texture, TextureFilter.Point);
        var fit = FrameFit();
        var source = new Rectangle(0, 0, frame.Texture.Width, -frame.Texture.Height);
        var dest = new Rectangle(fit.X, fit.Y, fit.Width, fit.Height);
        DrawTexturePro(frame.Texture, source, dest, Vector2.Zero, 0, Color.White);
        DrawBlur(dest);
    }

    void DrawBlur(Rectangle dest)
    {
        if (pauseBlur <= 0.001f || !blurOn || !blurShaderOn)
            return;

        SetTextureFilter(blurMid.Texture, TextureFilter.Bilinear);
        var soft = new Rectangle(0, 0, blurMid.Texture.Width, -blurMid.Texture.Height);
        int alpha = (int)(EasedPause() * 255f);
        DrawTexturePro(blurMid.Texture, soft, dest, Vector2.Zero, 0, new Color(255, 255, 255, alpha));
    }

    static unsafe void ApplyWindowIcon()
    {
        string path = Path.Combine(AppPaths.Root, "assets", "icon.ico");
        byte[] file = File.ReadAllBytes(path);
        int offset = BitConverter.ToInt32(file, 18);
        int width = BitConverter.ToInt32(file, offset + 4);
        int height = BitConverter.ToInt32(file, offset + 8) / 2;
        int header = BitConverter.ToInt32(file, offset);
        int pixels = offset + header;
        byte[] rgba = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            int src = pixels + (height - 1 - y) * width * 4;
            int dst = y * width * 4;
            for (int x = 0; x < width; x++)
            {
                rgba[dst] = file[src + 2];
                rgba[dst + 1] = file[src + 1];
                rgba[dst + 2] = file[src];
                rgba[dst + 3] = file[src + 3];
                src += 4;
                dst += 4;
            }
        }

        fixed (byte* raw = rgba)
        {
            SetWindowIcon(new Image
            {
                Data = raw,
                Width = width,
                Height = height,
                Mipmaps = 1,
                Format = PixelFormat.UncompressedR8G8B8A8,
            });
        }
    }

    void ApplyFps()
    {
        if (settings.Fps < 0)
        {
            if (IsWindowState(ConfigFlags.VSyncHint))
                ClearWindowState(ConfigFlags.VSyncHint);
            SetTargetFPS(0);
            return;
        }

        if (!IsWindowState(ConfigFlags.VSyncHint))
            SetWindowState(ConfigFlags.VSyncHint);
        if (settings.Fps == 0)
            SetTargetFpsToMonitor();
        else
            SetTargetFPS(settings.Fps);
    }

    static void SetTargetFpsToMonitor()
    {
        int refresh = GetMonitorRefreshRate(GetCurrentMonitor());
        SetTargetFPS(refresh < 30 ? 60 : refresh);
    }

    void EnterFullscreen()
    {
        ReleaseExclusive();
        int monitor = GetCurrentMonitor();
        int width = GetMonitorWidth(monitor);
        int height = GetMonitorHeight(monitor);
        Vector2 origin = GetMonitorPosition(monitor);
        if (!IsWindowState(ConfigFlags.UndecoratedWindow))
            SetWindowState(ConfigFlags.UndecoratedWindow);
        SetWindowSize(width, height);
        SetWindowPosition((int)origin.X, (int)origin.Y);
    }

    void LeaveFullscreen()
    {
        ReleaseExclusive();
        if (IsWindowState(ConfigFlags.UndecoratedWindow))
            ClearWindowState(ConfigFlags.UndecoratedWindow);

        var size = settings.Output;
        SetWindowSize(size.Width, size.Height);
        int monitor = GetCurrentMonitor();
        Vector2 origin = GetMonitorPosition(monitor);
        SetWindowPosition(
            (int)origin.X + Math.Max(0, (GetMonitorWidth(monitor) - size.Width) / 2),
            (int)origin.Y + Math.Max(0, (GetMonitorHeight(monitor) - size.Height) / 2));
    }

    static void ReleaseExclusive()
    {
        if (IsWindowState(ConfigFlags.FullscreenMode))
            ToggleFullscreen();
        if (IsWindowState(ConfigFlags.BorderlessWindowMode))
            ToggleBorderlessWindowed();
    }

    void ApplyDisplay()
    {
        settings.RefreshModes();
        bool covered = IsWindowState(ConfigFlags.UndecoratedWindow)
            || IsWindowState(ConfigFlags.FullscreenMode)
            || IsWindowState(ConfigFlags.BorderlessWindowMode);
        if (settings.Fullscreen && !covered)
            EnterFullscreen();
        else if (!settings.Fullscreen && covered)
            LeaveFullscreen();
        SetTargetFpsToMonitor();
    }
}
