using System.IO;

namespace SpeedGate.App.ViewModels;

internal static class AdapterPreference
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpeedGate");
    private static readonly string FileName = Path.Combine(Folder, "adapter.txt");

    internal static string? Load()
    {
        try
        {
            if (File.Exists(FileName) && new FileInfo(FileName).Length <= 256)
            {
                var value = File.ReadAllText(FileName).Trim();
                return value.Length > 0 ? value : null;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 설정에 접근할 수 없으면 자동 선택으로 시작한다.
        }
        return null;
    }

    internal static bool Save(string? id)
    {
        try
        {
            if (id is null)
            {
                if (Directory.Exists(Folder))
                {
                    File.Delete(FileName);
                }
            }
            else
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(FileName, id);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
