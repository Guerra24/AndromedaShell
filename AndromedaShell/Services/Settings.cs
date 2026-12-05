using CommunityToolkit.Mvvm.ComponentModel;

namespace AndromedaShell.Services;

public partial class SettingsService : ObservableObject
{
    private readonly SettingsStorageService SettingsStorage;

    public bool ReadRTL
    {
        get => SettingsStorage.GetObjectLocal(false);
        set => SettingsStorage.StoreObjectLocal(value);
    }

    public static readonly int CurrentLocalVersion = 0;
    public int SettingsVersionLocal
    {
        get => SettingsStorage.GetObjectLocal(CurrentLocalVersion);
        set => SettingsStorage.StoreObjectLocal(value);
    }
    public static readonly int CurrentRoamedVersion = 0;
    public int SettingsVersionRoamed
    {
        get => SettingsStorage.GetObjectRoamed(CurrentRoamedVersion);
        set => SettingsStorage.StoreObjectRoamed(value);
    }

    public SettingsService(SettingsStorageService settingsStorage)
    {
        SettingsStorage = settingsStorage;

        UpgradeSettings();
    }

    private void UpgradeSettings()
    {
        int localVersion = SettingsVersionLocal;
        int roamedVersion = SettingsVersionRoamed;
        while (true)
        {
            if (localVersion >= CurrentLocalVersion - 1)
                break;
            switch (localVersion)
            {
                case 0:
                    break;
            }
            localVersion++;
        }
        SettingsVersionLocal = CurrentLocalVersion;
        while (true)
        {
            if (roamedVersion >= CurrentRoamedVersion - 1)
                break;
            switch (roamedVersion)
            {
                case 0:
                    break;
            }
            roamedVersion++;
        }
        SettingsVersionRoamed = CurrentRoamedVersion;
    }
}
