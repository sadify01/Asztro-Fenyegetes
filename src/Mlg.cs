namespace AsztroFenyegetes;

sealed class Mlg
{
    readonly Dictionary<string, Sound> clips = new();
    readonly Dictionary<string, Sound[]> pools = new();
    readonly Dictionary<string, int> poolCursor = new();
    readonly Dictionary<string, Music> tracks = new();
    readonly List<Pop> shouts = new(24);
    Sound[] rocketLaunches = [];
    bool[] rocketLaunchBusy = [];
    readonly List<Burst> bursts = new(24);
    readonly List<Target> targets = new(16);
    Music? playing;
    DropInfo? rush;
    string[] words = [];
    bool ready;
    float left;
    float fadeZoom;
    float spin;
    float time;
    float shoutTimer;
    float trauma;
    float bump;
    bool previewHold;
    float flash;
    float noiseWait;
    float throb;
    float winDelay = -1f;
    float shakeRoll;
    float shakeRollGoal;
    Vector2 shake;
    Vector2 shakeGoal;
    Color flashColor = new(255, 40, 40, 255);
    Color flashTarget = new(255, 40, 40, 255);
    float washR;
    float washG;
    float washB;
    float washA;
    float washHue;
    int viewWidth = 1280;
    int viewHeight = 720;
    float motionPhase;
    float motionSpin;
    float motionDir = 1f;
    float motionJitter = 1f;
    float songTime;
    float songGoal;
    bool songHeard;
    float effectGain = 1f;
    float musicGain = 1f;
    float uiGain = 1f;
    bool mlgOn;

    public float EnemyScale => left > 0 && rush != null ? rush.Enemy : 1f;
    public float PlayerScale => left > 0 && rush != null ? rush.Player : 1f;
    public float ScrollScale => left > 0 && rush != null ? rush.Scroll : 1f;
    public string Label => left > 0 && words.Length > 0 ? $"{words[0]}   {Math.Ceiling(left):0}" : "";
    public bool Rainbow => left > 0 && rush != null && rush.Sprite == "mlg/frog-weed.png";
    public bool Exploding => bursts.Count > 0;
    public bool WantsOverlay => left > 0 || flash > 0 || shouts.Count > 0 || targets.Count > 0;

    public void Load()
    {
        InitAudioDevice();
        SetMasterVolume(0.8f);
        string directory = Path.Combine(AppPaths.Root, "assets", "mlg");
        LoadPool(directory, "mlg-shot.mp3", 4);
        LoadPool(directory, "hitmarker.mp3", 6);
        foreach (string name in new[] { "kill.mp3", "win.mp3", "death.mp3" })
            clips[name] = LoadClip(directory, name);

        foreach (string name in new[] { "doritos.mp3", "dew.mp3", "illuminati.mp3", "frog.mp3", "airhorn.mp3", "sanic.mp3", "weed.mp3" })
            tracks[name] = LoadTrack(directory, name);

        string sounds = Path.Combine(AppPaths.Root, "assets", "sounds");
        LoadPool(sounds, "rocket-hit.mp3", 4);
        LoadPool(sounds, "bullet-hit.mp3", 4);
        LoadPool(sounds, "ship-explosion.mp3", 3);
        LoadPool(sounds, "mlg-explosion.mp3", 4);
        clips["boss-explosion.mp3"] = LoadClip(sounds, "boss-explosion.mp3");
        clips["huge-explosion.mp3"] = LoadClip(sounds, "huge-explosion.mp3");
        LoadPool(sounds, "laser.mp3", 4);
        LoadPool(sounds, "shot.mp3", 8);
        LoadPool(sounds, "ui-move.mp3", 4);
        LoadPool(sounds, "ui-confirm.mp3", 3);
        LoadPool(sounds, "ui-back.mp3", 4);
        rocketLaunches = new Sound[6];
        rocketLaunchBusy = new bool[6];
        for (int i = 0; i < rocketLaunches.Length; i++)
            rocketLaunches[i] = LoadClip(sounds, "rocket-launch.mp3");

        ready = true;
    }

    public void ApplyAudio(float master, float effects, float music, float ui)
    {
        if (!ready)
            return;

        SetMasterVolume(Math.Clamp(master, 0f, 1f));
        effectGain = Math.Clamp(effects, 0f, 1f);
        musicGain = Math.Clamp(music, 0f, 1f);
        uiGain = Math.Clamp(ui, 0f, 1f);
        if (playing is Music track)
            SetMusicVolume(track, 0.9f * musicGain);
    }

