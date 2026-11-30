using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Application.Errors;
using EquipmentBorrowing.Application.Models;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Domain;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class BorrowingsViewModel : ViewModelBase
{
    private readonly BorrowingQueryService _queryService;
    private readonly ReturnEquipmentService _returnService;

    public ObservableCollection<ActiveBorrowingDetails> Borrowings { get; } = new();
    public ObservableCollection<BorrowingHistoryRecord> History { get; } = new();
    public IReadOnlyList<string> StatusOptions { get; } = new[] { "All", "Active", "Returned" };
    public IReadOnlyList<string> SortOptions { get; } = new[] { "Expected return date", "Checkout date" };
    public ObservableCollection<Student> Students { get; } = new();
    public ObservableCollection<Equipment> EquipmentItems { get; } = new();

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _statusChoice = "All";
    [ObservableProperty] private string _sortChoice = "Expected return date";
    [ObservableProperty] private bool _descending = true;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private Student? _selectedHistoryStudent;
    [ObservableProperty] private Equipment? _selectedHistoryEquipment;
    [ObservableProperty] private ActiveBorrowingDetails? _selectedBorrowing;

    // True while waiting for staff to confirm or cancel a return.
    [ObservableProperty] private bool _isConfirmingReturn;
    private ActiveBorrowingDetails? _pendingReturn;

    // True when a successful load found no active borrowings (not an error).
    [ObservableProperty] private bool _showActiveEmpty;

    // True when a successful search/history load found no rows (not an error).
    [ObservableProperty] private bool _showHistoryEmpty;

    [ObservableProperty] private string _message = string.Empty;

    // Lets the view color the message red on failure, neutral on info/success.
    [ObservableProperty] private bool _isError;

    public BorrowingsViewModel(
        BorrowingQueryService queryService,
        ReturnEquipmentService returnService)
    {
        _queryService = queryService;
        _returnService = returnService;
    }

    // History is for one student OR one item, so choosing one clears the other.
    partial void OnSelectedHistoryStudentChanged(Student? value)
    {
        if (value is not null) SelectedHistoryEquipment = null;
    }

    partial void OnSelectedHistoryEquipmentChanged(Equipment? value)
    {
        if (value is not null) SelectedHistoryStudent = null;
    }

    // Selecting something else cancels a return that was waiting for confirmation.
    partial void OnSelectedBorrowingChanged(ActiveBorrowingDetails? value)
    {
        if (!IsConfirmingReturn || value?.BorrowingId == _pendingReturn?.BorrowingId) return;
        EndReturnConfirmation();
        Message = string.Empty;
        IsError = false;
    }

    private void EndReturnConfirmation()
    {
        _pendingReturn = null;
        IsConfirmingReturn = false;
    }

    /// <summary>Loads the page. Never throws: failures become an error message.</summary>
    public async Task LoadBorrowingsAsync()
    {
        EndReturnConfirmation();
        IsLoading = true;
        try
        {
            await LoadDataAsync(showSummary: true);
        }
        catch (Exception ex)
        {
            ClearActive();
            ClearHistory();
            Message = ErrorMessages.ForStaff(ex,
                "Could not load borrowings. Check that PostgreSQL is running, then try again.");
            IsError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    // Reloads the pickers, the active list and the search results.
    // Throws on failure; the callers decide what the user sees.
    private async Task LoadDataAsync(bool showSummary)
    {
        await LoadPickersAsync();
        var active = await _queryService.GetActiveAsync();

        Borrowings.Clear();
        foreach (var borrowing in active) Borrowings.Add(borrowing);
        ShowActiveEmpty = Borrowings.Count == 0;

        await RunSearchAsync(showSummary);
    }

    private async Task LoadPickersAsync()
    {
        var studentId = SelectedHistoryStudent?.Id;
        var equipmentId = SelectedHistoryEquipment?.Id;

        var students = await _queryService.GetStudentsAsync();
        var equipment = await _queryService.GetEquipmentAsync();

        Students.Clear();
        foreach (var student in students) Students.Add(student);
        EquipmentItems.Clear();
        foreach (var item in equipment) EquipmentItems.Add(item);

        // Keep the user's picker choice across reloads, if it still exists.
        SelectedHistoryStudent = Students.FirstOrDefault(x => x.Id == studentId);
        SelectedHistoryEquipment = EquipmentItems.FirstOrDefault(x => x.Id == equipmentId);
    }

    // Used after a failed load: old rows must not look like the new result,
    // and an error must not look like "no records".
    private void ClearActive()
    {
        Borrowings.Clear();
        ShowActiveEmpty = false;
    }

    private void ClearHistory()
    {
        History.Clear();
        ShowHistoryEmpty = false;
    }

    private async Task RunSearchAsync(bool showSummary)
    {
        var status = Enum.Parse<BorrowingStatusFilter>(StatusChoice, true);
        var sort = SortChoice.StartsWith("Checkout", StringComparison.OrdinalIgnoreCase)
            ? BorrowingSortField.CheckoutDate
            : BorrowingSortField.ExpectedReturnDate;

        var rows = await _queryService.SearchAsync(SearchText, status, sort, Descending);
        ShowRows(rows);

        if (showSummary)
        {
            Message = rows.Count == 0
                ? "No borrowing records match this search."
                : $"Showing {rows.Count} borrowing record(s).";
            IsError = false;
        }
    }

    private void ShowRows(IReadOnlyList<BorrowingHistoryRecord> rows)
    {
        History.Clear();
        foreach (var row in rows) History.Add(row);
        ShowHistoryEmpty = rows.Count == 0;
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (IsLoading) return;
        IsLoading = true;
        try
        {
            await RunSearchAsync(showSummary: true);
        }
        catch (Exception ex)
        {
            ClearHistory();
            Message = ErrorMessages.ForStaff(ex,
                "Could not load borrowing records. Check the database connection and try again.");
            IsError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ClearSearchAsync()
    {
        SearchText = string.Empty;
        StatusChoice = "All";
        SortChoice = "Expected return date";
        Descending = true;
        SelectedHistoryStudent = null;
        SelectedHistoryEquipment = null;
        await SearchAsync();
    }

    [RelayCommand]
    private async Task LoadSelectedHistoryAsync()
    {
        if (IsLoading) return;

        if (SelectedHistoryStudent is null && SelectedHistoryEquipment is null)
        {
            Message = "Choose a student or an equipment item first.";
            IsError = true;
            return;
        }

        IsLoading = true;
        try
        {
            var rows = await _queryService.GetHistoryAsync(
                SelectedHistoryStudent?.Id, SelectedHistoryEquipment?.Id);
            ShowRows(rows);
            Message = rows.Count == 0
                ? "No history was found for these filters."
                : $"Showing {rows.Count} history record(s).";
            IsError = false;
        }
        catch (Exception ex) when (ex is StudentNotFoundError or EquipmentNotFoundError)
        {
            ClearHistory();

            // Reload the pickers so the missing record disappears from them.
            try { await LoadPickersAsync(); }
            catch (Exception refreshEx) { Debug.WriteLine(refreshEx); }

            Message = ex.Message;
            IsError = true;
        }
        catch (Exception ex)
        {
            ClearHistory();
            Message = ErrorMessages.ForStaff(ex,
                "Could not load history. Check the database connection and try again.");
            IsError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    // Step 1 of a return: ask staff to confirm. Nothing is saved yet.
    [RelayCommand]
    private void ReturnSelectedBorrowing()
    {
        if (IsLoading) return;

        if (SelectedBorrowing is null)
        {
            Message = "Please select a borrowing to return.";
            IsError = true;
            return;
        }

        _pendingReturn = SelectedBorrowing;
        IsConfirmingReturn = true;
        Message = $"Return {_pendingReturn.EquipmentName} borrowed by {_pendingReturn.StudentName} " +
                  $"(borrowing #{_pendingReturn.BorrowingId})? Press Confirm Return or Cancel.";
        IsError = false;
    }

    [RelayCommand]
    private void CancelReturn()
    {
        EndReturnConfirmation();
        Message = "Return cancelled. Nothing was changed.";
        IsError = false;
    }

    // Step 2: staff confirmed, so save the return.
    [RelayCommand]
    private async Task ConfirmReturnAsync()
    {
        if (IsLoading || _pendingReturn is null) return;

        var target = _pendingReturn;
        EndReturnConfirmation();
        IsLoading = true;
        try
        {
            await _returnService.ReturnAsync(target.BorrowingId);
            SelectedBorrowing = null;

            try
            {
                // Refresh the lists WITHOUT overwriting the message, then show success.
                await LoadDataAsync(showSummary: false);
                Message = $"Returned {target.EquipmentName} (borrowing #{target.BorrowingId}).";
                IsError = false;
            }
            catch (Exception refreshEx)
            {
                Debug.WriteLine(refreshEx);
                Message = "The item was returned, but the lists could not be refreshed. Press Search to reload.";
                IsError = true;
            }
        }
        catch (Exception ex)
        {
            var message = ErrorMessages.ForStaff(ex,
                "The return could not be completed. Check the database connection, refresh, and try again.");

            // Refresh so a stale or already-returned selection disappears (BR-18).
            try { await LoadDataAsync(showSummary: false); }
            catch (Exception refreshEx) { Debug.WriteLine(refreshEx); }

            Message = message;
            IsError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }
}