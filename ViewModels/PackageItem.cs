using CommunityToolkit.Mvvm.ComponentModel;

namespace AndroidDebloater.ViewModels;

public partial class PackageItem(string name, string? risk) : ObservableObject
{
    public string Name { get; } = name;
    public string? Risk { get; } = risk;
    public bool IsRisky => Risk != null;

    [ObservableProperty]
    public partial bool IsChecked { get; set; }
}