    public void Unload()
    {
        if (!ready)
            return;

        StopTrack();
        foreach (Sound sound in clips.Values)
            UnloadSound(sound);
        foreach (Sound[] pool in pools.Values)
        {
            foreach (Sound sound in pool)
                UnloadSound(sound);
        }

        foreach (Sound sound in rocketLaunches)
            UnloadSound(sound);

        foreach (Music music in tracks.Values)
            UnloadMusicStream(music);
        CloseAudioDevice();
        ready = false;
    }

    public void Update(float dt, bool enabled, bool preview, Stage view)
    {
        mlgOn = enabled;
        viewWidth = view.Width;
        viewHeight = view.Height;
        time += dt;
        ReleaseFinishedLaunches();
        if (!enabled)
        {
            ClearRush();
            shouts.Clear();
            flash = 0;
            fadeZoom = 0;
            winDelay = -1f;
            if (!preview)
                trauma = MathF.Max(0f, trauma - dt * 1.6f);
        }
        else
        {

        bool rushing = rush != null && (left > 0 || songHeard || playing != null);
        if (rushing)
        {
            bool ended = false;
            if (playing is Music music)
            {
                UpdateMusicStream(music);
                if (IsMusicStreamPlaying(music))
                {
                    songHeard = true;
                    songTime += dt;
                    left = MathF.Max(0.1f, songGoal - songTime);
                }
                else if (songHeard)
                    ended = true;
            }
            else
            {
                left -= dt;
                ended = left <= 0;
            }

            if (ended)
                ClearRush();
            else if (rush != null)
            {
                float sustain = rush.Shake * 0.5f;
                trauma = MathF.Max(sustain, trauma - dt * 0.7f);
                throb -= dt;
                if (throb <= 0f)
                {
                    throb = 0.1f + Random.Shared.NextSingle() * 0.18f;
                    trauma = MathF.Min(1f, trauma + rush.Shake * 0.28f);
                }

                fadeZoom = MathF.Max(rush.Zoom * 0.3f, fadeZoom - dt * 0.9f);
                spin += dt * (70f + rush.Roll * 6f);
                shoutTimer -= dt;
                if (shoutTimer <= 0 && words.Length > 0 && rush.Sprite != "mlg/frog-weed.png")
                {
                    shoutTimer = 0.7f;
                    Shout(words[Random.Shared.Next(words.Length)], new Vector2(
                        Random.Shared.Next(90, Math.Max(91, viewWidth - 90)),
                        Random.Shared.Next(90, Math.Max(91, viewHeight - 90))), 42f);
                }
            }
        }
        else if (preview)
        {
            trauma = 0.72f;
            fadeZoom = 0.02f;
        }
        else
        {
            trauma = MathF.Max(0f, trauma - dt * 1.6f);
            fadeZoom = MathF.Max(0f, fadeZoom - dt * 1.3f);
        }
        }

        if (preview)
        {
            trauma = 0.72f;
            fadeZoom = 0.02f;
            previewHold = true;
        }
        else if (previewHold)
        {
            previewHold = false;
            if (rush == null)
            {
                trauma = 0f;
                fadeZoom = 0f;
                bump = 0f;
                shake = Vector2.Zero;
                shakeGoal = Vector2.Zero;
                shakeRoll = 0f;
                shakeRollGoal = 0f;
            }
        }

        bump *= MathF.Exp(-dt * 7f);
        if (bump < 0.15f)
            bump = 0f;

        if (winDelay >= 0f)
        {
            winDelay -= dt;
            if (winDelay <= 0f)
            {
                winDelay = -1f;
                PlayClip("win.mp3", 0.9f);
            }
        }

        UpdateWash(dt);
        Fade(dt);
    }

    public void Nudge(float pixels)
    {
        if (mlgOn)
            pixels *= 2.8f;
        bump = MathF.Max(bump, pixels);
    }

    public Camera2D View(Stage stage, float shakeScale)
    {
        float power = trauma * trauma;
        noiseWait -= GetFrameTime();
        if (noiseWait <= 0f)
        {
            noiseWait = 0.035f + Random.Shared.NextSingle() * 0.03f;
            float pixel = stage.Width / 1920f;
            float mlgReach = power < 0.001f ? 0f : (16f + power * 52f) * shakeScale * pixel;
            float reach = MathF.Max(mlgReach, bump * shakeScale * pixel);
            shakeGoal = new Vector2(NextSigned() * reach, NextSigned() * reach * 0.7f);
            float tilt = (1.6f + (left > 0 && rush != null ? rush.Roll * 0.35f : 0f)) * shakeScale;
            shakeRollGoal = NextSigned() * tilt * power;
        }

        float follow = 1f - MathF.Exp(-GetFrameTime() * 26f);
        shake = Vector2.Lerp(shake, shakeGoal, follow);
        shakeRoll += (shakeRollGoal - shakeRoll) * follow;
        return new Camera2D
        {
            Offset = new Vector2(stage.Width / 2f + shake.X, stage.Height / 2f + shake.Y),
            Target = new Vector2(stage.Width / 2f, stage.Height / 2f),
            Rotation = shakeRoll,
            Zoom = 1f + fadeZoom * shakeScale,
        };
    }

