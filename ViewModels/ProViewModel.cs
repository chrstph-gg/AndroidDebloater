using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndroidDebloater.Components;
using CommunityToolkit.Mvvm.Input;

namespace AndroidDebloater.ViewModels;

public partial class ProViewModel(MainViewModel main) : PackageListViewModel(main)
{
    protected override async Task<IEnumerable<string>> FetchAsync() => await Adb.GetInstalledPackagesAsync();

    [RelayCommand]
    private async Task Remove()
    {
        var items = Selected.Select(p => new PackageItem(p, Main.Catalog.RiskOf(p)) { IsChecked = true }).ToList();
        await Main.ConfirmAndUninstallAsync(items);
        await LoadAsync();
    }
}
