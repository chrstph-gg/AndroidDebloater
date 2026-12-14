using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndroidDebloater.Components;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AndroidDebloater.ViewModels;

public partial class PackOption(Pack pack, int count) : ObservableObject
{
    public Pack Pack { get; } = pack;
    public string Name => Pack.Name;
    public string Description => Pack.Description;
    public string CountText => $"{count} packages";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

public partial class EasyViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    public EasyViewModel(MainViewModel main)
    {
        _main = main;
        var catalog = main.Catalog;
        Options = catalog.Packs.Where(p => !p.Manufacturer)
            .Select(p => new PackOption(p, catalog.PackagesOf(p).Count()))
            .ToList();
        Options[0].IsSelected = true;
        Manufacturers = catalog.Packs.Where(p => p.Manufacturer).ToList();
        SelectedManufacturer = Manufacturers[0];
    }

    public List<PackOption> Options { get; }
    public List<Pack> Manufacturers { get; }

    [ObservableProperty]
    public partial bool UseManufacturer { get; set; }

    [ObservableProperty]
    public partial Pack SelectedManufacturer { get; set; }

    public void PreselectManufacturer(string manufacturer)
    {
        var match = Manufacturers.FirstOrDefault(m => m.Name.Equals(manufacturer, StringComparison.OrdinalIgnoreCase));
        if (match != null)
            SelectedManufacturer = match;
    }

    [RelayCommand]
    private async Task Start()
    {
        var pack = UseManufacturer ? SelectedManufacturer : Options.First(o => o.IsSelected).Pack;

        HashSet<string> installed, userApps;
        try
        {
            installed = await Adb.GetEnabledPackagesAsync();
            userApps = await Adb.GetUserAppsAsync();
        }
        catch (Exception e)
        {
            _main.AppendLog("Could not read packages: " + e.Message);
            return;
        }

        // Risky packages are left unchecked, the user can still opt in per package.
        var items = _main.Catalog.PackagesOf(pack)
            .Where(installed.Contains)
            .Order()
            .Select(p => _main.CreateItem(p, userApps.Contains(p)))
            .ToList();
        foreach (var item in items)
            item.IsChecked = !item.IsRisky;

        if (items.Count == 0)
        {
            _main.AppendLog($"{pack.Name}: none of these packages are installed on your device.");
            _main.IsLogOpen = true;
            return;
        }

        await _main.ConfirmAndUninstallAsync(items);
    }
}