    static float NextSigned() => Random.Shared.NextSingle() * 2f - 1f;

    float CopyDir(int index) => ((index + (motionDir < 0f ? 1 : 0)) % 2 == 0 ? 1f : -1f);

    public void DrawWorldFx(Assets assets, Stage stage)
    {
        if (flash > 0)
            DrawRectangle(0, 0, stage.Width, stage.Height, new Color((int)flashColor.R, (int)flashColor.G, (int)flashColor.B, (int)(flash * 130)));

        if (left > 0 && rush != null)
            DrawRush(assets, stage, rush);
    }

    public void DrawInterface(Glyphs font, Stage stage)
    {
        if (left > 0 && rush != null && rush.Shake >= 0.7f)
            DrawGlasses(font, stage);

        foreach (Pop shout in shouts)
        {
            float rise = shout.Life > 2f ? 0f : (0.85f - shout.Life) * 70f;
            byte alpha = (byte)(Math.Clamp(shout.Life / 0.25f, 0f, 1f) * 255);
            var color = new Color(shout.Color.R, shout.Color.G, shout.Color.B, alpha);
            Font face = font.For(shout.Size);
            Vector2 size = MeasureTextEx(face, shout.Text, shout.Size, Ui.Spacing(shout.Size));
            var at = new Vector2(shout.At.X - size.X / 2f, shout.At.Y - size.Y / 2f - rise);
            DrawTextPro(face, shout.Text, at, Vector2.Zero, shout.Spin, shout.Size, Ui.Spacing(shout.Size), color);
        }
    }

    public void Collect(Drop drop, Vector2 at)
    {
        ClearRush();
        DropInfo info = DropCatalog.Get(drop);
        rush = info;
        words = info.Words;
        songGoal = MathF.Max(0.4f, info.TrackSeconds);
        songTime = 0f;
        left = songGoal;
        trauma = MathF.Min(1f, info.Shake * 0.45f + 0.55f);
        fadeZoom = info.Zoom + 0.1f;
        noiseWait = 0f;
        throb = 0.2f;
        flash = Math.Clamp(0.35f + info.Shake * 0.5f, 0.35f, 1f);
        flashTarget = info.Tint;
        shoutTimer = 0.15f;
        motionPhase = Random.Shared.NextSingle() * MathF.Tau;
        motionSpin = Random.Shared.NextSingle() * MathF.Tau;
        motionDir = Random.Shared.Next(2) == 0 ? 1f : -1f;
        motionJitter = 0.7f + Random.Shared.NextSingle() * 0.7f;
        if (info.Track != null)
            StartTrack(info.Track);
        if (drop == Drop.Weed)
        {
            words = [];
            Shout("SMOKE WEED EVERY DAY", new Vector2(viewWidth / 2f, viewHeight * 0.18f), 52f, 100f);
        }
        else if (words.Length > 0)
            Shout(words[0], at, 68f);
    }

    public void ClearRush()
    {
        left = 0;
        rush = null;
        words = [];
        StopTrack();
        shouts.Clear();
        winDelay = -1f;
    }

    public void ClearExplosions() => bursts.Clear();

    public void ScaleSpace(float scale)
    {
        for (int i = 0; i < bursts.Count; i++)
        {
            Burst burst = bursts[i];
            burst.At *= scale;
            burst.Size *= scale;
            bursts[i] = burst;
        }

        for (int i = 0; i < targets.Count; i++)
        {
            Target target = targets[i];
            target.At *= scale;
            target.Size *= scale;
            targets[i] = target;
        }

    }

    public void Shot() => PlayClip("mlg-shot.mp3", 0.5f);

    public void Pistol() => PlayClip("shot.mp3", 0.62f);

    public void Gun() => PlayClip("shot.mp3", 0.16f);

    public void Laser() => PlayClip("laser.mp3", 0.52f);

