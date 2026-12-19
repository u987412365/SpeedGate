using System.IO;

namespace SpeedGate.App.ViewModels;

internal static class FavoritePreferences
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpeedGate");
    private static readonly string FileName = Path.Combine(Folder, "favorites.txt");

    internal static Dictionary<string, string> Load()
    {
        try
        {
            if (File.Exists(FileName))
            {
                var favorites = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string line in File.ReadLines(FileName))
                {
                    // v1.1.1까지는 실행 파일명만 한 줄에 하나씩 저장했다.
                    string[] fields = line.Split('\t', 2);
                    string name = fields[0];
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    favorites[name] = fields.Length == 2 && !string.IsNullOrWhiteSpace(fields[1])
                        ? fields[1] : name;
                }
                return favorites;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 로컬 설정에 접근할 수 없어도 모니터링은 계속한다.
        }
        return new(StringComparer.OrdinalIgnoreCase);
    }

    internal static bool Save(IReadOnlyDictionary<string, string> favorites)
    {
        string temporary = Path.Combine(Folder, Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllLines(temporary, favorites.Select(pair =>
                pair.Key + "\t" + pair.Value.ReplaceLineEndings(" ").Replace('\t', ' ')));
            File.Move(temporary, FileName, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
