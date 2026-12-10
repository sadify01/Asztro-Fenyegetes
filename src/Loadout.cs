namespace AsztroFenyegetes;

enum Weapon
{
    Basic,
    Spread,
    Pierce,
    Rocket,
    Mine,
    Machine,
    Laser,
    Flame,
}

enum PowerKind
{
    Slow,
    Armor,
    Loot,
}

sealed class Loadout
{
    public const int Max = 5;
    public const int PowerPrice = 70;

    public static readonly string[] WeaponNames = ["Puska", "Sörét", "Átszúró", "Rakéta", "Akna", "Géppuska", "Lézer", "Lángszóró"];
    public static readonly string[] PowerNames = ["Fagyasztás", "Páncél", "Zsákmány"];

    public int Coins = 100_000_000;
    public readonly bool[] Owned = [true, false, false, false, false, false, false, false];
    public readonly int[] Slots = [0, -1];
    public int Rate;
    public int ShotSpeed;
    public int ShotDamage;
    public int Reload;
    public int RocketSpeed;
    public int RocketDamage;
    public int Accuracy;
    public int SpreadLevel;
    public int PierceLevel;
    public int MineLevel;
    public int GunRate;
    public int GunSpray;
    public int GunCool;
    public int LaserDamage;
    public int LaserRate;
    public int LaserSpeed;
    public int FlameRange;
    public int FlamePower;
    public int Health;
    public int Engine;
    public int SlowStrength;
    public int SlowTime;
    public int SlowSpread;
    public readonly bool[] PowerOwned = new bool[3];
    public readonly int[] PowerLevel = new int[3];
    public readonly int[] PowerSlots = [-1, -1];

    public float FireCooldown => 0.25f * MathF.Pow(0.82f, Rate);
    public float ShotSpeedScale => 1f + ShotSpeed * 0.2f;
    public float ShotDamageAmount => 25f * (1f + ShotDamage * 0.4f);
    public float RocketReloadTime => 3.6f * MathF.Pow(0.86f, Reload);
    public float RocketSpeedScale => 1f + RocketSpeed * 0.28f;
    public float RocketDamageAmount => 150f * (1f + RocketDamage * 0.38f);
    public float TurnRate => 1.05f + Accuracy * 1.4f;
    public int SpreadCount => 3 + SpreadLevel;
    public float SpreadCooldown => 0.42f * MathF.Pow(0.9f, SpreadLevel);
    public float SpreadScale => 0.62f;
    public float SpreadDamage => 9f * (1f + SpreadLevel * 0.2f);
    public float SpreadFan => 0.36f + SpreadLevel * 0.025f;
    public float PierceCooldown => 0.52f * MathF.Pow(0.9f, PierceLevel);
    public float PierceDamage => 42f * (1f + PierceLevel * 0.42f);
    public float PierceSpeed => 1.05f + PierceLevel * 0.1f;
    public float MineCooldown => 1.35f * MathF.Pow(0.86f, MineLevel);
    public float MineDamage => 70f * (1f + MineLevel * 0.4f);
    public float MineRadius => 0.5f + MineLevel * 0.1f;
    public int MineCap => 2 + MineLevel / 2;
    public float GunInterval => 0.04f * MathF.Pow(0.88f, GunRate - Max);
    public float GunSprayTime => 1.2f + GunSpray * 0.32f;
    public float GunRecover => 3.4f - GunCool * 0.36f;
    public float GunDamage => 7f;
    public float GunScale => 0.7f;
    public float LaserInterval => 0.38f * MathF.Pow(0.9f, LaserRate);
    public float LaserHit => 36f * (1f + LaserDamage * 0.28f);
    public float LaserSpeedScale => 3.2f + LaserSpeed * 1.16f;
    public float FlameReach => 2.5f + FlameRange * 0.7f;
    public float FlameDps => 52f * (1f + FlamePower * 0.38f);
    public float MaxHp => 1000f * (1f + Health * 0.22f);
    public bool SlowOn => PowerSlots[0] == (int)PowerKind.Slow || PowerSlots[1] == (int)PowerKind.Slow;
    public int SlowPercent => (int)MathF.Round(30f + SlowStrength * 14f);
    public float SlowPace => SlowOn ? 1f - SlowPercent / 100f : 1f;
    public float SlowHold => 1.6f + SlowTime * 0.7f;
    public float SlowSeconds => SlowOn ? SlowHold : 0f;
    public float SlowReach => 1.8f - SlowSpread * 0.25f;
    public float DamageTaken => PowerRank(PowerKind.Armor) is int armor ? MathF.Max(0.42f, 0.84f - armor * 0.08f) : 1f;
    public float MoveScale => 1f + Engine * 0.14f;
    public float LootScale => PowerRank(PowerKind.Loot) is int loot ? 1.15f + loot * 0.17f : 1f;

