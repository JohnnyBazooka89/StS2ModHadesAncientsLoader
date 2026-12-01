using System.Text.Json;
using MegaCrit.Sts2.Core.Debug;

namespace HadesAncientsLoader.HadesAncientsLoaderCode;

public static class LoadVersions
{
    public static string? GetSelectedSubmodPath(String id, String path)
    {
        var loadVersionsPath = Path.Combine(path, "loadVersions");
        if (!File.Exists(loadVersionsPath))
        {
            HadesAncientsLoaderMainFile.Logger.Info($"loadVersions file not found, path: {loadVersionsPath}");
            return path;
        }

        try
        {
            var json = File.ReadAllText(loadVersionsPath);
            var map = JsonSerializer.Deserialize<Dictionary<string, string>>(json);

            if (map == null)
            {
                HadesAncientsLoaderMainFile.Logger.Warn($"[loadVersions] {id}: loadVersions deserialized to null");
                return path;
            }

            var gameVersionText = GetGameVersion();
            if (gameVersionText == null || !TryParseVersion(gameVersionText, out var gameVersion))
            {
                HadesAncientsLoaderMainFile.Logger.Warn(
                    $"[loadVersions] {id}: could not read or parse game version '{gameVersionText ?? "<unavailable>"}'");
                return path;
            }

            Version? selectedVersion = null;
            string? subdir = null;

            // Treat each JSON key as the minimum game version for its folder.
            foreach (var (minimumVersionText, folder) in map)
            {
                if (!TryParseVersion(minimumVersionText, out var minimumVersion))
                {
                    HadesAncientsLoaderMainFile.Logger.Warn(
                        $"[loadVersions] {id}: ignoring invalid minimum version '{minimumVersionText}'");
                    continue;
                }

                if (minimumVersion <= gameVersion && (selectedVersion == null || minimumVersion > selectedVersion))
                {
                    selectedVersion = minimumVersion;
                    subdir = folder;
                }
            }

            if (selectedVersion == null || subdir == null)
            {
                HadesAncientsLoaderMainFile.Logger
                    .Info($"[loadVersions] {id}: no folder configured for game version '{gameVersion}', loading from root");
                return path;
            }

            subdir = subdir.TrimStart('/', '\\');
            var resolvedPath = Path.Combine(path, subdir);

            HadesAncientsLoaderMainFile.Logger
                .Info($"[loadVersions] {id}: selected folder '{resolvedPath}' for minimum version '{selectedVersion}' (game version '{gameVersion}')");

            return resolvedPath;
        }
        catch (Exception e)
        {
            HadesAncientsLoaderMainFile.Logger.Warn($"[loadVersions] {id}: failed to process loadVersions: {e}");
            return path;
        }
    }

    private static string? GetGameVersion()
    {
        return ReleaseInfoManager.Instance.ReleaseInfo?.Version;
    }

    private static bool TryParseVersion(string versionText, out Version version)
    {
        versionText = versionText.Trim();
        if (versionText.StartsWith('v') || versionText.StartsWith('V'))
        {
            versionText = versionText[1..];
        }

        return Version.TryParse(versionText, out version!);
    }
}