using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndroidDebloater.Components;
using CommunityToolkit.Mvvm.Input;

namespace AndroidDebloater.ViewModels;

public partial class RestoreViewModel(MainViewModel main) : PackageListViewModel(main)
{
    protected override async Task<IEnumerable<string>> FetchAsync() => await Adb.GetRemovedPackagesAsync();

    [RelayCommand]
    private async Task Restore()
    {
        await Main.RunBatchAsync("Restoring", "Restored", Selected.ToList(), Adb.RestoreAsync);
        await LoadAsync();
    }
}
