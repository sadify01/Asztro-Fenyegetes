namespace AsztroFenyegetes;

enum ShopAction
{
    None,
    Back,
    Bought,
}

enum EquipPage
{
    Hub,
    Loadout,
    Shop,
    Upgrades,
}

sealed class ShopScreen
{
    readonly List<Line> left = [];
    readonly List<Line> right = [];
    readonly List<Rectangle> rows = [];
    readonly List<Block> blocks = [];
    readonly List<Caption> captions = [];

    EquipPage page;
    float width;
    float height;
    float rowH;
    float rowW;
    float gap;
    float body;
    float title;
    float hint;
    float header;
    float baseRowH;
    float baseGap;
    float baseBody;
    float baseHeader;
    int selected;
    int leftCount;
    bool fromPointer;
    int pointed = -1;
    Vector2 mouse;
    Vector2 lastMouse;
    bool pointerMoved;

    public void Layout(Stage stage)
    {
        width = stage.Width;
        height = stage.Height;
        rowH = Math.Clamp(height * 0.058f, 44f, 58f);
        rowW = Math.Clamp(width * 0.32f, 340f, 480f);
        gap = rowH * 0.2f;
        body = rowH * 0.36f;
        title = Math.Clamp(height * 0.046f, 32f, 52f);
        hint = rowH * 0.3f;
        header = rowH * 0.4f;
        float shopBlock = 9f * rowH + 8f * gap + header * 2.6f + hint * 2f;
        float room = height * 0.74f;
        if (shopBlock > room && shopBlock > 0f)
        {
            float scale = room / shopBlock;
            rowH *= scale;
            gap = rowH * 0.2f;
            body = rowH * 0.36f;
            header = rowH * 0.4f;
            hint = rowH * 0.3f;
        }

        baseRowH = rowH;
        baseGap = gap;
        baseBody = body;
        baseHeader = header;
    }

    public ShopAction Update(Loadout loadout)
    {
        CapturePointer();
        if (IsKeyPressed(KeyboardKey.Escape))
        {
            UiSfx.PlayBack();
            if (page is EquipPage.Hub or EquipPage.Shop)
                return ShopAction.Back;

            Open(EquipPage.Hub);
            return ShopAction.None;
        }

        Build(loadout);
        if (page == EquipPage.Hub)
            return UpdateHub();
        if (page == EquipPage.Loadout)
            return UpdateLoadout(loadout);

        return UpdateList(loadout);
    }

    public void Draw(Glyphs font, Assets assets, Loadout loadout)
    {
        Build(loadout);
        Ui.Backdrop(230);
        Ui.Text(font, Title(), width / 2f, height * 0.12f, title, Color.White);
        DrawBalance(font, assets, loadout);

        DrawHeadings(font);
        var quiet = new Color(196, 204, 216, 170);
        foreach (Caption caption in captions)
            Ui.Text(font, caption.Text, caption.X, caption.Y, header, quiet);

        int over = Hovered();
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = fromPointer ? i == over : i == selected;
            if (page == EquipPage.Hub)
            {
                Ui.Button(rows[i], HubLabel(i), font, body, on, on ? ButtonKind.Solid : ButtonKind.Ghost);
                continue;
            }

            if (IsBack(i))
            {
                Ui.Button(rows[i], "Vissza", font, body, on, on ? ButtonKind.Solid : ButtonKind.Ghost);
                continue;
            }

            (string label, string value) = RowText(loadout, i);
            Ui.Setting(rows[i], label, value, font, body, on);
        }

