using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AndroidDebloater.ViewModels;

// Shared by ProDebloat and Restore: a searchable, checkable list of packages from the device.
public abstract partial class PackageListViewModel(MainViewModel main) : ObservableObject
{
    protected readonly MainViewModel Main = main;
    private List<PackageItem> _all = [];

    public ObservableCollection<PackageItem> Visible { get; } = [];

    public bool IsLoaded { get; private set; }

    [ObservableProperty]
    public partial string Filter { get; set; } = "";

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial int SelectedCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial int TotalCount { get; set; }

    public bool HasSelection => SelectedCount > 0;
    public bool IsEmpty => IsLoaded && TotalCount == 0;

    protected abstract Task<IEnumerable<string>> FetchAsync();

    protected IEnumerable<string> Selected => _all.Where(i => i.IsChecked).Select(i => i.Name);

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            foreach (var item in _all)
                item.PropertyChanged -= OnItemChanged;

            _all = (await FetchAsync())
                .Order()
                .Select(p => new PackageItem(p, Main.Catalog.RiskOf(p)))
                .ToList();

            foreach (var item in _all)
                item.PropertyChanged += OnItemChanged;

            IsLoaded = true;
            TotalCount = _all.Count;
            SelectedCount = 0;
            ApplyFilter();
        }
        catch (Exception e)
        {
            Main.AppendLog("Could not read packages: " + e.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private Task Reload() => LoadAsync();

    public void Reset()
    {
        IsLoaded = false;
        _all = [];
        Visible.Clear();
        TotalCount = 0;
        SelectedCount = 0;
    }

    partial void OnFilterChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        Visible.Clear();
        foreach (var item in _all.Where(i => i.Name.Contains(Filter.Trim(), StringComparison.OrdinalIgnoreCase)))
            Visible.Add(item);
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PackageItem.IsChecked))
            SelectedCount = _all.Count(i => i.IsChecked);
    }
}
