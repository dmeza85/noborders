using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace NoBorders.Services
{
    public enum WallpaperEngineSyncResult
    {
        Disabled,
        Success,
        NoChange,
        ConfigNotFound,
        UserSectionNotFound,
        WriteFailed
    }

    public static class WallpaperEngineSync
    {
        private const string Action    = "pause";
        private const string Condition = "running";

        public static string? FindConfigPath(AppSettings settings)
        {
            if (!string.IsNullOrWhiteSpace(settings.WallpaperEngineConfigPathOverride))
            {
                string expanded = Environment.ExpandEnvironmentVariables(
                    settings.WallpaperEngineConfigPathOverride);
                return File.Exists(expanded) ? expanded : null;
            }

            foreach (string library in GetSteamLibraryPaths())
            {
                string candidate = Path.Combine(library, "steamapps", "common",
                    "wallpaper_engine", "config.json");
                if (File.Exists(candidate)) return candidate;
            }

            return null;
        }

        private static IEnumerable<string> GetSteamLibraryPaths()
        {
            string? steamPath =
                Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")
                    ?.GetValue("SteamPath") as string;

            if (string.IsNullOrWhiteSpace(steamPath))
                steamPath = Environment.ExpandEnvironmentVariables(
                    @"%ProgramFiles(x86)%\Steam");

            steamPath = steamPath.Replace('/', '\\');
            yield return steamPath;

            string vdfPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdfPath)) yield break;

            string text;
            try { text = File.ReadAllText(vdfPath); }
            catch { yield break; }

            foreach (Match m in Regex.Matches(text, "\"path\"\\s*\"([^\"]+)\""))
            {
                yield return m.Groups[1].Value
                    .Replace("\\\\", "\\")
                    .Replace('/', '\\');
            }
        }

        public static string? GetExeName(GameConfig g)
        {
            if (!string.IsNullOrWhiteSpace(g.ExePath))
                return Path.GetFileName(g.ExePath);

            if (!string.IsNullOrWhiteSpace(g.RegexPattern) &&
                g.RegexPattern.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                !Regex.IsMatch(g.RegexPattern[..^4], @"[\\^$.|?*+()[\]{}]"))
            {
                return g.RegexPattern;
            }

            return null;
        }

        public static WallpaperEngineSyncResult Reconcile(
            AppSettings settings, out List<string> unresolvedGameNames)
        {
            unresolvedGameNames = new List<string>();

            if (!settings.SyncGamesToWallpaperEngine)
                return WallpaperEngineSyncResult.Disabled;

            string? configPath = FindConfigPath(settings);
            if (configPath == null)
                return WallpaperEngineSyncResult.ConfigNotFound;

            var desired = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in settings.Games.Where(g => g.IsActive))
            {
                string? exe = GetExeName(g);
                if (exe == null) unresolvedGameNames.Add(g.GameName);
                else desired.Add(exe);
            }

            JsonNode? root;
            try { root = JsonNode.Parse(File.ReadAllText(configPath)); }
            catch { return WallpaperEngineSyncResult.WriteFailed; }

            JsonObject? userRules = root?[Environment.UserName]?["general"]?["user"] as JsonObject;
            if (userRules == null)
                return WallpaperEngineSyncResult.UserSectionNotFound;

            if (userRules["apprules"] is not JsonArray apprules)
            {
                apprules = new JsonArray();
                userRules["apprules"] = apprules;
            }

            bool changed = false;
            var managed = settings.WallpaperEngineManagedExes;

            bool MatchesOurSignature(JsonNode? rule, string exe) =>
                string.Equals((string?)rule?["executable"], exe, StringComparison.OrdinalIgnoreCase) &&
                string.Equals((string?)rule?["condition"], Condition, StringComparison.OrdinalIgnoreCase) &&
                string.Equals((string?)rule?["action"], Action, StringComparison.OrdinalIgnoreCase);

            foreach (string exe in desired)
            {
                if (apprules.Any(r => MatchesOurSignature(r, exe)))
                    continue;

                apprules.Add(new JsonObject
                {
                    ["action"]     = Action,
                    ["condition"]  = Condition,
                    ["executable"] = exe
                });
                managed.Add(exe);
                changed = true;
            }

            foreach (string exe in managed.Where(e => !desired.Contains(e)).ToList())
            {
                var toRemove = apprules.Where(r => MatchesOurSignature(r, exe)).ToList();
                foreach (var r in toRemove) apprules.Remove(r);
                managed.Remove(exe);
                changed = true;
            }

            if (!changed) return WallpaperEngineSyncResult.NoChange;

            try
            {
                string tempPath = configPath + ".nb-tmp";
                File.WriteAllText(tempPath, root!.ToJsonString(
                    new JsonSerializerOptions { WriteIndented = true }));
                File.Replace(tempPath, configPath, null);
            }
            catch
            {
                return WallpaperEngineSyncResult.WriteFailed;
            }

            settings.WallpaperEngineLastWriteUtc = DateTime.UtcNow;
            return WallpaperEngineSyncResult.Success;
        }

        public readonly record struct PendingRestartInfo(bool RestartNeeded, string? ExePath);

        public static PendingRestartInfo GetPendingRestartInfo(AppSettings settings)
        {
            if (settings.WallpaperEngineLastWriteUtc == null)
                return new PendingRestartInfo(false, null);

            string? exePath = null;
            string? configPath = FindConfigPath(settings);
            if (configPath != null)
            {
                string dir = Path.GetDirectoryName(configPath)!;
                string candidate64 = Path.Combine(dir, "wallpaper64.exe");
                string candidate32 = Path.Combine(dir, "wallpaper32.exe");
                exePath = File.Exists(candidate64) ? candidate64
                    : File.Exists(candidate32) ? candidate32
                    : null;
            }

            Process? weProcess;
            try
            {
                weProcess = Process.GetProcessesByName("wallpaper64")
                    .Concat(Process.GetProcessesByName("wallpaper32"))
                    .FirstOrDefault();
            }
            catch
            {
                return new PendingRestartInfo(false, exePath);
            }

            if (weProcess == null)
                return new PendingRestartInfo(false, exePath);

            try
            {
                bool stale = weProcess.StartTime.ToUniversalTime() < settings.WallpaperEngineLastWriteUtc.Value;
                return new PendingRestartInfo(stale, exePath);
            }
            catch
            {
                return new PendingRestartInfo(false, exePath);
            }
        }
    }
}