        if (Hint(loadout) is string note && rows.Count > 0)
        {
            float hintY = rows[^1].Y + rows[^1].Height + hint * 1.8f;
            if (hintY < height - hint)
                Ui.Text(font, note, width / 2f, hintY, hint, new Color(186, 194, 206, 150));
        }
    }

    void DrawHeadings(Glyphs font)
    {
        var quiet = new Color(196, 204, 216, 170);
        if (page == EquipPage.Loadout && rows.Count > Loadout.WeaponNames.Length)
        {
            int powers = Loadout.WeaponNames.Length;
            Ui.Text(font, "Fegyverek", rows[0].X + rows[0].Width / 2f, rows[0].Y - header * 1.15f, header, quiet);
            Ui.Text(font, "Erők", rows[powers].X + rows[powers].Width / 2f, rows[powers].Y - header * 1.15f, header, quiet);
            return;
        }

        if (page == EquipPage.Shop && rows.Count > Loadout.WeaponNames.Length)
        {
            int powers = Loadout.WeaponNames.Length - 1;
            Ui.Text(font, "Fegyverek", rows[0].X + rows[0].Width / 2f, rows[0].Y - header * 1.15f, header, quiet);
            Ui.Text(font, "Erők", rows[powers].X + rows[powers].Width / 2f, rows[powers].Y - header * 1.15f, header, quiet);
            return;
        }

    }

    void Open(EquipPage next)
    {
        page = next;
        selected = 0;
    }

    ShopAction UpdateHub()
    {
        MoveVertical(rows.Count);
        FollowPointer();
        int hovered = Hovered();
        if (!Activated(hovered))
            return ShopAction.None;
        if (selected == 2)
            return ShopAction.Back;

        Open(selected == 0 ? EquipPage.Loadout : EquipPage.Upgrades);
        return ShopAction.None;
    }

    ShopAction UpdateLoadout(Loadout loadout)
    {
        MoveVertical(rows.Count);
        FollowPointer();
        int direction = Direction();
        int hovered = Hovered();
        bool activate = Activated(hovered);
        if (direction != 0 && !activate)
            UiSfx.PlayMove();
        if (selected == rows.Count - 1)
            return activate ? BackFromPage() : ShopAction.None;
        if (direction == 0 && !activate)
            return ShopAction.None;

        int step = direction != 0 ? direction : 1;
        if (selected < Loadout.WeaponNames.Length)
            loadout.CycleWeaponAssign(selected, step);
        else
            loadout.CyclePowerAssign(selected - Loadout.WeaponNames.Length, step);
        return ShopAction.None;
    }

    ShopAction UpdateList(Loadout loadout)
    {
        if (right.Count > 0)
            MoveColumns();
        else
            MoveVertical(rows.Count);

        FollowPointer();
        int hovered = Hovered();
        if (!Activated(hovered))
            return ShopAction.None;
        if (IsBack(selected))
            return BackFromPage();

        Line line = ItemAt(selected);
        if (page == EquipPage.Shop)
            return Buy(loadout, line) ? ShopAction.Bought : ShopAction.None;

        return Upgrade(loadout, line.Code) ? ShopAction.Bought : ShopAction.None;
    }

    public void ShowShop() => Open(EquipPage.Shop);

    public void ShowGear() => Open(EquipPage.Hub);

    ShopAction BackFromPage()
    {
        if (page == EquipPage.Shop)
            return ShopAction.Back;

        Open(EquipPage.Hub);
        return ShopAction.None;
    }

    void Build(Loadout loadout)
    {
        rowH = baseRowH;
        gap = baseGap;
        body = baseBody;
        header = baseHeader;
        left.Clear();
        right.Clear();
        rows.Clear();
        blocks.Clear();
        captions.Clear();

        switch (page)
        {
            case EquipPage.Hub:
                Place(Stack(3), 3);
                return;
            case EquipPage.Loadout:
                PlaceLoadout();
                return;
            case EquipPage.Shop:
                FillShop(loadout);
                PlaceShop();
                return;
            default:
                FillUpgrades(loadout);
                PlaceUpgradeRows();
                return;
        }
    }

    void FillShop(Loadout loadout)
    {
        for (int i = 1; i < Loadout.WeaponNames.Length; i++)
            left.Add(new Line(Loadout.WeaponNames[i], loadout.Owned[i] ? "Megvan" : $"{Loadout.WeaponPrice(i)}", i));

        for (int i = 0; i < Loadout.PowerNames.Length; i++)
            left.Add(new Line(Loadout.PowerNames[i], loadout.PowerOwned[i] ? "Megvan" : $"{Loadout.PowerPrice}", 10 + i));
    }

    void FillUpgrades(Loadout loadout)
    {
        blocks.Add(new Block(Loadout.WeaponNames[0],
        [
            new Line("Tűzgyorsaság", loadout.Offer(Loadout.Secs(loadout.FireCooldown), loadout.Rate), 0, "Ennyi idő telik el két lövés között."),
            new Line("Lövedéksebesség", loadout.Offer($"×{Scale(loadout.ShotSpeedScale)}", loadout.ShotSpeed), 1, "A lövedék sebessége a fejlesztetlenhez képest."),
            new Line("Sebzés", loadout.Offer(Loadout.Whole(loadout.ShotDamageAmount), loadout.ShotDamage), 2, "Egy találat ennyi sebzést okoz."),
        ]));
        blocks.Add(new Block("Hajó", [new Line("Életerő", loadout.Offer(Loadout.Whole(loadout.MaxHp), loadout.Health), 3, "A hajó ennyi életponttal indul.")]));
        blocks.Add(WeaponBlock(loadout, Loadout.WeaponNames[1], 1, [new Line("Szint", loadout.Offer($"{loadout.SpreadCount}×{Loadout.Whole(loadout.SpreadDamage)}", loadout.SpreadLevel), 4, "Kisebb lövedékek. Ennyi indul, egyenként ennyi sebzéssel, kevesebb, mint a puska lövése.")]));
        blocks.Add(WeaponBlock(loadout, "Átszúró", 2, [new Line("Szint", loadout.Offer(Loadout.Whole(loadout.PierceDamage), loadout.PierceLevel), 5, "Áthalad az ellenségeken, és ennyi sebzést okoz.")]));
        blocks.Add(WeaponBlock(loadout, "Rakéta", 3,
        [
            new Line("Újratöltés", loadout.Offer(Loadout.Secs(loadout.RocketReloadTime), loadout.Reload), 7, "Ennyi idő után lőhető újabb rakéta."),
            new Line("Sebesség", loadout.Offer($"×{Scale(loadout.RocketSpeedScale)}", loadout.RocketSpeed), 8, "A rakéta sebessége a fejlesztetlenhez képest."),
            new Line("Sebzés", loadout.Offer(Loadout.Whole(loadout.RocketDamageAmount), loadout.RocketDamage), 9, "Találatkor ennyi sebzést okoz."),
            new Line("Pontosság", loadout.Offer($"×{Scale(loadout.TurnRate)}", loadout.Accuracy), 10, "Ilyen erősen fordul a legnagyobb cél felé."),
        ]));
        blocks.Add(WeaponBlock(loadout, "Akna", 4, [new Line("Szint", loadout.Offer($"{Loadout.Whole(loadout.MineDamage)} / {loadout.MineCap}", loadout.MineLevel), 6, "Sebzés, és egyszerre ennyi akna lehet kint.")]));
        blocks.Add(WeaponBlock(loadout, "Géppuska", (int)Weapon.Machine,
        [
            new Line("Tűzgyorsaság", loadout.Offer(Loadout.Secs(loadout.GunInterval), loadout.GunRate), 25, $"Egy lövés {Loadout.Whole(loadout.GunDamage)} sebzés. Ennyi idő telik el két lövés között."),
            new Line("Sorozat", loadout.Offer(Loadout.Secs(loadout.GunSprayTime), loadout.GunSpray), 26, "Folyamatos tűz eddig tartható. Utána túlmelegszik."),
            new Line("Hűlés", loadout.Offer(Loadout.Secs(loadout.GunRecover), loadout.GunCool), 27, "Túlmelegedés után eddig nem lehet lőni."),
        ]));
        blocks.Add(loadout.PowerOwned[0]
            ? new Block("Lassítás",
            [
                new Line("Erősség", loadout.Offer($"−{loadout.SlowPercent}%", loadout.SlowStrength), 20, "A találat ennyivel lassítja az ellenséget."),
                new Line("Időtartam", loadout.Offer(Loadout.Secs(1.6f + loadout.SlowTime * 0.7f), loadout.SlowTime), 24, "A lassítás eddig tart. Új találat újraindítja."),
            ])
            : new Block("Lassítás", [new Line("Szint", "Nincs meg", -1, "Először vedd meg a boltban.")]));
        blocks.Add(PowerBlock(loadout, 1, loadout.Offer($"−{loadout.ArmorPercent}%", loadout.PowerLevel[1]), "Ennyivel kevesebb sebzést kapsz."));
        blocks.Add(PowerBlock(loadout, 2, loadout.Offer($"+{loadout.MovePercent}%", loadout.PowerLevel[2]), "Ennyivel gyorsabban mozog a hajó."));
        blocks.Add(PowerBlock(loadout, 3, loadout.Offer($"+{loadout.LootPercent}%", loadout.PowerLevel[3]), "Ennyivel több érmét dobnak az ellenségek."));
    }

    static string Scale(float value)
    {
        string text = value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        return text.Replace('.', ',');
    }

    static Block PowerBlock(Loadout loadout, int index, string value, string detail)
    {
        if (!loadout.PowerOwned[index])
            return new Block(Loadout.PowerNames[index], [new Line("Szint", "Nincs meg", -1, "Először vedd meg a boltban.")]);

        return new Block(Loadout.PowerNames[index], [new Line("Szint", value, 20 + index, detail)]);
    }

    static Block WeaponBlock(Loadout loadout, string title, int index, List<Line> lines)
    {
        if (loadout.Owned[index])
            return new Block(title, lines);

        return new Block(title, [new Line("Szint", "Nincs meg", -1, "Először vedd meg a boltban.")]);
    }

    void PlaceLoadout()
    {
        int weapons = Loadout.WeaponNames.Length;
        int powers = Loadout.PowerNames.Length;
        float h = FitRow(weapons + powers + 1, height * 0.2f, header * 1.15f);
        float x = (width - rowW) / 2f;
        float y = height * 0.2f;
        for (int i = 0; i < weapons; i++)
        {
            rows.Add(new Rectangle(x, y, rowW, h));
            y += h + gap;
        }

        y += header * 1.15f;
        for (int i = 0; i < powers; i++)
        {
            rows.Add(new Rectangle(x, y, rowW, h));
            y += h + gap;
        }

        rows.Add(BackAt(y + gap, h));
        selected = Math.Clamp(selected, 0, rows.Count - 1);
    }

    void PlaceShop()
    {
        int weapons = Loadout.WeaponNames.Length - 1;
        int powers = Loadout.PowerNames.Length;
        float top = height * 0.2f;
        float h = FitRow(weapons + powers + 1, top, header * 1.35f);
        float x = (width - rowW) / 2f;
        float y = top;
        for (int i = 0; i < weapons; i++)
        {
            rows.Add(new Rectangle(x, y, rowW, h));
            y += h + gap;
        }

        y += header * 1.35f;
        for (int i = 0; i < powers; i++)
        {
            rows.Add(new Rectangle(x, y, rowW, h));
            y += h + gap;
        }

        rows.Add(BackAt(y + gap, h));
        selected = Math.Clamp(selected, 0, rows.Count - 1);
    }

    float FitRow(int count, float top, float extra)
    {
        float room = height * 0.94f - top - extra - Math.Max(0, count - 1) * gap;
        float h = Math.Min(rowH, room / Math.Max(1, count));
        h = Math.Max(34f, h);
        if (h < rowH)
            body = h * 0.36f;
        return h;
    }

    void PlaceUpgradeRows()
    {
        int total = 0;
        foreach (Block block in blocks)
            total += block.Lines.Count;

        int split = blocks.Count;
        int running = 0;
        if (total > 6)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                if (running > 0 && running >= (total + 1) / 2)
                {
                    split = i;
                    break;
                }

                running += blocks[i].Lines.Count;
            }
        }

        int leftRows = 0;
        int leftHeads = 0;
        int rightRows = 0;
        int rightHeads = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (i < split)
            {
                leftRows += blocks[i].Lines.Count;
                leftHeads++;
            }
            else
            {
                rightRows += blocks[i].Lines.Count;
                rightHeads++;
            }
        }

        FitColumns(Math.Max(leftRows, rightRows), Math.Max(leftHeads, rightHeads));
        float top = height * 0.18f;
        PlaceColumn(0, 0, split, top);
        if (split < blocks.Count)
            PlaceColumn(1, split, blocks.Count, top);

        leftCount = left.Count;
        float after = top;
        if (rows.Count > 0)
        {
            float bottom = rows[0].Y;
            foreach (Rectangle row in rows)
                bottom = MathF.Max(bottom, row.Y + row.Height);
            after = bottom + gap;
        }

        rows.Add(BackAt(after));
        selected = Math.Clamp(selected, 0, rows.Count - 1);
    }

    void PlaceColumn(int column, int start, int end, float top)
    {
        float x = column == 0 && end == blocks.Count ? (width - rowW) / 2f : ColumnX(column);
        float y = top;
        var lines = column == 0 ? left : right;
        for (int i = start; i < end; i++)
        {
            captions.Add(new Caption(blocks[i].Title, x + rowW / 2f, y));
            y += header * 1.35f;
            foreach (Line line in blocks[i].Lines)
            {
                rows.Add(new Rectangle(x, y, rowW, rowH));
                lines.Add(line);
                y += rowH + gap;
            }

            y += gap * 0.8f;
        }
    }

    void FitColumns(int rowsInColumn, int headers)
    {
        float need = rowsInColumn * (baseRowH + baseGap) + headers * baseHeader * 1.7f + baseRowH;
        float room = height * 0.7f;
        if (need <= room || need <= 0f)
            return;

        float scale = room / need;
        rowH = baseRowH * scale;
        gap = rowH * 0.2f;
        body = rowH * 0.36f;
        header = baseHeader * scale;
    }

    void Place(Rectangle[] stack, int count)
    {
        leftCount = page == EquipPage.Shop || page == EquipPage.Upgrades ? left.Count : 0;
        for (int i = 0; i < count && i < stack.Length; i++)
            rows.Add(stack[i]);
        selected = Math.Clamp(selected, 0, Math.Max(0, rows.Count - 1));
    }

    Rectangle[] Stack(int count, float? top = null)
    {
        var stack = new Rectangle[count];
        float block = count * rowH + Math.Max(0, count - 1) * gap;
        float y = top ?? (height - block) / 2f + title * 0.15f;
        float x = (width - rowW) / 2f;
        for (int i = 0; i < count; i++)
        {
            bool back = i == count - 1;
            float w = back ? rowW * 0.62f : rowW;
            stack[i] = new Rectangle(back ? (width - w) / 2f : x, y, w, rowH);
            y += rowH + gap;
        }

        return stack;
    }

    Rectangle BackAt(float y, float h = 0f)
    {
        float w = rowW * 0.62f;
        return new Rectangle((width - w) / 2f, y, w, h > 0f ? h : rowH);
    }

    float ColumnX(int column)
    {
        float pair = rowW * 2f + gap * 2.4f;
        return (width - pair) / 2f + column * (rowW + gap * 2.4f);
    }

    string Title() => page switch
    {
        EquipPage.Loadout => "Felszerelés",
        EquipPage.Shop => "Bolt",
        EquipPage.Upgrades => "Fejlesztés",
        _ => "Felszerelés",
    };

    string? Hint(Loadout loadout)
    {
        if (page == EquipPage.Upgrades && rows.Count > 0 && !IsBack(selected))
        {
            string detail = ItemAt(selected).Detail;
            if (detail.Length > 0)
                return detail;
        }

        if (page == EquipPage.Loadout && !IsBack(selected))
            return loadout.GearNote(selected);

        return page switch
        {
            EquipPage.Hub => "Enter nyit",
            EquipPage.Loadout => "Balra és jobbra választ helyet",
            EquipPage.Shop => "Enter megvesz",
            _ => "Enter fejleszt",
        };
    }

    bool IsBack(int index) => page != EquipPage.Hub && index == rows.Count - 1;

    Line ItemAt(int index)
    {
        if (page == EquipPage.Upgrades && right.Count > 0)
            return index < leftCount ? left[index] : right[index - leftCount];

        return left[index];
    }

    (string Label, string Value) RowText(Loadout loadout, int index)
    {
        if (page == EquipPage.Loadout)
        {
            if (index < Loadout.WeaponNames.Length)
                return (Loadout.WeaponNames[index], loadout.WeaponAssign(index));

            int power = index - Loadout.WeaponNames.Length;
            return (Loadout.PowerNames[power], loadout.PowerAssign(power));
        }

        Line line = ItemAt(index);
        return (line.Label, line.Value);
    }

    static string HubLabel(int index) => index switch
    {
        0 => "Felszerelés",
        1 => "Fejlesztések",
        _ => "Vissza",
    };

    void MoveVertical(int count)
    {
        if (count <= 0)
            return;
        int before = selected;
        if (IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.W))
            selected = (selected + count - 1) % count;
        if (IsKeyPressed(KeyboardKey.Down) || IsKeyPressed(KeyboardKey.S))
            selected = (selected + 1) % count;
        if (selected != before)
            UiSfx.PlayMove();
    }

    void MoveColumns()
    {
        int before = selected;
        int back = rows.Count - 1;
        if (IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.A))
            StepColumn(-1);
        if (IsKeyPressed(KeyboardKey.Right) || IsKeyPressed(KeyboardKey.D))
            StepColumn(1);
        if (!IsKeyPressed(KeyboardKey.Up) && !IsKeyPressed(KeyboardKey.W) && !IsKeyPressed(KeyboardKey.Down) && !IsKeyPressed(KeyboardKey.S))
        {
            if (selected != before)
                UiSfx.PlayMove();
            return;
        }

        int step = IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.W) ? -1 : 1;
        if (selected == back)
        {
            selected = step < 0 ? leftCount - 1 : 0;
            if (selected != before)
                UiSfx.PlayMove();
            return;
        }

        bool onLeft = selected < leftCount;
        int row = onLeft ? selected : selected - leftCount;
        int length = onLeft ? leftCount : right.Count;
        int next = row + step;
        if (next < 0 || next >= length)
            selected = back;
        else
            selected = onLeft ? next : leftCount + next;
        if (selected != before)
            UiSfx.PlayMove();
    }

    void StepColumn(int direction)
    {
        int back = rows.Count - 1;
        if (selected == back)
        {
            selected = direction < 0 ? leftCount - 1 : leftCount + right.Count - 1;
            return;
        }

        bool onLeft = selected < leftCount;
        if (direction < 0 && !onLeft)
            selected = Math.Min(selected - leftCount, leftCount - 1);
        else if (direction > 0 && onLeft)
            selected = leftCount + Math.Min(selected, right.Count - 1);
    }

    int Direction()
    {
        if (IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.A))
            return -1;
        if (IsKeyPressed(KeyboardKey.Right) || IsKeyPressed(KeyboardKey.D))
            return 1;
        return 0;
    }

    void CapturePointer()
    {
        Vector2 now = GetMousePosition();
        pointerMoved = now != lastMouse;
        lastMouse = now;
        mouse = now;
    }

    void FollowPointer()
    {
        bool steered = IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.Down)
            || IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.Right)
            || IsKeyPressed(KeyboardKey.W) || IsKeyPressed(KeyboardKey.S)
            || IsKeyPressed(KeyboardKey.A) || IsKeyPressed(KeyboardKey.D);
        if (steered)
            fromPointer = false;
        int hovered = Hovered();
        bool entered = !steered && hovered >= 0 && hovered != pointed;
        pointed = hovered;
        if (!steered && hovered >= 0)
        {
            fromPointer = true;
            bool activating = IsMouseButtonPressed(MouseButton.Left)
                || IsKeyPressed(KeyboardKey.Enter)
                || IsKeyPressed(KeyboardKey.Space);
            if (entered && !activating)
                UiSfx.PlayMove();
            selected = hovered;
        }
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

    bool Activated(int hovered)
    {
        bool key = (IsKeyPressed(KeyboardKey.Enter) || IsKeyPressed(KeyboardKey.Space)) && (hovered >= 0 || !fromPointer);
        bool click = IsMouseButtonPressed(MouseButton.Left) && hovered == selected && hovered >= 0;
        if (key || click)
            UiSfx.PlayConfirm();
        return key || click;
    }

    static bool Buy(Loadout loadout, Line line)
    {
        if (line.Code < 10)
            return !loadout.Owned[line.Code] && loadout.BuyWeapon(line.Code);

        int power = line.Code - 10;
        return !loadout.PowerOwned[power] && loadout.TogglePower(power);
    }

    static bool Upgrade(Loadout loadout, int code) => code switch
    {
        0 => loadout.Buy(0),
        1 => loadout.Buy(1),
        2 => loadout.Buy(2),
        3 => loadout.Buy(3),
        4 => loadout.UpgradeWeapon(1),
        5 => loadout.UpgradeWeapon(2),
        6 => loadout.UpgradeWeapon(4),
        7 => loadout.Buy(5),
        8 => loadout.Buy(6),
        9 => loadout.Buy(7),
        10 => loadout.Buy(8),
        20 => loadout.UpgradeSlowStrength(),
        21 => loadout.UpgradePower(1),
        22 => loadout.UpgradePower(2),
        23 => loadout.UpgradePower(3),
        24 => loadout.UpgradeSlowTime(),
        25 => loadout.UpgradeGunRate(),
        26 => loadout.UpgradeGunSpray(),
        27 => loadout.UpgradeGunCool(),
        _ => false,
    };

    void DrawBalance(Glyphs font, Assets assets, Loadout loadout)
    {
        int icon = Math.Max(26, (int)(title * 0.7f));
        Sprite coin = assets.Sprites.GetFitted("coin.png", icon);
        string text = loadout.Coins.ToString();
        float spacing = Ui.Spacing(body);
        Font face = font.For(body);
        Vector2 measured = MeasureTextEx(face, text, body, spacing);
        float gapX = body * 0.35f;
        float x = width - measured.X - coin.Texture.Width - gapX - title;
        float y = height * 0.12f;
        coin.Draw(x + coin.Texture.Width / 2f, y, coin.Texture.Width, coin.Texture.Height, 0, Color.White);
        DrawTextEx(face, text, new Vector2(x + coin.Texture.Width + gapX, y - measured.Y / 2f), body, spacing, new Color(226, 230, 236, 230));
    }

    readonly record struct Line(string Label, string Value, int Code, string Detail = "");

    sealed class Block(string title, List<Line> lines)
    {
        public string Title { get; } = title;
        public List<Line> Lines { get; } = lines;
    }

    readonly record struct Caption(string Text, float X, float Y);
}