    public static int Price(int level) => (int)MathF.Round(18f * MathF.Pow(1.72f, level));

    public static int WeaponPrice(int index) => index switch
    {
        1 => 100,
        2 => 140,
        3 => 240,
        4 => 110,
        5 => 150,
        6 => 160,
        7 => 190,
        _ => 0,
    };

    public int SlotWeapon(int slot) => slot >= 0 && slot < Slots.Length ? Slots[slot] : -1;

    public string SlotName(int slot)
    {
        int weapon = SlotWeapon(slot);
        return weapon < 0 ? "Üres" : WeaponNames[weapon];
    }

    public string PowerSlotName(int slot)
    {
        if (slot < 0 || slot >= PowerSlots.Length || PowerSlots[slot] < 0)
            return "Üres";

        return PowerNames[PowerSlots[slot]];
    }

    public string Rank(int level) => level >= Max ? "Max" : $"{level}/{Max}   {Price(level)}";

    public void CyclePower(int slot, int direction)
    {
        if (slot is < 0 or > 1 || direction == 0)
            return;

        Span<int> options = stackalloc int[5];
        int count = 0;
        options[count++] = -1;
        for (int i = 0; i < PowerOwned.Length; i++)
        {
            if (PowerOwned[i] && PowerSlots[1 - slot] != i)
                options[count++] = i;
        }

        int current = PowerSlots[slot];
        int at = 0;
        for (int i = 0; i < count; i++)
        {
            if (options[i] != current)
                continue;

            at = i;
            break;
        }

        int step = direction > 0 ? 1 : count - 1;
        PowerSlots[slot] = options[(at + step) % count];
    }

    public bool Buy(int row)
    {
        switch (row)
        {
            case 0: return Upgrade(ref Rate);
            case 1: return Upgrade(ref ShotSpeed);
            case 2: return Upgrade(ref ShotDamage);
            case 3: return Upgrade(ref Health);
            case 4: return BuyWeapon(3);
            case 5: return Owned[3] && Upgrade(ref Reload);
            case 6: return Owned[3] && Upgrade(ref RocketSpeed);
            case 7: return Owned[3] && Upgrade(ref RocketDamage);
            case 8: return Owned[3] && Upgrade(ref Accuracy);
            default: return false;
        }
    }

    public string Describe(int row)
    {
        if (row == 3)
            return Health >= Max ? "Max" : $"{Health}/{Max}   {Price(Health)}";
        if (row == 4)
            return Owned[3] ? "Megvan" : $"Megvesz   {WeaponPrice(3)}";
        if (row is >= 5 and <= 8 && !Owned[3])
            return "Zárva";

        int level = row switch
        {
            0 => Rate,
            1 => ShotSpeed,
            2 => ShotDamage,
            5 => Reload,
            6 => RocketSpeed,
            7 => RocketDamage,
            8 => Accuracy,
            _ => 0,
        };
        return level >= Max ? "Max" : $"{level}/{Max}   {Price(level)}";
    }

    public bool BuyWeapon(int index)
    {
        if (index <= 0 || index >= Owned.Length || Owned[index] || !Spend(WeaponPrice(index)))
            return false;

        Owned[index] = true;
        if (Slots[1] < 0)
            Slots[1] = index;
        return true;
    }

    public bool UpgradeWeapon(int index)
    {
        if (index <= 0 || !Owned[index])
            return false;

        return index switch
        {
            1 => Upgrade(ref SpreadLevel),
            2 => Upgrade(ref PierceLevel),
            3 => Owned[3] && Upgrade(ref Reload),
            4 => Upgrade(ref MineLevel),
            5 => Upgrade(ref GunRate),
            _ => false,
        };
    }

    public int WeaponLevel(int index) => index switch
    {
        1 => SpreadLevel,
        2 => PierceLevel,
        3 => Reload,
        4 => MineLevel,
        5 => GunRate,
        _ => 0,
    };

