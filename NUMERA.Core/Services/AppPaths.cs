namespace Numera.Core.Services;

/// <summary>Local storage locations. NUMERA never writes outside the user's local application data directory.</summary>
public static class AppPaths
{
    public const string AppFolderName = "NUMERA";

    public static string DataDirectory
    {
        get
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData))
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                localAppData = string.IsNullOrWhiteSpace(userProfile)
                    ? Path.Combine(Path.GetTempPath(), "NUMERA-data")
                    : Path.Combine(userProfile, ".numera");
            }

            return Path.Combine(localAppData, AppFolderName);
        }
    }

    public static string LogsDirectory => Path.Combine(DataDirectory, "logs");

    public static string CrashLogPath => Path.Combine(LogsDirectory, "crash.log");
}
