using CommunityToolkit.Mvvm.ComponentModel;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.App.ViewModels;

public sealed partial class TeamsBackgroundItemViewModel : ObservableObject
{
    public TeamsBackgroundItemViewModel(TeamsBackground model)
    {
        Model = model;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName), nameof(FileName))]
    public partial TeamsBackground Model { get; set; }

    [ObservableProperty]
    public partial string? ThumbnailPath { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BadgeText), nameof(IsReplaced))]
    public partial BackgroundState State { get; set; }

    [ObservableProperty]
    public partial string? AppliedSourceName { get; set; }

    public string DisplayName => Model.DisplayName;

    public string FileName => Model.FileName;

    public bool IsReplaced => State == BackgroundState.Replaced;

    public string BadgeText => State switch
    {
        BackgroundState.Replaced => "Replaced",
        BackgroundState.ChangedExternally => "Updated by Teams",
        _ => "Original"
    };
}