    public string WeaponValue(int index)
    {
        if (index > 0 && !Owned[index])
            return $"Megvesz   {WeaponPrice(index)}";

        string state = Slots[0] == index || Slots[1] == index ? "Be" : "Kész";
        if (index == 0)
            return state;

        int level = WeaponLevel(index);
        string rank = level >= Max ? "Max" : $"{level}/{Max}";
        return $"{state}   {rank}";
    }

    public string WeaponAssign(int index)
    {
        if (index > 0 && !Owned[index])
            return "Nincs meg";
        if (Slots[0] == index)
            return "Bal klikk";
        if (Slots[1] == index)
            return "Jobb klikk";
        return "Nincs";
    }

    public string PowerAssign(int index)
    {
        if (!PowerOwned[index])
            return "Nincs meg";
        if (PowerSlots[0] == index)
            return "Erő 1";
        if (PowerSlots[1] == index)
            return "Erő 2";
        return "Nincs";
    }

    public void CycleWeaponAssign(int weapon, int direction)
    {
        if (direction == 0 || (uint)weapon >= (uint)Owned.Length || !Owned[weapon])
            return;

        int place = Slots[0] == weapon ? 0 : Slots[1] == weapon ? 1 : -1;
        int next = place switch
        {
            -1 => direction > 0 ? 0 : 1,
            0 => direction > 0 ? 1 : -1,
            _ => direction > 0 ? -1 : 0,
        };
        AssignWeapon(weapon, next);
    }

    public void CyclePowerAssign(int power, int direction)
    {
        if (direction == 0 || (uint)power >= (uint)PowerOwned.Length || !PowerOwned[power])
            return;

        int place = PowerSlots[0] == power ? 0 : PowerSlots[1] == power ? 1 : -1;
        int next = place switch
        {
            -1 => direction > 0 ? 0 : 1,
            0 => direction > 0 ? 1 : -1,
            _ => direction > 0 ? -1 : 0,
        };
        AssignPower(power, next);
    }

    public void AssignWeapon(int weapon, int place)
    {
        if ((uint)weapon >= (uint)Owned.Length || !Owned[weapon])
            return;

        if (place == 0)
        {
            int displaced = Slots[0] == weapon ? -1 : Slots[0];
            Slots[0] = weapon;
            if (Slots[1] == weapon)
                Slots[1] = displaced;
            else if (displaced >= 0 && Slots[1] < 0)
                Slots[1] = displaced;
        }
        else if (place == 1)
        {
            int displaced = Slots[1] == weapon ? -1 : Slots[1];
            Slots[1] = weapon;
            if (Slots[0] == weapon)
                Slots[0] = displaced >= 0 ? displaced : 0;
        }
        else
        {
            if (Slots[1] == weapon)
                Slots[1] = -1;
            if (Slots[0] == weapon)
            {
                Slots[0] = Slots[1] >= 0 ? Slots[1] : 0;
                if (Slots[1] == Slots[0])
                    Slots[1] = -1;
            }
        }

        if (Slots[0] < 0)
            Slots[0] = 0;
        if (Slots[1] == Slots[0])
            Slots[1] = -1;
    }

    public void AssignPower(int power, int place)
    {
        if ((uint)power >= (uint)PowerOwned.Length || !PowerOwned[power])
            return;

        if (place == 0)
        {
            int displaced = PowerSlots[0] == power ? -1 : PowerSlots[0];
            PowerSlots[0] = power;
            if (PowerSlots[1] == power)
                PowerSlots[1] = displaced;
            else if (displaced >= 0 && PowerSlots[1] < 0)
                PowerSlots[1] = displaced;
        }
        else if (place == 1)
        {
            int displaced = PowerSlots[1] == power ? -1 : PowerSlots[1];
            PowerSlots[1] = power;
            if (PowerSlots[0] == power)
                PowerSlots[0] = displaced;
        }
        else
        {
            if (PowerSlots[0] == power)
                PowerSlots[0] = -1;
            if (PowerSlots[1] == power)
                PowerSlots[1] = -1;
        }

        if (PowerSlots[0] >= 0 && PowerSlots[0] == PowerSlots[1])
            PowerSlots[1] = -1;
    }

