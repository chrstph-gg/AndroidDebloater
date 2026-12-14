using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AndroidDebloater.ViewModels;

public partial class ConfirmationViewModel : ObservableObject
{
    private readonly TaskCompletionSource<bool> _result = new();

    public ConfirmationViewModel(List<PackageItem> items)
    {
        Items = items;
        foreach (var item in items)
            item.PropertyChanged += (_, _) => SelectedCount = Items.Count(i => i.IsChecked);
        SelectedCount = items.Count(i => i.IsChecked);
    }

    public List<PackageItem> Items { get; }
    public bool HasRisky => Items.Any(i => i.IsRisky);
    public Task<bool> Result => _result.Task;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial int SelectedCount { get; set; }

    public string ButtonText => SelectedCount == 1 ? "Remove 1 package" : $"Remove {SelectedCount} packages";

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm() => _result.TrySetResult(true);

    private bool CanConfirm() => SelectedCount > 0;

    [RelayCommand]
    private void Cancel() => _result.TrySetResult(false);
}
