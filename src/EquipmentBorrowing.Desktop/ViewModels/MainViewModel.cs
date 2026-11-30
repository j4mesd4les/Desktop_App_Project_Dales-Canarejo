using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public EquipmentViewModel EquipmentView { get; }

    public BorrowingsViewModel BorrowingsView { get; }

    public StudentManagementViewModel StudentsView { get; }

    public EquipmentManagementViewModel EquipmentManagementView { get; }

    [ObservableProperty]
    private ViewModelBase _currentView;

    // Drives which sidebar button gets the "active" highlighted style.
    public bool IsEquipmentActive => CurrentView == EquipmentView;

    public bool IsBorrowingsActive => CurrentView == BorrowingsView;

    public bool IsStudentsActive => CurrentView == StudentsView;

    public bool IsEquipmentManagementActive => CurrentView == EquipmentManagementView;

    public MainViewModel(
        EquipmentViewModel equipmentViewModel,
        BorrowingsViewModel borrowingsViewModel,
        StudentManagementViewModel studentsViewModel,
        EquipmentManagementViewModel equipmentManagementViewModel)
    {
        EquipmentView = equipmentViewModel;
        BorrowingsView = borrowingsViewModel;
        StudentsView = studentsViewModel;
        EquipmentManagementView = equipmentManagementViewModel;

        _currentView = EquipmentView;
    }

    // Refresh navigation button states whenever the current view changes.
    partial void OnCurrentViewChanged(ViewModelBase value)
    {
        OnPropertyChanged(nameof(IsEquipmentActive));
        OnPropertyChanged(nameof(IsBorrowingsActive));
        OnPropertyChanged(nameof(IsStudentsActive));
        OnPropertyChanged(nameof(IsEquipmentManagementActive));
    }

    [RelayCommand]
    private async Task ShowEquipmentAsync()
    {
        // Show the page first, then reload so newly added students and
        // equipment appear without any extra clicking.
        CurrentView = EquipmentView;
        await EquipmentView.ReloadOnOpenAsync();
    }

    [RelayCommand]
    private async Task ShowBorrowingsAsync()
    {
        // Show the page first so its loading bar is visible, then refresh it.
        CurrentView = BorrowingsView;
        await BorrowingsView.LoadBorrowingsAsync();
    }

    [RelayCommand]
    private async Task ShowStudentsAsync()
    {
        CurrentView = StudentsView;
        await StudentsView.LoadAsync();
    }

    [RelayCommand]
    private async Task ShowEquipmentManagementAsync()
    {
        CurrentView = EquipmentManagementView;
        await EquipmentManagementView.LoadAsync();
    }
}