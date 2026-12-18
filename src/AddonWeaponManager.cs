using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using LemonUI;
using LemonUI.Menus;

public sealed class AddonWeaponManager : Script
{
    private sealed class WeaponEntry
    {
        public string Name;
        public string HashName;
        public WeaponHash Hash;
        public bool Valid;
    }

    private readonly List<WeaponEntry> weapons = new List<WeaponEntry>();
    private readonly ObjectPool pool = new ObjectPool();
    private readonly NativeMenu menu = new NativeMenu("ADD-ON WEAPON MANAGER", "Installed add-on weapons");
    private readonly string folder;
    private readonly string manifest;
    private readonly string gameRoot;
    private string status = "Ready";
    private bool f7WasDown;

    public AddonWeaponManager()
    {
        gameRoot = AppDomain.CurrentDomain.BaseDirectory;
        folder = Path.Combine(gameRoot, "scripts", "AddonWeaponManager");
        manifest = Path.Combine(folder, "weapons.txt");
        Directory.CreateDirectory(folder);
        if (!File.Exists(manifest)) WriteExampleManifest();

        pool.Add(menu);
        LoadWeapons();
        Tick += OnTick;
        Interval = 0;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.F7 || e.Alt || e.Control || e.Shift) return;
        if (menu.Visible) menu.Visible = false;
        else
        {
            LoadWeapons();
            menu.Visible = true;
        }
    }

    private void OnTick(object sender, EventArgs e)
    {
        // Poll the key state instead of relying on Script.KeyDown, which can be
        // missed when another script or menu consumes the keyboard event.
        bool f7Down = Game.IsKeyPressed(Keys.F7);
        if (f7Down && !f7WasDown)
        {
            if (menu.Visible) menu.Visible = false;
            else
            {
                LoadWeapons();
                menu.Visible = true;
            }
        }
        f7WasDown = f7Down;
        pool.Process();
    }

    private void WriteExampleManifest()
    {
        File.WriteAllText(manifest,
            "# One weapon per line: DISPLAY NAME|WEAPON_HASH_NAME\r\n" +
            "# Example: Vintage Pistol|WEAPON_VINTAGEPISTOL\r\n");
    }

    private void LoadWeapons()
    {
        weapons.Clear();
        Dictionary<string, WeaponEntry> found = new Dictionary<string, WeaponEntry>(StringComparer.OrdinalIgnoreCase);
        ScanBuilderManifests(Path.Combine(gameRoot, "update", "x64", "dlcpacks"), found);
        ScanBuilderManifests(Path.Combine(gameRoot, "mods", "update", "x64", "dlcpacks"), found);
        ScanBuilderManifests(Path.Combine(folder, "imports"), found);

        if (File.Exists(manifest))
        {
            foreach (string raw in File.ReadAllLines(manifest))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] parts = line.Split('|');
                string hashName = parts.Length > 1 ? parts[1].Trim() : parts[0].Trim();
                string display = parts.Length > 1 ? parts[0].Trim() : FriendlyName(hashName);
                AddWeapon(found, display, hashName);
            }
        }

        weapons.AddRange(found.Values);
        weapons.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        status = "Found " + weapons.Count + " entries (" + weapons.Count(w => w.Valid) + " valid).";
        RebuildMenu();
    }

    private void ScanBuilderManifests(string root, Dictionary<string, WeaponEntry> found)
    {
        if (!Directory.Exists(root)) return;
        try
        {
            foreach (string file in Directory.GetFiles(root, "manifest.json", SearchOption.AllDirectories))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    string hashName = ReadJsonString(json, "weapon_hash");
                    if (string.IsNullOrEmpty(hashName)) continue;
                    string display = ReadJsonString(json, "weapon_name");
                    if (string.IsNullOrEmpty(display)) display = ReadJsonString(json, "name");
                    if (string.IsNullOrEmpty(display))
                        display = FriendlyName(new DirectoryInfo(Path.GetDirectoryName(file)).Name);
                    AddWeapon(found, display, hashName);
                }
                catch { }
            }
        }
        catch { }
    }

    private string ReadJsonString(string json, string key)
    {
        Match match = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private string FriendlyName(string value)
    {
        string name = value.Replace('_', ' ').Replace('-', ' ').Trim();
        return Regex.Replace(name, "\\s+", " ").ToUpperInvariant();
    }

    private void AddWeapon(Dictionary<string, WeaponEntry> found, string display, string hashName)
    {
        if (string.IsNullOrEmpty(hashName) || !hashName.StartsWith("WEAPON_", StringComparison.OrdinalIgnoreCase)) return;
        if (found.ContainsKey(hashName)) return;
        int rawHash = Game.GenerateHash(hashName);
        bool valid = Function.Call<bool>(Hash.IS_WEAPON_VALID, rawHash);
        found.Add(hashName, new WeaponEntry {
            Name = string.IsNullOrEmpty(display) ? FriendlyName(hashName) : display,
            HashName = hashName, Hash = (WeaponHash)rawHash, Valid = valid
        });
    }

    private void RebuildMenu()
    {
        menu.Clear();

        NativeItem equipAll = new NativeItem("Equip All Valid Weapons", "Give every detected weapon that GTA currently recognizes.");
        equipAll.Activated += (sender, args) => EquipAll();
        menu.Add(equipAll);

        NativeItem rescan = new NativeItem("Rescan Weapons", "Scan the DLC folders and weapons.txt again.");
        rescan.Activated += (sender, args) => LoadWeapons();
        menu.Add(rescan);

        NativeItem ammo = new NativeItem("Refill All Weapon Ammo", "Refill ammo for every detected weapon GTA recognizes.");
        ammo.Activated += (sender, args) => {
            RefillAllAmmo();
        };
        menu.Add(ammo);

        menu.Add(new NativeSeparatorItem("WEAPONS  (" + weapons.Count + ")"));

        foreach (WeaponEntry weapon in weapons)
        {
            string title = weapon.Name + (weapon.Valid ? "" : "  [NOT LOADED]");
            string description = weapon.HashName + (weapon.Valid
                ? "\nPress Enter to equip this weapon."
                : "\nGTA does not currently recognize this weapon hash.");
            NativeItem item = new NativeItem(title, description);
            item.Enabled = weapon.Valid;
            item.Activated += (sender, args) => EquipWeapon(weapon);
            menu.Add(item);
        }

        if (weapons.Count == 0)
        {
            NativeItem empty = new NativeItem("No weapons detected", "Add DISPLAY NAME|WEAPON_HASH_NAME entries to scripts/AddonWeaponManager/weapons.txt.");
            empty.Enabled = false;
            menu.Add(empty);
        }
    }

    private void EquipWeapon(WeaponEntry weapon)
    {
        if (!weapon.Valid) { SetStatus("Not loaded: " + weapon.HashName); return; }
        Ped player = Game.Player.Character;
        Function.Call(Hash.GIVE_WEAPON_TO_PED, player.Handle, (uint)weapon.Hash, 9999, false, true);
        Function.Call(Hash.SET_PED_AMMO, player.Handle, (uint)weapon.Hash, 9999);
        Function.Call(Hash.SET_CURRENT_PED_WEAPON, player.Handle, (uint)weapon.Hash, true);
        SetStatus("Equipped " + weapon.Name);
    }

    private void RefillAmmo(WeaponEntry weapon)
    {
        if (!weapon.Valid) { SetStatus("Weapon hash is not valid: " + weapon.HashName); return; }
        Function.Call(Hash.ADD_AMMO_TO_PED, Game.Player.Character.Handle, (uint)weapon.Hash, 9999);
        SetStatus("Ammo refilled: " + weapon.Name);
    }

    private void RefillAllAmmo()
    {
        int count = 0;
        Ped player = Game.Player.Character;
        foreach (WeaponEntry weapon in weapons)
        {
            if (!weapon.Valid) continue;
            Function.Call(Hash.ADD_AMMO_TO_PED, player.Handle, (uint)weapon.Hash, 9999);
            count++;
        }
        SetStatus("Refilled ammo for " + count + " weapons.");
    }

    private void EquipAll()
    {
        int count = 0;
        Ped player = Game.Player.Character;
        foreach (WeaponEntry weapon in weapons)
        {
            if (!weapon.Valid) continue;
            Function.Call(Hash.GIVE_WEAPON_TO_PED, player.Handle, (uint)weapon.Hash, 9999, false, false);
            Function.Call(Hash.SET_PED_AMMO, player.Handle, (uint)weapon.Hash, 9999);
            count++;
        }
        SetStatus("Equipped " + count + " valid weapons.");
    }

    private void SetStatus(string message)
    {
        status = message;
        menu.Name = message;
    }
}
