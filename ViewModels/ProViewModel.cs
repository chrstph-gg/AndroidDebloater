using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndroidDebloater.Components;
using CommunityToolkit.Mvvm.Input;

namespace AndroidDebloater.ViewModels;

public partial class ProViewModel(MainViewModel main) : PackageListViewModel(main)
{
    protected override async Task<IEnumerable<PackageItem>> FetchAsync()
    {
        var installed = await Adb.GetEnabledPackagesAsync();
        var userApps = await Adb.GetUserAppsAsync();
        return installed.Select(p => Main.CreateItem(p, userApps.Contains(p)));
    }

    [RelayCommand]
    private async Task Remove()
    {
        var items = Selected.Select(i => i.Copy(isChecked: true)).ToList();
        await Main.ConfirmAndUninstallAsync(items);
    }
}
