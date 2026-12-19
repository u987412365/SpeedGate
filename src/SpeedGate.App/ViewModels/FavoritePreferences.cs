using System.IO;

namespace SpeedGate.App.ViewModels;

internal static class FavoritePreferences
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpeedGate");
    private static readonly string FileName = Path.Combine(Folder, "favorites.txt");

    internal static HashSet<string> Load()
    {
        try
        {
            if (File.Exists(FileName))
            {
                return File.ReadLines(FileName).Where(name => !string.IsNullOrWhiteSpace(name))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 로컬 설정에 접근할 수 없어도 모니터링은 계속한다.
        }
        return new(StringComparer.OrdinalIgnoreCase);
    }

    internal static bool Save(IEnumerable<string> names)
    {
        string temporary = Path.Combine(Folder, Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllLines(temporary, names);
            File.Move(temporary, FileName, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