    public int PlayRocketLaunch()
    {
        if (!ready || rocketLaunches.Length == 0)
            return -1;

        int slot = -1;
        for (int i = 0; i < rocketLaunchBusy.Length; i++)
        {
            if (rocketLaunchBusy[i])
                continue;
            slot = i;
            break;
        }

        if (slot < 0)
            return -1;

        rocketLaunchBusy[slot] = true;
        Sound sound = rocketLaunches[slot];
        StopSound(sound);
        SetSoundVolume(sound, 0.26f * effectGain);
        PlaySound(sound);
        return slot;
    }

    public void StopRocketLaunch(int slot)
    {
        if (slot < 0 || slot >= rocketLaunches.Length)
            return;

        StopSound(rocketLaunches[slot]);
        rocketLaunchBusy[slot] = false;
    }

    void ReleaseFinishedLaunches()
    {
        for (int i = 0; i < rocketLaunchBusy.Length; i++)
        {
            if (rocketLaunchBusy[i] && !IsSoundPlaying(rocketLaunches[i]))
                rocketLaunchBusy[i] = false;
        }
    }

    public void EnemyShot() => PlayClip("shot.mp3", 0.1f);

    public void Impact() => PlayClip("rocket-hit.mp3", 0.9f);

    public void BulletHit() => PlayClip("bullet-hit.mp3", 0.1f);

    public void ImpactBlast(Vector2 at, float size, bool colored)
    {
        float life = 0.38f;
        bursts.Add(new Burst
        {
            At = at,
            Life = life,
            Max = life,
            Size = size,
            Spin = NextSigned() * 8f,
            Gif = !colored,
            Sprite = colored ? ColoredBlasts[Random.Shared.Next(ColoredBlasts.Length)] : "",
        });
        Nudge(5f);
    }

    public void Hit(Vector2 at)
    {
        PlayClip("hitmarker.mp3", 0.7f);
        ShowTarget(at, 62f);
    }

    public void ShowTarget(Vector2 at, float size = 62f)
    {
        if (targets.Count > 14)
            targets.RemoveAt(0);
        targets.Add(new Target
        {
            At = at,
            Life = 0.26f,
            Max = 0.26f,
            Size = size,
            Spin = NextSigned() * 10f,
        });
    }

    public void Kill(Vector2 at)
    {
        PlayClip("hitmarker.mp3", 0.85f);
        PlayClip("kill.mp3", 0.8f);
        ShowTarget(at, 78f);
        Shout(Random.Shared.Next(2) == 0 ? "OHHH" : "GET REKT", at, 54f);
    }

    public void Hurt(bool dead)
    {
        if (!dead)
        {
            PlayClip("hitmarker.mp3", 0.45f);
            return;
        }

        ClearRush();
        PlayClip("death.mp3", 0.9f);
        flash = 0.8f;
        flashTarget = new Color(255, 40, 40, 255);
        Shout("REKT", new Vector2(viewWidth / 2f, viewHeight / 2f), 86f);
    }

    public void Win()
    {
        ClearRush();
        winDelay = 0.16f;
        flash = 0.45f;
        flashTarget = new Color(255, 220, 40, 255);
    }

    public void Click() => PlayClip("hitmarker.mp3", 0.3f);

    public void UiMove() => PlayUi("ui-confirm.mp3", 0.4f);

    public void UiMoveSoft() => PlayUi("ui-confirm.mp3", 0.12f);

    public void UiConfirm() => PlayUi("ui-back.mp3", 0.46f);

    public void UiBack() => PlayUi("ui-move.mp3", 0.4f);

    public void UiPause() => PlayUi("ui-move.mp3", 0.58f);

    public void UiShort() => PlayUi("ui-back.mp3", 0.46f);

    public void DrawMenuFloaters(Assets assets, Stage stage)
    {
        for (int i = 0; i < MenuFiles.Length; i++)
        {
            float speed = 0.45f + i * 0.07f;
            float t = time * speed + i * 1.3f;
            float x = stage.Width * (0.5f + MathF.Sin(t * 1.6f) * 0.46f);
            float y = stage.Height * (0.5f + MathF.Cos(t * 1.05f + i) * 0.42f);
            Stamp(assets, MenuFiles[i], x, y, stage.Width * 0.1f, MathF.Sin(t * 2.2f) * 30f, Color.White);
        }
    }

