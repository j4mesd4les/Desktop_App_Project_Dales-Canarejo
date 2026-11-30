using EquipmentBorrowing.Application.Errors;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Models;
using EquipmentBorrowing.Domain;

namespace EquipmentBorrowing.Application.Services;

/// <summary>
/// Read-only queries for the Borrowings page: the active list, search,
/// history, and the student and equipment picker lists.
/// </summary>
public class BorrowingQueryService
{
    private readonly IBorrowingRepository _borrowings;
    private readonly IStudentRepository _students;
    private readonly IEquipmentRepository _equipment;

    public BorrowingQueryService(
        IBorrowingRepository borrowingRepository,
        IStudentRepository studentRepository,
        IEquipmentRepository equipmentRepository)
    {
        _borrowings = borrowingRepository;
        _students = studentRepository;
        _equipment = equipmentRepository;
    }

    public Task<IReadOnlyList<ActiveBorrowingDetails>> GetActiveAsync(
        CancellationToken cancellationToken = default) =>
        _borrowings.GetActiveWithDetailsAsync(cancellationToken);

    public Task<IReadOnlyList<BorrowingHistoryRecord>> SearchAsync(
        string? text, BorrowingStatusFilter status, BorrowingSortField sortField,
        bool descending, CancellationToken cancellationToken = default) =>
        _borrowings.SearchAsync(text, status, sortField, descending, cancellationToken);

    /// <summary>
    /// History for the chosen student or item. A record that no longer exists
    /// is reported as an error, so it is not mistaken for an empty history.
    /// </summary>
    public async Task<IReadOnlyList<BorrowingHistoryRecord>> GetHistoryAsync(
        int? studentId = null, int? equipmentId = null,
        CancellationToken cancellationToken = default)
    {
        if (studentId.HasValue &&
            await _students.GetByIdAsync(studentId.Value, cancellationToken) is null)
            throw new StudentNotFoundError("The selected student no longer exists. Choose another one.");

        if (equipmentId.HasValue &&
            await _equipment.GetByIdAsync(equipmentId.Value, cancellationToken) is null)
            throw new EquipmentNotFoundError("The selected equipment no longer exists. Choose another item.");

        return await _borrowings.GetHistoryAsync(studentId, equipmentId, cancellationToken);
    }

    public Task<IReadOnlyList<Student>> GetStudentsAsync(
        CancellationToken cancellationToken = default) =>
        _students.GetAllAsync(cancellationToken);

    public Task<IReadOnlyList<Equipment>> GetEquipmentAsync(
        CancellationToken cancellationToken = default) =>
        _equipment.GetAllAsync(cancellationToken);
}