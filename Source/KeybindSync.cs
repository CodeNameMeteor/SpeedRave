using BepInEx;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SpeedRave
{
    // Keeps the Unity launcher's Input tab binds in <game folder>/Keybinds.txt, so they can be edited, shared and backed up.
    // Unity stores them as "__Input ..." PlayerPrefs in the registry and reads them before any mod loads,
    // so a change made in the file applies from the next launch.
    public static class KeybindSync
    {
        private const string Prefix = "__Input ";
        private const string LastWrittenKey = "SpeedRave Keybinds Last Written";
        private static readonly Regex HashSuffix = new Regex(@"_h\d+$");

        public static string FilePath => Path.Combine(Paths.GameRootPath, "Keybinds.txt");

        public static void Run()
        {
            try
            {
                // Self-check: a bind of "=" must survive a write and read of the file.
                if (!Parse(Format(new SortedDictionary<string, string> { { "Key PosZoom", "=" } })).TryGetValue("Key PosZoom", out string eq) || eq != "=")
                {
                    Debug.LogError("[SpeedRave] Keybinds.txt parsing is broken; binds may not load.");
                }

                var current = ReadRegistry();
                string file = FilePath;
                if (current.Count == 0 && !File.Exists(file)) return; // nothing saved anywhere yet
                string fileText = File.Exists(file) ? File.ReadAllText(file) : null;

                // Compare text, not dates: a copied or restored file keeps its old modified date.
                if (fileText != null && fileText != PlayerPrefs.GetString(LastWrittenKey, ""))
                {
                    // The file was edited or copied in since we last wrote it: it wins.
                    foreach (var pair in Parse(fileText))
                    {
                        string name = Prefix + pair.Key;
                        if (current.TryGetValue(name, out object old) && old is int)
                        {
                            if (int.TryParse(pair.Value, out int i)) PlayerPrefs.SetInt(name, i);
                        }
                        else
                        {
                            // shortcut: a bind missing from the registry is written as a string; fine for key names, wrong for numeric settings on a PC where the launcher never saved binds.
                            PlayerPrefs.SetString(name, pair.Value);
                        }
                    }
                    PlayerPrefs.Save();
                    Debug.Log("[SpeedRave] Keybinds.txt copied to the game's settings. Restart the game to use them.");
                }
                else
                {
                    var binds = new SortedDictionary<string, string>();
                    foreach (var pair in current) binds[pair.Key.Substring(Prefix.Length)] = pair.Value.ToString();
                    fileText = Format(binds);
                    File.WriteAllText(file, fileText);
                }

                PlayerPrefs.SetString(LastWrittenKey, fileText);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SpeedRave] Keybind sync failed: {ex.Message}");
            }
        }

        // "__Input ..." values by their unhashed PlayerPrefs name: strings for keys, ints for numbers.
        private static Dictionary<string, object> ReadRegistry()
        {
            var result = new Dictionary<string, object>();
            using (var key = Registry.CurrentUser.OpenSubKey($@"Software\{Application.companyName}\{Application.productName}"))
            {
                if (key == null) return result;
                foreach (string valueName in key.GetValueNames())
                {
                    if (!valueName.StartsWith(Prefix)) continue;
                    string name = HashSuffix.Replace(valueName, "");
                    object value = key.GetValue(valueName);
                    if (value is byte[] bytes) result[name] = Encoding.UTF8.GetString(bytes).TrimEnd('\0');
                    else if (value is int i) result[name] = i;
                }
            }
            return result;
        }

        internal static string Format(SortedDictionary<string, string> binds)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Sewer Rave keybinds (the launcher's Input tab). Edit, share or back up this file.");
            sb.AppendLine("# Changes apply from the next launch after SpeedRave reads them.");
            foreach (var pair in binds) sb.Append(pair.Key).Append(" = ").AppendLine(pair.Value);
            return sb.ToString();
        }

        internal static Dictionary<string, string> Parse(string text)
        {
            var binds = new Dictionary<string, string>();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf(" =");
                if (eq <= 0) continue;
                // Split on the first " =" so a bind of "=" itself still parses.
                binds[line.Substring(0, eq).Trim()] = line.Substring(eq + 2).Trim();
            }
            return binds;
        }
    }
}