    void DrawRush(Assets assets, Stage stage, DropInfo info)
    {
        float size = stage.Width * 0.16f;
        switch (info.Sprite)
        {
            case "mlg/sanic.png":
                DashSanic(assets, stage, size);
                break;
            case "mlg/illuminati.png":
                OrbitMarks(assets, info.Sprite, stage, size);
                break;
            case "mlg/frog-weed.png":
                BounceFrogs(assets, stage, size * 1.35f);
                break;
            case "mlg/weed.png":
                DriftWeed(assets, info, stage, size);
                break;
            case "mlg/airhorn.png":
                SpinHorns(assets, stage, size);
                break;
            case "mlg/doritos.png":
                TumbleChips(assets, info, stage, size);
                break;
            default:
                BounceCans(assets, info, stage, size);
                break;
        }
    }

    void DashSanic(Assets assets, Stage stage, float size)
    {
        for (int i = 0; i < 4; i++)
        {
            float dir = CopyDir(i);
            float speed = (1.35f + i * 0.28f) * motionJitter;
            float span = stage.Width + size * 2f;
            float travel = time * stage.Width * speed * dir + motionPhase * 50f + i * span / 4f;
            float wrapped = travel % span;
            if (wrapped < 0f)
                wrapped += span;
            float x = wrapped - size;
            float y = stage.Height * (0.18f + i * 0.18f);
            Stamp(assets, "mlg/sanic.png", x, y, size * (0.85f + i * 0.06f), dir * 8f, Color.White);
        }
    }

    void SpinHorns(Assets assets, Stage stage, float size)
    {
        for (int i = 0; i < 3; i++)
        {
            float dir = CopyDir(i);
            float rate = (140f + i * 110f) * motionJitter;
            float x = stage.Width * (0.22f + i * 0.28f) + MathF.Sin(time * (6f + i * 2f) + motionPhase) * 18f;
            float y = stage.Height * (0.32f + i * 0.16f) + MathF.Sin(time * (9f + i) + motionSpin) * 10f;
            Stamp(assets, "mlg/airhorn.png", x, y, size * (0.7f + i * 0.12f), dir * time * rate, Color.White);
        }
    }

    void TumbleChips(Assets assets, DropInfo info, Stage stage, float size)
    {
        if (info.Mark != null)
        {
            float x = stage.Width * (0.5f + MathF.Sin(time * 0.45f * motionJitter + motionPhase) * 0.18f);
            float y = stage.Height * (0.28f + MathF.Cos(time * 0.3f + motionSpin) * 0.06f);
            Stamp(assets, info.Mark, x, y, size * 1.25f, motionDir * time * 18f, new Color(255, 255, 255, 220));
        }

        for (int i = 0; i < 4; i++)
        {
            float dir = CopyDir(i);
            float tempo = 0.7f + i * 0.22f;
            float span = stage.Width + size * 2f;
            float travel = time * stage.Width * (0.28f + i * 0.08f) * dir * motionJitter + i * span / 4f;
            float wrapped = travel % span;
            if (wrapped < 0f)
                wrapped += span;
            float hop = MathF.Abs(MathF.Sin(time * tempo + motionPhase + i));
            float x = wrapped - size;
            float y = stage.Height * (0.72f - i * 0.04f) - hop * stage.Height * (0.08f + i * 0.05f);
            Stamp(assets, info.Sprite, x, y, size * 0.62f, dir * time * (28f + i * 16f), Color.White);
        }
    }

    void BounceCans(Assets assets, DropInfo info, Stage stage, float size)
    {
        for (int i = 0; i < 3; i++)
        {
            float dir = CopyDir(i);
            float tempo = (1.4f + i * 0.7f) * motionJitter;
            float hop = MathF.Abs(MathF.Sin(time * tempo + motionPhase + i * 0.8f));
            float x = stage.Width * (0.2f + i * 0.3f) + MathF.Sin(time * 0.6f * dir + i) * stage.Width * 0.06f;
            float y = stage.Height * 0.62f - hop * hop * stage.Height * (0.22f + i * 0.08f);
            Stamp(assets, info.Sprite, x, y, size * (0.75f + i * 0.1f), dir * MathF.Sin(time * tempo) * (10f + i * 6f), Color.White);
        }

        if (info.Mark != null)
        {
            float hop = MathF.Abs(MathF.Sin(time * 2.2f * motionJitter + motionSpin));
            float x = stage.Width * (0.5f + MathF.Sin(time * 0.8f * motionDir) * 0.22f);
            float y = stage.Height * 0.4f - hop * stage.Height * 0.16f;
            Stamp(assets, info.Mark, x, y, size, motionDir * time * 40f, Color.White);
        }
    }

