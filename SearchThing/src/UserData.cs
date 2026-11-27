using MelonLoader.Utils;

namespace SearchThing;

public static class UserData
{
    public static readonly string DirectoryPath = MelonEnvironment.UserDataDirectory + "/searchthing";
    public static readonly string DatabasePath = DirectoryPath + "/crates.db";
    public static readonly string PresetsPath = DirectoryPath + "/presets";
    public static readonly string BnsConfigPath = DirectoryPath + "/bns_configs";

    static UserData()
    {
        if (!Directory.Exists(DirectoryPath))
        {
            Directory.CreateDirectory(DirectoryPath);
        }

        if (!Directory.Exists(PresetsPath))
        {
            Directory.CreateDirectory(PresetsPath);
        }
        
        // We skip creating the bns config path here, because the bns does that with some extra logic themselves.
    }
}