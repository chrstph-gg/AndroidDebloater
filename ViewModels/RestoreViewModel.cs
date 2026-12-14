using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndroidDebloater.Components;
using CommunityToolkit.Mvvm.Input;

namespace AndroidDebloater.ViewModels;

public partial class RestoreViewModel(MainViewModel main) : PackageListViewModel(main)
{
    private Dictionary<string, bool> _disabled = [];

    protected override async Task<IEnumerable<PackageItem>> FetchAsync()
    {
        _disabled = await Adb.GetRestorablePackagesAsync();
        return _disabled.Select(p => Main.CreateItem(p.Key, isUserApp: false, isDisabled: p.Value));
    }

    [RelayCommand]
    private async Task Restore()
    {
        await Main.RunBatchAsync("Restoring", Selected.Select(i => i.Name).ToList(), p => Adb.RestoreAsync(p, _disabled[p]));
    }
}