    void OrbitMarks(Assets assets, string file, Stage stage, float size)
    {
        for (int i = 0; i < 3; i++)
        {
            float dir = CopyDir(i);
            float speed = (0.45f + i * 0.35f) * motionJitter;
            float angle = dir * time * speed + motionPhase + i * MathF.Tau / 3f;
            float reach = 0.12f + i * 0.1f;
            float x = stage.Width * (0.5f + MathF.Sin(angle) * reach);
            float y = stage.Height * (0.48f + MathF.Cos(angle * (1f + i * 0.15f)) * reach * 0.7f);
            Stamp(assets, file, x, y, size * (0.85f + i * 0.2f), dir * angle * (50f + i * 30f), new Color(255, 255, 255, 220));
        }
    }

    void DriftWeed(Assets assets, DropInfo info, Stage stage, float size)
    {
        for (int i = 0; i < 3; i++)
        {
            float dir = CopyDir(i);
            float tempo = (0.35f + i * 0.16f) * motionJitter;
            float phase = motionPhase + i * 2.1f;
            float x = stage.Width * (0.22f + i * 0.28f) + MathF.Sin(time * tempo + phase) * stage.Width * 0.08f;
            float y = stage.Height * (0.28f + i * 0.16f) + MathF.Cos(time * tempo * 0.7f + phase) * stage.Height * 0.05f;
            Stamp(assets, info.Sprite, x, y, size * (0.85f + i * 0.12f), dir * time * (14f + i * 9f), Color.White);
        }

        if (info.Mark == null)
            return;

        float jointX = stage.Width * (0.5f + MathF.Sin(time * 0.45f * motionDir + motionSpin) * 0.16f);
        float jointY = stage.Height * 0.62f + MathF.Sin(time * 1.1f + motionPhase) * stage.Height * 0.04f;
        Stamp(assets, info.Mark, jointX, jointY, size * 0.7f, motionDir * (18f + MathF.Sin(time * 0.8f) * 8f), Color.White);
    }

    void BounceFrogs(Assets assets, Stage stage, float size)
    {
        string[] frogs = ["mlg/frog-hot.png", "mlg/frog-cold.png", "mlg/frog-weed.png"];
        for (int i = 0; i < frogs.Length; i++)
        {
            float dir = CopyDir(i);
            float tempo = (1.1f + i * 0.85f) * motionJitter;
            float phase = motionPhase + i * 1.9f;
            float hop = MathF.Abs(MathF.Sin(time * tempo + phase));
            float x = stage.Width * (0.18f + i * 0.32f) + MathF.Sin(time * (0.35f + i * 0.4f) * dir + phase) * stage.Width * (0.04f + i * 0.05f);
            float y = stage.Height * (0.36f + (i == 1 ? 0.14f : 0f)) - hop * hop * stage.Height * (0.1f + i * 0.08f);
            float spin = i switch
            {
                0 => dir * MathF.Sin(time * 1.4f + phase) * 16f,
                1 => dir * time * 70f,
                _ => dir * MathF.Sin(time * 3.2f + motionSpin) * 28f,
            };
            Stamp(assets, frogs[i], x, y, size * (0.78f + i * 0.14f), spin, Color.White);
        }
    }

    public Color? BackdropTint()
    {
        if (washA < 2f)
            return null;

        float tone = Math.Clamp(washA / 255f, 0f, 1f);
        return new Color((int)(washR * tone), (int)(washG * tone), (int)(washB * tone), 255);
    }

    void UpdateWash(float dt)
    {
        float targetR, targetG, targetB, targetA;
        if (Rainbow)
        {
            washHue = time * 0.08f;
            Color mid = Hue(washHue, 255);
            targetR = mid.R;
            targetG = mid.G;
            targetB = mid.B;
            targetA = 56f;
        }
        else if (left > 0 && rush != null)
        {
            targetR = rush.Tint.R;
            targetG = rush.Tint.G;
            targetB = rush.Tint.B;
            targetA = 42f;
        }
        else
        {
            targetR = washR;
            targetG = washG;
            targetB = washB;
            targetA = 0f;
        }

        float blend = 1f - MathF.Exp(-dt * 8f);
        washR += (targetR - washR) * blend;
        washG += (targetG - washG) * blend;
        washB += (targetB - washB) * blend;
        washA += (targetA - washA) * blend;
    }

