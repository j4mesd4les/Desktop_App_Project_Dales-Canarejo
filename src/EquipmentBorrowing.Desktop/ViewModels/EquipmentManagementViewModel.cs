using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Application.Errors;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Domain;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class EquipmentManagementViewModel(EquipmentManagementService service) : ViewModelBase
{
    public ObservableCollection<Equipment> Equipment { get; } = new();

    [ObservableProperty] private Equipment? _selectedEquipment;
    [ObservableProperty] private string _equipmentNumber = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _type = "General";
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _message = string.Empty;
    [ObservableProperty] private bool _isError;
    [ObservableProperty] private bool _isLoading;

    // Small helper text shown under the identifier box.
    [ObservableProperty] private string _identifierHint = string.Empty;

    partial void OnSelectedEquipmentChanged(Equipment? value)
    {
        EquipmentNumber = value?.EquipmentNumber ?? string.Empty;
        Name = value?.Name ?? string.Empty;
        Type = value?.Type ?? "General";
        Description = value?.Description ?? string.Empty;
        IdentifierHint = value is null
            ? string.Empty
            : "Saved ID. You can edit it, but it must stay unique.";
    }

    public async Task LoadAsync()
    {
        var selectedId = SelectedEquipment?.Id;
        IsLoading = true;
        try
        {
            var records = await service.GetAllAsync();
            Equipment.Clear();
            foreach (var item in records) Equipment.Add(item);
            if (selectedId.HasValue)
                SelectedEquipment = Equipment.FirstOrDefault(e => e.Id == selectedId.Value);

            // Nothing selected and an empty form: start with the next suggested ID.
            if (SelectedEquipment is null && string.IsNullOrWhiteSpace(EquipmentNumber))
                await FillSuggestedIdentifierAsync();

            Message = Equipment.Count == 0 ? "No equipment registered yet." : string.Empty;
            IsError = false;
        }
        catch (Exception)
        {
            Message = "Could not load equipment. Check the database connection and try again.";
            IsError = true;
        }
        finally { IsLoading = false; }
    }

    // Puts the next free EQ-### in the identifier box. It stays editable, and
    // failing to suggest one never blocks registering an item by hand.
    private async Task FillSuggestedIdentifierAsync()
    {
        try
        {
            EquipmentNumber = await service.SuggestNextIdentifierAsync();
            IdentifierHint = "Suggested next ID. You can change it.";
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            EquipmentNumber = string.Empty;
            IdentifierHint = "Could not suggest an ID. Enter one manually.";
        }
    }

    [RelayCommand]
    private async Task NewEquipmentAsync()
    {
        SelectedEquipment = null;
        Name = Description = string.Empty;
        Type = "General";
        await FillSuggestedIdentifierAsync();
        Message = "Enter the item details, then choose Register.";
        IsError = false;
    }

    [RelayCommand]
    private async Task SaveEquipmentAsync()
    {
        var isNew = SelectedEquipment is null;
        IsLoading = true;
        try
        {
            var selectedId = SelectedEquipment?.Id;
            var saved = isNew
                ? await service.RegisterAsync(EquipmentNumber, Name, Type, Description)
                : await service.UpdateAsync(selectedId!.Value, EquipmentNumber, Name, Type, Description);
            await LoadAsync();
            if (IsError)
            {
                Message = isNew
                    ? "Equipment was saved, but the list could not refresh. Reopen this page to confirm the item."
                    : "Equipment changes were saved, but the list could not refresh. Reopen this page to confirm them.";
                IsError = true;
                return;
            }
            SelectedEquipment = Equipment.FirstOrDefault(e => e.Id == saved.Id);
            Message = isNew ? "Equipment registered as available." : "Equipment information updated.";
            IsError = false;
        }
        catch (ArgumentException ex) { Message = ex.Message; IsError = true; }
        catch (DuplicateIdentifierError ex)
        {
            Message = isNew
                ? ex.Message + " Choose New item to get the next free ID."
                : ex.Message;
            IsError = true;
        }
        catch (EquipmentNotFoundError)
        {
            // Stale record: clear the form, reload the list and say why.
            SelectedEquipment = null;
            await LoadAsync();
            Message = IsError
                ? "The selected equipment no longer exists, and the list could not refresh. Reopen this page."
                : "The selected equipment no longer exists. The list was refreshed.";
            IsError = true;
        }
        catch (Exception)
        {
            Message = "Could not save the equipment. Refresh the list before retrying in case the save completed.";
            IsError = true;
        }
        finally { IsLoading = false; }
    }
}