    public void EquipWeapon(int slot, int weapon)
    {
        if (slot is < 0 or > 1)
            return;
        if (weapon < 0)
        {
            if (slot == 1)
                Slots[1] = -1;
            return;
        }

        if ((uint)weapon >= (uint)Owned.Length || !Owned[weapon])
            return;

        int other = 1 - slot;
        if (Slots[other] == weapon)
        {
            int previous = Slots[slot];
            if (previous >= 0 && previous != weapon)
                Slots[other] = previous;
            else if (slot == 0)
                Slots[1] = -1;
            else
                return;
        }

        Slots[slot] = weapon;
        if (Slots[0] < 0)
            Slots[0] = 0;
    }

    public void EquipPower(int slot, int power)
    {
        if (slot is < 0 or > 1)
            return;
        if (power < 0)
        {
            PowerSlots[slot] = -1;
            return;
        }

        if ((uint)power >= (uint)PowerOwned.Length || !PowerOwned[power])
            return;

        int other = 1 - slot;
        if (PowerSlots[other] == power)
        {
            int previous = PowerSlots[slot];
            PowerSlots[other] = previous == power ? -1 : previous;
        }

        PowerSlots[slot] = power;
    }

    public void CycleSlot(int slot, int direction)
    {
        if (slot is < 0 or > 1 || direction == 0)
            return;

        int current = Slots[slot];
        for (int step = 1; step <= WeaponNames.Length + 1; step++)
        {
            int next = WrapSlot(current + direction * step, slot);
            if (next >= 0 && !Owned[next])
                continue;
            if (next >= 0 && Slots[1 - slot] == next)
                continue;

            Slots[slot] = next;
            return;
        }
    }

    public bool ToggleWeapon(int index)
    {
        if (index < 0 || index >= Owned.Length || !Owned[index])
            return false;

        if (Slots[0] == index)
        {
            if (Slots[1] >= 0)
            {
                Slots[0] = Slots[1];
                Slots[1] = -1;
            }

            return true;
        }

        if (Slots[1] == index)
        {
            Slots[1] = -1;
            return true;
        }

        if (Slots[1] < 0)
            Slots[1] = index;
        else
            Slots[1] = index;
        return true;
    }

    public bool TogglePower(int index)
    {
        if ((uint)index >= (uint)PowerOwned.Length)
            return false;
        if (!PowerOwned[index])
            return Spend(PowerPrice) && (PowerOwned[index] = true);

        int equipped = Array.IndexOf(PowerSlots, index);
        if (equipped >= 0)
        {
            PowerSlots[equipped] = -1;
            return true;
        }

        for (int i = 0; i < PowerSlots.Length; i++)
        {
            if (PowerSlots[i] >= 0)
                continue;

            PowerSlots[i] = index;
            return true;
        }

        PowerSlots[1] = index;
        return true;
    }

    public bool UpgradeGunRate() => Owned[(int)Weapon.Machine] && Upgrade(ref GunRate);

    public bool UpgradeGunSpray() => Owned[(int)Weapon.Machine] && Upgrade(ref GunSpray);

    public bool UpgradeGunCool() => Owned[(int)Weapon.Machine] && Upgrade(ref GunCool);

    public bool UpgradeLaserDamage() => Owned[(int)Weapon.Laser] && Upgrade(ref LaserDamage);

    public bool UpgradeLaserRate() => Owned[(int)Weapon.Laser] && Upgrade(ref LaserRate);

    public bool UpgradeLaserSpeed() => Owned[(int)Weapon.Laser] && Upgrade(ref LaserSpeed);

    public bool UpgradeFlameRange() => Owned[(int)Weapon.Flame] && Upgrade(ref FlameRange);

    public bool UpgradeFlamePower() => Owned[(int)Weapon.Flame] && Upgrade(ref FlamePower);

    public bool UpgradeSlowStrength() => PowerOwned[(int)PowerKind.Slow] && Upgrade(ref SlowStrength);

    public bool UpgradeSlowTime() => PowerOwned[(int)PowerKind.Slow] && Upgrade(ref SlowTime);

    public bool UpgradeSlowSpread() => PowerOwned[(int)PowerKind.Slow] && Upgrade(ref SlowSpread);

    public string Offer(string stat, int level) => level >= Max ? $"{stat}   Max" : $"{stat}   {Price(level)} érme";

