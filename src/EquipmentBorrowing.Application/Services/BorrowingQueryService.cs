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

    public Task<IReadOnlyList<BorrowingHistoryRecord>> GetHistoryAsync(
        int? studentId = null, int? equipmentId = null,
        CancellationToken cancellationToken = default) =>
        _borrowings.GetHistoryAsync(studentId, equipmentId, cancellationToken);

    public Task<IReadOnlyList<Student>> GetStudentsAsync(
        CancellationToken cancellationToken = default) =>
        _students.GetAllAsync(cancellationToken);

    public Task<IReadOnlyList<Equipment>> GetEquipmentAsync(
        CancellationToken cancellationToken = default) =>
        _equipment.GetAllAsync(cancellationToken);
}