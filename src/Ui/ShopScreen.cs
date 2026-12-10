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

enum RowRole
{
    Hub,
    Back,
    Item,
    WeaponSlot,
    WeaponChoice,
    PowerSlot,
    PowerChoice,
    UpgradeTab,
}

enum PickTarget
{
    None,
    Weapon,
    Power,
}

sealed class ShopScreen
{
    readonly List<Line> left = [];
    readonly List<Line> right = [];
    readonly List<Rectangle> rows = [];
    readonly List<RowRole> roles = [];
    readonly List<int> codes = [];
    readonly List<Line> rowItem = [];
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
    int weaponSlot;
    int powerSlot;
    int upgradeGroup;
    int shopFocus = -1;
    PickTarget picking;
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
            if (page == EquipPage.Shop && shopFocus >= 0)
            {
                shopFocus = -1;
                selected = 0;
                return ShopAction.None;
            }

            if (page == EquipPage.Loadout && picking != PickTarget.None)
            {
                picking = PickTarget.None;
                selected = 0;
                return ShopAction.None;
            }

            return ShopAction.Back;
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

            if (i >= roles.Count || roles[i] == RowRole.Back)
            {
                Ui.Button(rows[i], "Vissza", font, body, on, on ? ButtonKind.Solid : ButtonKind.Ghost);
                continue;
            }

            Line line = rowItem[i];
            RowRole role = roles[i];
            if (role == RowRole.UpgradeTab)
            {
                bool hot = on || codes[i] == upgradeGroup;
                Ui.Button(rows[i], line.Label, font, body, hot, hot ? ButtonKind.Solid : ButtonKind.Ghost);
                continue;
            }

            if (role is RowRole.WeaponSlot or RowRole.PowerSlot)
            {
                Ui.Button(rows[i], $"{line.Label}: {line.Value}", font, body, on, on ? ButtonKind.Solid : ButtonKind.Ghost);
                continue;
            }

            if (role is RowRole.WeaponChoice or RowRole.PowerChoice)
            {
                string text = line.Value.Length == 0 ? line.Label : $"{line.Label}    {line.Value}";
                bool locked = role == RowRole.WeaponChoice
                    ? codes[i] > 0 && !loadout.Owned[codes[i]]
                    : codes[i] >= 0 && !loadout.PowerOwned[codes[i]];
                Ui.Button(rows[i], text, font, body, on, locked ? ButtonKind.Locked : on ? ButtonKind.Solid : ButtonKind.Ghost);
                continue;
            }

            if (page == EquipPage.Shop && role == RowRole.Item)
            {
                DrawRectangleRoundedLinesEx(rows[i], 0.46f, 16, 1.25f, on ? new Color(236, 240, 246, 210) : new Color(220, 226, 234, 70));
                Ui.Setting(rows[i], line.Label, line.Value, font, body, on);
                continue;
            }