    public void Explode(Vector2 at, float size, int count, bool mlg, bool boss, bool huge = false, bool colored = false, float spread = 0f)
    {
        count = Math.Clamp(count, 1, 8);
        float life = 0.72f;
        float blast = spread > 0f || count == 1 ? size * 1.85f : size * 1.25f;
        float span = spread > 0f ? spread : size;
        for (int i = 0; i < count; i++)
        {
            Vector2 place = at;
            if (spread > 0f)
                place += new Vector2(NextSigned() * span * 0.42f, NextSigned() * span * 0.42f);
            else if (count > 1)
                place += new Vector2((i - (count - 1) * 0.5f) * span / (count - 1), NextSigned() * span * 0.12f);
            bursts.Add(new Burst
            {
                At = place,
                Life = life,
                Max = life,
                Size = blast * (0.9f + Random.Shared.NextSingle() * 0.2f),
                Spin = colored ? NextSigned() * 16f : NextSigned() * 8f,
                Gif = !colored,
                Sprite = colored ? ColoredBlasts[Random.Shared.Next(ColoredBlasts.Length)] : "",
            });
        }

        Nudge(huge ? 13f : boss ? 10f : spread > 0f ? 9f : 7f);
        if (mlg)
            PlayClip("mlg-explosion.mp3", 0.42f);
        else if (huge)
            PlayClip("huge-explosion.mp3", 0.95f);
        else if (boss)
            PlayClip("boss-explosion.mp3", 0.95f);
        else
            PlayClip("ship-explosion.mp3", 0.85f);
    }

    public void DrawMarkers(Assets assets)
    {
        foreach (Target target in targets)
        {
            float fade = Math.Clamp(target.Life / target.Max, 0f, 1f);
            int alpha = fade > 0.35f ? 255 : (int)(fade / 0.35f * 255f);
            float pop = target.Size * (0.82f + (1f - fade) * 0.28f);
            Stamp(assets, "mlg/hitmarker.png", target.At.X, target.At.Y, pop, target.Spin, new Color(255, 255, 255, alpha));
        }
    }

    public void DrawExplosions(Assets assets)
    {
        foreach (Burst burst in bursts)
        {
            float fade = Math.Clamp(burst.Life / burst.Max, 0f, 1f);
            float progress = 1f - fade;
            int alpha = progress > 0.82f ? (int)((1f - progress) / 0.18f * 255f) : 255;
            float grow = burst.Size * (0.92f + progress * 0.18f);
            if (burst.Gif)
                assets.Explosion.DrawOnce(burst.At.X, burst.At.Y, grow, grow, progress, burst.Spin, alpha);
            else
                Stamp(assets, burst.Sprite, burst.At.X, burst.At.Y, grow, burst.Spin, new Color(255, 255, 255, alpha));
        }
    }

    static Color Hue(float amount, int alpha)
    {
        float h = (amount - MathF.Floor(amount)) * 6f;
        int sector = (int)h;
        float f = h - sector;
        float q = 1f - f;
        float r = 0f, g = 0f, b = 0f;
        switch (sector)
        {
            case 0: r = 1f; g = f; break;
            case 1: r = q; g = 1f; break;
            case 2: g = 1f; b = f; break;
            case 3: g = q; b = 1f; break;
            case 4: r = f; b = 1f; break;
            default: r = 1f; b = q; break;
        }

        return new Color((int)(r * 255), (int)(g * 255), (int)(b * 255), alpha);
    }

    void DrawGlasses(Glyphs font, Stage stage)
    {
        float y = 26 + MathF.Sin(time * 4f) * 7f;
        float mid = stage.Width * (0.5f + MathF.Sin(time * 1.3f) * 0.22f);
        DrawRectangleRounded(new Rectangle(mid - 108, y, 86, 32), 0.45f, 6, Color.Black);
        DrawRectangleRounded(new Rectangle(mid + 22, y, 86, 32), 0.45f, 6, Color.Black);
        DrawRectangle((int)mid - 22, (int)y + 12, 44, 7, Color.White);
        Ui.Text(font, "DEAL WITH IT", mid, y + 52, 22, Color.White);
    }

    void Stamp(Assets assets, string file, float centerX, float centerY, float size, float rotation, Color tint)
    {
        int fitted = Math.Max(64, (int)(size * 1.4f));
        Sprite sprite = assets.Sprites.GetFitted(file, fitted);
        float scale = size / Math.Max(sprite.Texture.Width, sprite.Texture.Height);
        sprite.Draw(centerX, centerY, sprite.Texture.Width * scale, sprite.Texture.Height * scale, rotation, tint);
    }