    public string GearNote(int index)
    {
        if (index < WeaponNames.Length)
        {
            if (index > 0 && !Owned[index])
                return $"{WeaponNames[index]} nincs meg. {WeaponPrice(index)} érme a boltban.";

            return index switch
            {
                0 => $"{WeaponNames[0]}: {Whole(ShotDamageAmount)} sebzés, {Secs(FireCooldown)} két lövés között.",
                1 => $"{WeaponNames[1]}: {SpreadCount} kisebb lövedék, egyenként {Whole(SpreadDamage)} sebzés.",
                2 => $"Átszúró: {Whole(PierceDamage)} sebzés, áthalad az ellenségeken.",
                3 => $"Rakéta: {Whole(RocketDamageAmount)} sebzés, újratöltés {Secs(RocketReloadTime)}.",
                4 => $"Akna: {Whole(MineDamage)} sebzés, egyszerre {MineCap} lehet kint.",
                5 => $"Géppuska: {Whole(GunDamage)} sebzés, {Secs(GunInterval)} két lövés között. {Secs(GunSprayTime)} tűz után túlmelegszik, hűlés {Secs(GunRecover)}.",
                6 => $"Lézer: {Whole(LaserHit)} sebzés, sebesség ×{Mult(LaserSpeedScale)}, {Secs(LaserInterval)} két lövés között.",
                _ => $"Lángszóró: {Whole(FlameDps)} sebzés másodpercenként, hatótáv {Mult(FlameReach)} hajóhossz. Minden hajót sebez a lángban, és leolvasztja a jeget.",
            };
        }

        int power = index - WeaponNames.Length;
        if ((uint)power >= (uint)PowerNames.Length)
            return "Balra és jobbra választ helyet";
        if (!PowerOwned[power])
            return $"{PowerNames[power]} nincs meg. {PowerPrice} érme a boltban.";

        return power switch
        {
            0 => $"Találat {SlowPercent}%-kal fagyaszt, {Secs(SlowHold)} ideig. Teljes fagy {Secs(SlowReach)} alatt egy normál hajón.",
            2 => $"Hajtómű: +{MovePercent}% mozgás.",
            _ => $"Zsákmány: +{LootPercent}% érme.",
        };
    }

    public int ArmorPercent => PercentOff(PowerLevel[(int)PowerKind.Armor], 0.84f, 0.08f, 0.42f);

    public int MovePercent => Engine * 14;

    public bool UpgradeEngine() => Upgrade(ref Engine);
    public int LootPercent => (int)MathF.Round((0.15f + PowerLevel[(int)PowerKind.Loot] * 0.17f) * 100f);

    static int PercentOff(int level, float start, float step, float floor)
    {
        float factor = MathF.Max(floor, start - level * step);
        return (int)MathF.Round((1f - factor) * 100f);
    }

    public static string Whole(float value) => MathF.Round(value).ToString("0");

    public static string Mult(float value)
    {
        string text = value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        return text.Replace('.', ',');
    }

    public static string Secs(float seconds)
    {
        string text = seconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        return text.Replace('.', ',') + " mp";
    }

    public bool UpgradePower(int index)
    {
        if ((uint)index >= (uint)PowerOwned.Length || !PowerOwned[index])
            return false;

        return Upgrade(ref PowerLevel[index]);
    }

    public string PowerValue(int index)
    {
        if (!PowerOwned[index])
            return $"Megvesz   {PowerPrice}";

        bool on = PowerSlots[0] == index || PowerSlots[1] == index;
        int level = PowerLevel[index];
        string rank = level >= Max ? "Max" : $"{level}/{Max}";
        return $"{(on ? "Be" : "Ki")}   {rank}";
    }

    int? PowerRank(PowerKind power)
    {
        int index = (int)power;
        if (PowerSlots[0] != index && PowerSlots[1] != index)
            return null;

        return PowerLevel[index];
    }

    static int WrapSlot(int value, int slot)
    {
        int origin = slot == 0 ? 0 : -1;
        int span = slot == 0 ? WeaponNames.Length : WeaponNames.Length + 1;
        int shifted = value - origin;
        shifted = ((shifted % span) + span) % span;
        return origin + shifted;
    }

    bool Upgrade(ref int level)
    {
        if (level >= Max || !Spend(Price(level)))
            return false;

        level++;
        return true;
    }

    bool Spend(int cost)
    {
        if (Coins < cost)
            return false;

        Coins -= cost;
        return true;
    }
}
