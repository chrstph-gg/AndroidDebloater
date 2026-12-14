using CommunityToolkit.Mvvm.ComponentModel;

namespace AndroidDebloater.ViewModels;

public partial class PackageItem(string name, string? risk, bool isUserApp, bool isDisabled = false) : ObservableObject
{
    public string Name { get; } = name;
    public string? Risk { get; } = risk;
    public bool IsRisky => Risk != null;
    public bool IsUserApp { get; } = isUserApp;
    public bool IsDisabled { get; } = isDisabled;

    public string? Note => (Risk, IsUserApp) switch
    {
        (null, false) => null,
        (null, true) => UserAppNote,
        (_, false) => Risk,
        _ => Risk + "\n" + UserAppNote
    };

    public bool HasNote => Note != null;

    private const string UserAppNote = "Removed completely. Reinstall it from the Play Store.";

    [ObservableProperty]
    public partial bool IsChecked { get; set; }

    public PackageItem Copy(bool isChecked) => new(Name, Risk, IsUserApp, IsDisabled) { IsChecked = isChecked };
}
