using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using GTA;
using GTA.Native;

// Add-On Weapon Manager for GTA V Legacy / ScriptHookVDotNet 3.
// Scans loose AddonWeapons Builder manifest.json files and supports a manual hash list.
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
    private readonly string folder;
    private readonly string manifest;
    private readonly string gameRoot;
    private bool menuOpen;
    private bool f7WasDown;
    private int selected;
    private int scroll;
    private bool previousUp, previousDown, previousEnter, previousBack, previousAmmo, previousRefresh, previousEquipAll;
    private string status = "Ready";
    private int statusUntil;

    public AddonWeaponManager()
    {
        gameRoot = AppDomain.CurrentDomain.BaseDirectory;
        folder = Path.Combine(gameRoot, "scripts", "AddonWeaponManager");
        manifest = Path.Combine(folder, "weapons.txt");
        Directory.CreateDirectory(folder);
        if (!File.Exists(manifest)) WriteExampleManifest();
        LoadWeapons();
        Tick += OnTick;
        Interval = 0;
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
        selected = Math.Max(0, Math.Min(selected, Math.Max(0, weapons.Count - 1)));
        scroll = Math.Max(0, Math.Min(scroll, Math.Max(0, weapons.Count - 8)));
        status = "Found " + weapons.Count + " entries (" + weapons.Count(w => w.Valid) + " valid).";
        statusUntil = Game.GameTime + 4500;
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

    private void OnTick(object sender, EventArgs e)
    {
        bool f7 = Game.IsKeyPressed(Keys.F7);
        if (f7 && !f7WasDown) { menuOpen = !menuOpen; if (menuOpen) LoadWeapons(); }
        f7WasDown = f7;
        if (!menuOpen) return;

        bool up = Game.IsKeyPressed(Keys.Up);
        bool down = Game.IsKeyPressed(Keys.Down);
        bool enter = Game.IsKeyPressed(Keys.Enter);
        bool back = Game.IsKeyPressed(Keys.Escape);
        bool ammo = Game.IsKeyPressed(Keys.A);
        bool refresh = Game.IsKeyPressed(Keys.R);
        bool equipAll = Game.IsKeyPressed(Keys.E);

        if (up && !previousUp && weapons.Count > 0) { selected = (selected - 1 + weapons.Count) % weapons.Count; KeepSelectionVisible(); }
        if (down && !previousDown && weapons.Count > 0) { selected = (selected + 1) % weapons.Count; KeepSelectionVisible(); }
        if (enter && !previousEnter) EquipSelected();
        if (ammo && !previousAmmo) RefillSelectedAmmo();
        if (refresh && !previousRefresh) LoadWeapons();
        if (equipAll && !previousEquipAll) EquipAll();
        if (back && !previousBack) menuOpen = false;

        previousUp = up; previousDown = down; previousEnter = enter; previousBack = back;
        previousAmmo = ammo; previousRefresh = refresh; previousEquipAll = equipAll;
        DrawMenu();
    }

    private void KeepSelectionVisible()
    {
        if (selected < scroll) scroll = selected;
        if (selected >= scroll + 8) scroll = selected - 7;
    }

    private void EquipSelected()
    {
        if (weapons.Count == 0) { SetStatus("No entries found. Add hashes to weapons.txt."); return; }
        WeaponEntry w = weapons[selected];
        if (!w.Valid) { SetStatus("Not valid/loaded: " + w.HashName); return; }
        Ped player = Game.Player.Character;
        Function.Call(Hash.GIVE_WEAPON_TO_PED, player.Handle, (uint)w.Hash, 9999, false, true);
        Function.Call(Hash.SET_PED_AMMO, player.Handle, (uint)w.Hash, 9999);
        Function.Call(Hash.SET_CURRENT_PED_WEAPON, player.Handle, (uint)w.Hash, true);
        SetStatus("Equipped " + w.Name);
    }

    private void RefillSelectedAmmo()
    {
        if (weapons.Count == 0) return;
        WeaponEntry w = weapons[selected];
        if (!w.Valid) { SetStatus("Weapon hash is not valid: " + w.HashName); return; }
        Function.Call(Hash.ADD_AMMO_TO_PED, Game.Player.Character.Handle, (uint)w.Hash, 9999);
        SetStatus("Ammo refilled: " + w.Name);
    }

    private void EquipAll()
    {
        int count = 0;
        Ped player = Game.Player.Character;
        foreach (WeaponEntry w in weapons)
        {
            if (!w.Valid) continue;
            Function.Call(Hash.GIVE_WEAPON_TO_PED, player.Handle, (uint)w.Hash, 9999, false, false);
            Function.Call(Hash.SET_PED_AMMO, player.Handle, (uint)w.Hash, 9999);
            count++;
        }
        SetStatus("Equipped " + count + " valid weapons.");
    }

    private void SetStatus(string message)
    {
        status = message;
        statusUntil = Game.GameTime + 3500;
    }

    private void DrawText(string text, float x, float y, float scale, int r, int g, int b, int a, bool bold = false)
    {
        Function.Call(Hash.SET_TEXT_FONT, bold ? 7 : 0);
        Function.Call(Hash.SET_TEXT_SCALE, 0.0f, scale);
        Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, a);
        Function.Call(Hash.SET_TEXT_OUTLINE);
        Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
        Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
        Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y);
    }

    private void Rect(float x, float y, float width, float height, int r, int g, int b, int a)
    {
        Function.Call(Hash.DRAW_RECT, x, y, width, height, r, g, b, a);
    }

    private void DrawMenu()
    {
        Rect(0.19f, 0.34f, 0.31f, 0.51f, 0, 0, 0, 205);
        Rect(0.19f, 0.105f, 0.31f, 0.055f, 20, 90, 150, 245);
        DrawText("ADD-ON WEAPON MANAGER", 0.055f, 0.087f, 0.38f, 255, 255, 255, 255, true);
        DrawText("GTA V LEGACY  |  F7 CLOSE", 0.055f, 0.145f, 0.25f, 190, 215, 235, 255);
        if (weapons.Count == 0)
        {
            DrawText("No entries found.", 0.06f, 0.22f, 0.32f, 255, 220, 150, 255);
            DrawText("Add entries to scripts/AddonWeaponManager/weapons.txt", 0.06f, 0.27f, 0.22f, 230, 230, 230, 255);
        }
        else
        {
            int end = Math.Min(weapons.Count, scroll + 8);
            for (int i = scroll; i < end; i++)
            {
                WeaponEntry w = weapons[i];
                float y = 0.19f + (i - scroll) * 0.047f;
                if (i == selected) Rect(0.19f, y + 0.012f, 0.285f, 0.041f, 35, 105, 155, 220);
                string label = w.Valid ? w.Name : w.Name + "  [NOT LOADED]";
                DrawText((i == selected ? "> " : "  ") + label, 0.06f, y, 0.27f,
                    w.Valid ? 255 : 160, w.Valid ? 255 : 160, w.Valid ? 255 : 160, 255);
            }
        }
        DrawText("ENTER Equip   A Ammo   E Equip All", 0.055f, 0.595f, 0.23f, 235, 235, 235, 255);
        DrawText("R Rescan   UP/DOWN Select   ESC Close", 0.055f, 0.625f, 0.22f, 190, 210, 225, 255);
        if (Game.GameTime < statusUntil) DrawText(status, 0.055f, 0.675f, 0.23f, 255, 220, 130, 255);
        DrawText("Entries: " + weapons.Count + " | Valid: " + weapons.Count(w => w.Valid), 0.055f, 0.71f, 0.21f, 175, 195, 210, 255);
    }
}