            Ui.Setting(rows[i], line.Label, line.Value, font, body, on);
        }

        if (Hint(loadout) is string note && rows.Count > 0)
        {
            float hintY = rows[^1].Y + rows[^1].Height + hint * 1.8f;
            if (hintY < height - hint)
                Ui.Text(font, note, width / 2f, hintY, hint, new Color(186, 194, 206, 150));
        }
    }

    void Open(EquipPage next)
    {
        page = next;
        selected = 0;
        picking = PickTarget.None;
        shopFocus = -1;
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
        MoveSpatial();
        FollowPointer();
        int hovered = Hovered();
        if (selected >= 0 && selected < roles.Count && ChoiceLocked(loadout, roles[selected], codes[selected]))
            return ShopAction.None;
        if (!Activated(hovered) || selected < 0 || selected >= roles.Count)
            return ShopAction.None;

        int code = codes[selected];
        switch (roles[selected])
        {
            case RowRole.Back:
                if (picking != PickTarget.None)
                {
                    selected = picking == PickTarget.Weapon ? weaponSlot : 2 + powerSlot;
                    picking = PickTarget.None;
                    return ShopAction.None;
                }

                return BackFromPage();
            case RowRole.WeaponSlot:
                weaponSlot = code;
                picking = PickTarget.Weapon;
                selected = 0;
                return ShopAction.None;
            case RowRole.PowerSlot:
                powerSlot = code;
                picking = PickTarget.Power;
                selected = 0;
                return ShopAction.None;
            case RowRole.WeaponChoice:
                ChooseWeapon(loadout, code);
                return ShopAction.None;
            case RowRole.PowerChoice:
                ChoosePower(loadout, code);
                return ShopAction.None;
            default:
                return ShopAction.None;
        }
    }

    void ChooseWeapon(Loadout loadout, int weapon)
    {
        if (weapon < 0)
        {
            if (weaponSlot == 1)
                loadout.EquipWeapon(1, -1);
        }
        else if (weapon == 0 || loadout.Owned[weapon])
            loadout.EquipWeapon(weaponSlot, weapon);

        int slot = weaponSlot;
        picking = PickTarget.None;
        selected = slot;
    }

    void ChoosePower(Loadout loadout, int power)
    {
        if (power < 0)
            loadout.EquipPower(powerSlot, -1);
        else if (loadout.PowerOwned[power])
            loadout.EquipPower(powerSlot, power);

        int slot = powerSlot;
        picking = PickTarget.None;
        selected = 2 + slot;
    }

    ShopAction UpdateList(Loadout loadout)
    {
        MoveSpatial();
        FollowPointer();
        int hovered = Hovered();
        bool activate = Activated(hovered);
        if (selected < 0 || selected >= roles.Count)
            return ShopAction.None;
        if (roles[selected] == RowRole.UpgradeTab)
        {
            if (activate)
                upgradeGroup = codes[selected];
            return ShopAction.None;
        }

        if (!activate)
            return ShopAction.None;
        if (page == EquipPage.Shop && shopFocus >= 0)
        {
            if (IsBack(selected))
            {
                shopFocus = -1;
                selected = 0;
                return ShopAction.None;
            }

            return Upgrade(loadout, rowItem[selected].Code) ? ShopAction.Bought : ShopAction.None;
        }

        if (IsBack(selected))
            return BackFromPage();

        Line line = rowItem[selected];
        if (page == EquipPage.Shop)
        {
            if (ShopOwned(loadout, line.Code))
            {
                shopFocus = line.Code;
                selected = 0;
                return ShopAction.None;
            }

            return Buy(loadout, line) ? ShopAction.Bought : ShopAction.None;
        }

        return Upgrade(loadout, line.Code) ? ShopAction.Bought : ShopAction.None;
    }

    static bool ChoiceLocked(Loadout loadout, RowRole role, int code) => role switch
    {
        RowRole.WeaponChoice => code > 0 && !loadout.Owned[code],
        RowRole.PowerChoice => code >= 0 && !loadout.PowerOwned[code],
        _ => false,
    };

    static bool ShopOwned(Loadout loadout, int code)
    {
        if (code == 100 || code == 0)
            return true;
        if (code < 10)
            return loadout.Owned[code];
        return code < 20 && loadout.PowerOwned[code - 10];
    }

    public void ShowShop() => Open(EquipPage.Shop);

    public void ShowGear() => Open(EquipPage.Loadout);

    public void ShowUpgrades() => Open(EquipPage.Upgrades);

    ShopAction BackFromPage() => ShopAction.Back;

    void Build(Loadout loadout)
    {
        rowH = baseRowH;
        gap = baseGap;
        body = baseBody;
        header = baseHeader;
        left.Clear();
        right.Clear();
        rows.Clear();
        roles.Clear();
        codes.Clear();
        rowItem.Clear();
        blocks.Clear();
        captions.Clear();

        switch (page)
        {
            case EquipPage.Hub:
                Place(Stack(3), 3);
                return;
            case EquipPage.Loadout:
                PlaceLoadout(loadout);
                return;
            case EquipPage.Shop:
                FillShop(loadout);
                PlaceShop(loadout);
                return;
            default:
                FillUpgrades(loadout);
                PlaceUpgradeRows();
                return;
        }
    }

    void FillShop(Loadout loadout)
    {
        left.Add(new Line("Hajó", "Fejlesztések", 100));
        left.Add(new Line(Loadout.WeaponNames[0], "Fejlesztések", 0));
        for (int i = 1; i < Loadout.WeaponNames.Length; i++)
            left.Add(new Line(Loadout.WeaponNames[i], loadout.Owned[i] ? "Fejlesztések" : $"{Loadout.WeaponPrice(i)} érme", i));

        for (int i = 0; i < Loadout.PowerNames.Length; i++)
            right.Add(new Line(Loadout.PowerNames[i], loadout.PowerOwned[i] ? "Fejlesztések" : $"{Loadout.PowerPrice} érme", 10 + i));
    }

    void FillUpgrades(Loadout loadout)
    {
        if (upgradeGroup == 0)
        {
            blocks.Add(new Block("Hajó",
            [
                new Line("Életerő", loadout.Offer(Loadout.Whole(loadout.MaxHp), loadout.Health), 3, "A hajó ennyi életponttal indul."),
                new Line("Hajtómű", loadout.Offer($"+{loadout.MovePercent}%", loadout.Engine), 28, "Ennyivel gyorsabban mozog a hajó. Mindig aktív, nem kell felszerelni."),
            ]));
            return;
        }

        if (upgradeGroup == 2)
        {
            blocks.Add(loadout.PowerOwned[0]
                ? new Block("Fagyasztás",
                [
                    new Line("Erősség", loadout.Offer($"−{loadout.SlowPercent}%", loadout.SlowStrength), 20, "A teljes fagy ennyivel lassít. Max szinten megállítja a hajót."),
                    new Line("Időtartam", loadout.Offer(Loadout.Secs(loadout.SlowHold), loadout.SlowTime), 24, "A fagy eddig tart. Új találat újraindítja."),
                    new Line("Terjedés", loadout.Offer(Loadout.Secs(loadout.SlowReach), loadout.SlowSpread), 23, "Ennyi idő alatt fagy be teljesen egy normál hajó. A jég ugyanolyan gyorsan terjed a nagyobbakon, ezért azok tovább fagynak."),
                ])
                : new Block("Fagyasztás", [new Line("Szint", "Nincs meg", -1, "Először vedd meg a boltban.")]));
            blocks.Add(PowerBlock(loadout, 1, loadout.Offer($"−{loadout.ArmorPercent}%", loadout.PowerLevel[1]), "Ennyivel kevesebb sebzést kapsz."));
            blocks.Add(PowerBlock(loadout, 2, loadout.Offer($"+{loadout.LootPercent}%", loadout.PowerLevel[2]), "Ennyivel több érmét dobnak az ellenségek."));
            return;
        }

        blocks.Add(new Block(Loadout.WeaponNames[0],
        [
            new Line("Tűzgyorsaság", loadout.Offer(Loadout.Secs(loadout.FireCooldown), loadout.Rate), 0, "Ennyi idő telik el két lövés között."),
            new Line("Lövedéksebesség", loadout.Offer($"×{Scale(loadout.ShotSpeedScale)}", loadout.ShotSpeed), 1, "A lövedék sebessége a fejlesztetlenhez képest."),
            new Line("Sebzés", loadout.Offer(Loadout.Whole(loadout.ShotDamageAmount), loadout.ShotDamage), 2, "Egy találat ennyi sebzést okoz."),
        ]));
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
        blocks.Add(WeaponBlock(loadout, "Lézer", (int)Weapon.Laser,
        [
            new Line("Sebzés", loadout.Offer(Loadout.Whole(loadout.LaserHit), loadout.LaserDamage), 30, "Egy lövés ennyi sebzést okoz."),
            new Line("Sebesség", loadout.Offer($"×{Loadout.Mult(loadout.LaserSpeedScale)}", loadout.LaserSpeed), 32, "A lövedék sebessége. Fejlesztés nélkül is gyorsabb a többi fegyvernél."),
            new Line("Tűzgyorsaság", loadout.Offer(Loadout.Secs(loadout.LaserInterval), loadout.LaserRate), 31, "Ennyi idő telik el két lövés között."),
        ]));
        blocks.Add(WeaponBlock(loadout, "Lángszóró", (int)Weapon.Flame,
        [
            new Line("Hatótáv", loadout.Offer($"{Loadout.Mult(loadout.FlameReach)} hajó", loadout.FlameRange), 33, "A láng eddig ér, hajóhosszban. Minden hajót sebez, ami a lángban van."),
            new Line("Sebzés", loadout.Offer($"{Loadout.Whole(loadout.FlameDps)}/mp", loadout.FlamePower), 34, "Folyamatos sebzés másodpercenként, minden érintett hajón. A láng leolvasztja a jeget."),
        ]));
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

    void PlaceLoadout(Loadout loadout)
    {
        if (picking == PickTarget.Weapon)
        {
            PlaceWeaponPicker(loadout);
            return;
        }

        if (picking == PickTarget.Power)
        {
            PlacePowerPicker(loadout);
            return;
        }

        float x = (width - rowW) / 2f;
        float y = height * 0.24f;
        captions.Add(new Caption("Fegyverek", width / 2f, y));
        y += header * 1.35f;
        AddRow(new Rectangle(x, y, rowW, rowH), RowRole.WeaponSlot, 0, new Line("Bal klikk", loadout.SlotName(0), 0));
        y += rowH + gap;
        AddRow(new Rectangle(x, y, rowW, rowH), RowRole.WeaponSlot, 1, new Line("Jobb klikk", loadout.SlotName(1), 1));
        y += rowH + gap * 2.2f;
        captions.Add(new Caption("Erők", width / 2f, y));
        y += header * 1.35f;
        AddRow(new Rectangle(x, y, rowW, rowH), RowRole.PowerSlot, 0, new Line("Erő 1", loadout.PowerSlotName(0), 0));
        y += rowH + gap;
        AddRow(new Rectangle(x, y, rowW, rowH), RowRole.PowerSlot, 1, new Line("Erő 2", loadout.PowerSlotName(1), 1));
        y += rowH + gap * 1.6f;
        AddRow(BackAt(y), RowRole.Back, -1, new Line("Vissza", "", -1));
        selected = Math.Clamp(selected, 0, rows.Count - 1);
    }

    void PlaceWeaponPicker(Loadout loadout)
    {
        var options = new List<Line>();
        for (int i = 0; i < Loadout.WeaponNames.Length; i++)
        {
            string mark = i > 0 && !loadout.Owned[i]
                ? "Boltban"
                : loadout.Slots[weaponSlot] == i ? "Be" : "";
            options.Add(new Line(Loadout.WeaponNames[i], mark, i));
        }

        if (weaponSlot == 1)
            options.Add(new Line("Üres", loadout.Slots[1] < 0 ? "Be" : "", -1));

        PlacePicker(options, RowRole.WeaponChoice);
    }

    void PlacePowerPicker(Loadout loadout)
    {
        var options = new List<Line>();
        for (int i = 0; i < Loadout.PowerNames.Length; i++)
        {
            string mark = !loadout.PowerOwned[i]
                ? "Boltban"
                : loadout.PowerSlots[powerSlot] == i ? "Be" : "";
            options.Add(new Line(Loadout.PowerNames[i], mark, i));
        }

        options.Add(new Line("Üres", loadout.PowerSlots[powerSlot] < 0 ? "Be" : "", -1));
        PlacePicker(options, RowRole.PowerChoice);
    }

    void PlacePicker(List<Line> options, RowRole role)
    {
        int count = options.Count + 1;
        float block = count * rowH + Math.Max(0, count - 1) * gap;
        float y = MathF.Max(height * 0.2f, (height - block) / 2f);
        float x = (width - rowW) / 2f;
        foreach (Line line in options)
        {
            AddRow(new Rectangle(x, y, rowW, rowH), role, line.Code, line);
            y += rowH + gap;
        }

        AddRow(BackAt(y), RowRole.Back, -1, new Line("Vissza", "", -1));
        selected = Math.Clamp(selected, 0, rows.Count - 1);
    }

    static List<Line> UpgradesFor(Loadout loadout, int code)
    {
        if (code == 100)
        {
            return
            [
                new Line("Életerő", loadout.Offer(Loadout.Whole(loadout.MaxHp), loadout.Health), 3, "A hajó ennyi életponttal indul."),
                new Line("Hajtómű", loadout.Offer($"+{loadout.MovePercent}%", loadout.Engine), 28, "Ennyivel gyorsabban mozog a hajó. Mindig aktív."),
            ];
        }

        if (code >= 10)
        {
            int power = code - 10;
            if (power == 0)
            {
                return
                [
                    new Line("Erősség", loadout.Offer($"−{loadout.SlowPercent}%", loadout.SlowStrength), 20, "A teljes fagy ennyivel lassít. Max szinten megállítja a hajót."),
                    new Line("Időtartam", loadout.Offer(Loadout.Secs(loadout.SlowHold), loadout.SlowTime), 24, "A fagy eddig tart. Új találat újraindítja."),
                    new Line("Terjedés", loadout.Offer(Loadout.Secs(loadout.SlowReach), loadout.SlowSpread), 23, "Ennyi idő alatt fagy be teljesen egy normál hajó. A jég ugyanolyan gyorsan terjed a nagyobbakon, ezért azok tovább fagynak."),
                ];
            }

            if (power == 1)
                return [new Line("Szint", loadout.Offer($"−{loadout.ArmorPercent}%", loadout.PowerLevel[1]), 21, "Ennyivel kevesebb sebzést kapsz.")];

            return [new Line("Szint", loadout.Offer($"+{loadout.LootPercent}%", loadout.PowerLevel[2]), 22, "Ennyivel több érmét dobnak az ellenségek.")];
        }

        return code switch
        {
            0 =>
            [
                new Line("Tűzgyorsaság", loadout.Offer(Loadout.Secs(loadout.FireCooldown), loadout.Rate), 0, "Ennyi idő telik el két lövés között."),
                new Line("Lövedéksebesség", loadout.Offer($"×{Scale(loadout.ShotSpeedScale)}", loadout.ShotSpeed), 1, "A lövedék sebessége a fejlesztetlenhez képest."),
                new Line("Sebzés", loadout.Offer(Loadout.Whole(loadout.ShotDamageAmount), loadout.ShotDamage), 2, "Egy találat ennyi sebzést okoz."),
            ],
            1 => [new Line("Szint", loadout.Offer($"{loadout.SpreadCount}×{Loadout.Whole(loadout.SpreadDamage)}", loadout.SpreadLevel), 4, "Kisebb lövedékek. Ennyi indul, egyenként ennyi sebzéssel.")],
            2 => [new Line("Szint", loadout.Offer(Loadout.Whole(loadout.PierceDamage), loadout.PierceLevel), 5, "Áthalad az ellenségeken, és ennyi sebzést okoz.")],
            3 =>
            [
                new Line("Újratöltés", loadout.Offer(Loadout.Secs(loadout.RocketReloadTime), loadout.Reload), 7, "Ennyi idő után lőhető újabb rakéta."),
                new Line("Sebesség", loadout.Offer($"×{Scale(loadout.RocketSpeedScale)}", loadout.RocketSpeed), 8, "A rakéta sebessége a fejlesztetlenhez képest."),
                new Line("Sebzés", loadout.Offer(Loadout.Whole(loadout.RocketDamageAmount), loadout.RocketDamage), 9, "Találatkor ennyi sebzést okoz."),
                new Line("Pontosság", loadout.Offer($"×{Scale(loadout.TurnRate)}", loadout.Accuracy), 10, "Ilyen erősen fordul a legnagyobb cél felé."),
            ],
            4 => [new Line("Szint", loadout.Offer($"{Loadout.Whole(loadout.MineDamage)} / {loadout.MineCap}", loadout.MineLevel), 6, "Sebzés, és egyszerre ennyi akna lehet kint.")],
            6 =>
            [
                new Line("Sebzés", loadout.Offer(Loadout.Whole(loadout.LaserHit), loadout.LaserDamage), 30, "Egy lövés ennyi sebzést okoz."),
                new Line("Sebesség", loadout.Offer($"×{Loadout.Mult(loadout.LaserSpeedScale)}", loadout.LaserSpeed), 32, "A lövedék sebessége. Fejlesztés nélkül is gyorsabb a többi fegyvernél."),
                new Line("Tűzgyorsaság", loadout.Offer(Loadout.Secs(loadout.LaserInterval), loadout.LaserRate), 31, "Ennyi idő telik el két lövés között."),
            ],
            7 =>
            [
                new Line("Hatótáv", loadout.Offer($"{Loadout.Mult(loadout.FlameReach)} hajó", loadout.FlameRange), 33, "A láng eddig ér, hajóhosszban. Minden hajót sebez, ami a lángban van."),
                new Line("Sebzés", loadout.Offer($"{Loadout.Whole(loadout.FlameDps)}/mp", loadout.FlamePower), 34, "Folyamatos sebzés másodpercenként, minden érintett hajón. A láng leolvasztja a jeget."),
            ],
            _ =>
            [
                new Line("Tűzgyorsaság", loadout.Offer(Loadout.Secs(loadout.GunInterval), loadout.GunRate), 25, $"Egy lövés {Loadout.Whole(loadout.GunDamage)} sebzés. Ennyi idő telik el két lövés között."),
                new Line("Sorozat", loadout.Offer(Loadout.Secs(loadout.GunSprayTime), loadout.GunSpray), 26, "Folyamatos tűz eddig tartható. Utána túlmelegszik."),
                new Line("Hűlés", loadout.Offer(Loadout.Secs(loadout.GunRecover), loadout.GunCool), 27, "Túlmelegedés után eddig nem lehet lőni."),
            ],
        };
    }

    void PlaceShop(Loadout loadout)
    {
        if (shopFocus >= 0)
        {
            PlacePicker(UpgradesFor(loadout, shopFocus), RowRole.Item);
            return;
        }

        float board = Math.Min(width * 0.82f, 1100f);
        float colW = (board - gap * 2.2f) / 2f;
        int tall = Math.Max(left.Count, right.Count);
        float top = height * 0.19f;
        float h = FitRow(tall + 1, top, header * 1.5f);
        float xL = (width - board) / 2f;
        float xR = xL + colW + gap * 2.2f;
        captions.Add(new Caption("Hajó és fegyverek", xL + colW / 2f, top));
        captions.Add(new Caption("Erők", xR + colW / 2f, top));
        float y = top + header * 1.3f;
        float bottom = y;
        for (int i = 0; i < left.Count; i++)
        {
            float rowY = y + i * (h + gap);
            AddRow(new Rectangle(xL, rowY, colW, h), RowRole.Item, left[i].Code, left[i]);
            bottom = MathF.Max(bottom, rowY + h);
        }

        for (int i = 0; i < right.Count; i++)
        {
            float rowY = y + i * (h + gap);
            AddRow(new Rectangle(xR, rowY, colW, h), RowRole.Item, right[i].Code, right[i]);
            bottom = MathF.Max(bottom, rowY + h);
        }

        AddRow(BackAt(bottom + gap * 1.5f, h), RowRole.Back, -1, new Line("Vissza", "", -1));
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

        FitColumns(Math.Max(leftRows, rightRows), Math.Max(leftHeads, rightHeads) + 1);
        float board = Math.Min(width * 0.72f, rowW * 2.2f);
        float tabW = (board - gap * 2f) / 3f;
        float tabX = (width - board) / 2f;
        float top = height * 0.175f;
        string[] tabs = ["Hajó", "Fegyverek", "Erők"];
        for (int i = 0; i < tabs.Length; i++)
            AddRow(new Rectangle(tabX + i * (tabW + gap), top, tabW, rowH), RowRole.UpgradeTab, i, new Line(tabs[i], "", i));
        top += rowH + gap * 1.8f;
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

        AddRow(BackAt(after), RowRole.Back, -1, new Line("Vissza", "", -1));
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
                AddRow(new Rectangle(x, y, rowW, rowH), RowRole.Item, line.Code, line);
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

    string Title()
    {
        if (page == EquipPage.Shop && shopFocus >= 0)
            return shopFocus == 100 ? "Hajó" : shopFocus >= 10 ? Loadout.PowerNames[shopFocus - 10] : Loadout.WeaponNames[shopFocus];
        if (page == EquipPage.Loadout && picking == PickTarget.Weapon)
            return weaponSlot == 0 ? "Bal klikk" : "Jobb klikk";
        if (page == EquipPage.Loadout && picking == PickTarget.Power)
            return powerSlot == 0 ? "Erő 1" : "Erő 2";

        return page switch
        {
            EquipPage.Loadout => "Felszerelés",
            EquipPage.Shop => "Bolt",
            EquipPage.Upgrades => "Fejlesztések",
            _ => "Felszerelés",
        };
    }

    string? Hint(Loadout loadout)
    {
        if (page == EquipPage.Upgrades && selected < roles.Count && roles[selected] == RowRole.Item && rowItem[selected].Detail.Length > 0)
            return rowItem[selected].Detail;

        if (page == EquipPage.Upgrades && selected < roles.Count && roles[selected] == RowRole.UpgradeTab)
            return "Egy csoport fejlesztései";

        if (page == EquipPage.Loadout && selected < roles.Count)
        {
            RowRole role = roles[selected];
            if (role is RowRole.WeaponSlot or RowRole.PowerSlot)
                return "Megnyitja a választhatókat";
            if (role is RowRole.WeaponChoice or RowRole.PowerChoice && codes[selected] < 0)
                return "A hely üres marad";
            if (role == RowRole.WeaponChoice)
                return loadout.GearNote(codes[selected]);
            if (role == RowRole.PowerChoice)
                return loadout.GearNote(Loadout.WeaponNames.Length + codes[selected]);
            return picking == PickTarget.None ? "Vissza a menübe" : "Vissza a helyekhez";
        }

        if (page == EquipPage.Shop && shopFocus >= 0 && selected < rowItem.Count && !IsBack(selected) && rowItem[selected].Detail.Length > 0)
            return rowItem[selected].Detail;

        if (page == EquipPage.Shop && shopFocus < 0 && selected < rowItem.Count && !IsBack(selected))
        {
            Line line = rowItem[selected];
            if (ShopOwned(loadout, line.Code))
                return "Megnyitja a fejlesztéseket";
            if (line.Code < 10)
                return loadout.GearNote(line.Code);
            return loadout.GearNote(Loadout.WeaponNames.Length + line.Code - 10);
        }

        return page switch
        {
            EquipPage.Hub => "Enter nyit",
            EquipPage.Loadout => "Kattints egy helyre, és válassz a listából",
            EquipPage.Shop => shopFocus < 0 ? "Megszerzett tárgy: Fejlesztések. A többi megvehető" : "Enter fejleszt",
            _ => "Enter fejleszt",
        };
    }

    bool IsBack(int index) => index >= 0 && index < roles.Count && roles[index] == RowRole.Back;

    void AddRow(Rectangle rect, RowRole role, int code, Line line)
    {
        rows.Add(rect);
        roles.Add(role);
        codes.Add(code);
        rowItem.Add(line);
    }

    void MoveSpatial()
    {
        if (rows.Count == 0)
            return;

        int dx = 0;
        int dy = 0;
        if (IsKeyPressed(KeyboardKey.Left) || IsKeyPressed(KeyboardKey.A))
            dx = -1;
        if (IsKeyPressed(KeyboardKey.Right) || IsKeyPressed(KeyboardKey.D))
            dx = 1;
        if (IsKeyPressed(KeyboardKey.Up) || IsKeyPressed(KeyboardKey.W))
            dy = -1;
        if (IsKeyPressed(KeyboardKey.Down) || IsKeyPressed(KeyboardKey.S))
            dy = 1;
        if (dx == 0 && dy == 0)
            return;
        if (dy != 0)
            dx = 0;

        Rectangle here = rows[Math.Clamp(selected, 0, rows.Count - 1)];
        float cx = here.X + here.Width / 2f;
        float cy = here.Y + here.Height / 2f;
        int best = -1;
        float bestScore = float.MaxValue;
        for (int i = 0; i < rows.Count; i++)
        {
            if (i == selected)
                continue;

            Rectangle other = rows[i];
            float ox = other.X + other.Width / 2f - cx;
            float oy = other.Y + other.Height / 2f - cy;
            if (dx != 0 && MathF.Sign(ox) != dx)
                continue;
            if (dy != 0 && MathF.Sign(oy) != dy)
                continue;
            if (dx != 0 && MathF.Abs(ox) < 8f)
                continue;
            if (dy != 0 && MathF.Abs(oy) < 8f)
                continue;

            float along = dx != 0 ? MathF.Abs(ox) : MathF.Abs(oy);
            float cross = dx != 0 ? MathF.Abs(oy) : MathF.Abs(ox);
            float score = along + cross * 2.4f;
            if (score >= bestScore)
                continue;

            bestScore = score;
            best = i;
        }

        if (best < 0)
            return;

        selected = best;
        fromPointer = false;
        UiSfx.PlayMove();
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
        23 => loadout.UpgradeSlowSpread(),
        24 => loadout.UpgradeSlowTime(),
        28 => loadout.UpgradeEngine(),
        30 => loadout.UpgradeLaserDamage(),
        31 => loadout.UpgradeLaserRate(),
        32 => loadout.UpgradeLaserSpeed(),
        33 => loadout.UpgradeFlameRange(),
        34 => loadout.UpgradeFlamePower(),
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