    void Fade(float dt)
    {
        flash = MathF.Max(0f, flash - dt * 1.1f);
        float flashBlend = 1f - MathF.Exp(-dt * 12f);
        flashColor = new Color(
            (int)(flashColor.R + (flashTarget.R - flashColor.R) * flashBlend),
            (int)(flashColor.G + (flashTarget.G - flashColor.G) * flashBlend),
            (int)(flashColor.B + (flashTarget.B - flashColor.B) * flashBlend),
            255);
        for (int i = bursts.Count - 1; i >= 0; i--)
        {
            Burst burst = bursts[i];
            burst.Life -= dt;
            if (burst.Life <= 0)
                bursts.RemoveAt(i);
            else
                bursts[i] = burst;
        }
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            Target target = targets[i];
            target.Life -= dt;
            if (target.Life <= 0)
                targets.RemoveAt(i);
            else
                targets[i] = target;
        }
        for (int i = shouts.Count - 1; i >= 0; i--)
        {
            Pop shout = shouts[i];
            shout.Life -= dt;
            if (shout.Life <= 0)
                shouts.RemoveAt(i);
            else
                shouts[i] = shout;
        }
    }

    void Shout(string text, Vector2 at, float size, float life = 0.85f)
    {
        if (shouts.Count > 16)
            shouts.RemoveAt(0);
        shouts.Add(new Pop
        {
            Text = text,
            At = at,
            Life = life,
            Size = size,
            Spin = Random.Shared.NextSingle() * 26f - 13f,
            Color = rush?.Tint ?? new Color(255, 230, 40, 255),
        });
    }

    void StartTrack(string name, float volume = 0.9f)
    {
        StopTrack();
        if (!tracks.TryGetValue(name, out Music music))
            return;

        music.Looping = false;
        tracks[name] = music;
        SeekMusicStream(music, 0);
        SetMusicVolume(music, volume * musicGain);
        PlayMusicStream(music);
        playing = music;
        songHeard = false;
    }

    void StopTrack()
    {
        if (playing is not Music music)
            return;

        StopMusicStream(music);
        playing = null;
        songHeard = false;
    }

    void PlayClip(string name, float volume)
    {
        if (!ready)
            return;

        if (pools.TryGetValue(name, out Sound[]? pool))
        {
            int index = poolCursor[name];
            Sound sound = pool[index];
            poolCursor[name] = (index + 1) % pool.Length;
            SetSoundVolume(sound, volume * effectGain);
            PlaySound(sound);
            return;
        }

        if (!clips.TryGetValue(name, out Sound clip))
            return;

        SetSoundVolume(clip, volume * effectGain);
        PlaySound(clip);
    }

    void PlayUi(string name, float volume)
    {
        if (!ready || !pools.TryGetValue(name, out Sound[]? pool))
            return;

        int index = poolCursor[name];
        Sound sound = pool[index];
        poolCursor[name] = (index + 1) % pool.Length;
        SetSoundVolume(sound, volume * uiGain);
        PlaySound(sound);
    }

    void LoadPool(string directory, string name, int count)
    {
        var sounds = new Sound[count];
        for (int i = 0; i < count; i++)
            sounds[i] = LoadClip(directory, name);
        pools[name] = sounds;
        poolCursor[name] = 0;
    }

    static Sound LoadClip(string directory, string name)
    {
        string path = Path.Combine(directory, name);
        Sound sound = LoadSound(path);
        if (!IsSoundValid(sound))
            throw new InvalidOperationException($"Could not load sound '{path}'.");
        return sound;
    }

    static Music LoadTrack(string directory, string name)
    {
        string path = Path.Combine(directory, name);
        Music music = LoadMusicStream(path);
        if (!IsMusicValid(music))
            throw new InvalidOperationException($"Could not load music '{path}'.");
        music.Looping = false;
        return music;
    }

    static readonly string[] ColoredBlasts =
    [
        "mlg/explosion-blue.png",
        "mlg/explosion-green.png",
        "mlg/explosion-purple.png",
    ];

    static readonly string[] MenuFiles =
    [
        "mlg/airhorn.png", "mlg/doritos.png", "mlg/dew.png", "mlg/sanic.png",
        "mlg/illuminati.png", "mlg/weed.png", "mlg/frog-hot.png", "mlg/frog-cold.png", "mlg/frog-weed.png",
    ];

    struct Burst
    {
        public Vector2 At;
        public float Life;
        public float Max;
        public float Size;
        public float Spin;
        public string Sprite;
        public bool Gif;
    }

    struct Target
    {
        public Vector2 At;
        public float Life;
        public float Max;
        public float Size;
        public float Spin;
    }

    struct Pop
    {
        public string Text;
        public Vector2 At;
        public float Life;
        public float Size;
        public float Spin;
        public Color Color;
    }
}
