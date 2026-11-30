using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Models;
using EquipmentBorrowing.Domain;

namespace EquipmentBorrowing.Infrastructure.Repositories;

// These in-memory repositories are no longer used by the desktop app (it now
// uses the Ef* repositories). They are kept because the Tests demo project
// still runs against them, and because they show that the same interfaces can
// be satisfied by a completely different storage mechanism.

public class InMemoryStudentRepository : IStudentRepository
{
    private readonly Dictionary<int, Student> _students;

    public InMemoryStudentRepository(Dictionary<int, Student>? students = null)
    {
        _students = students ?? new Dictionary<int, Student>();
    }

    public Task<Student?> GetByIdAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        _students.TryGetValue(studentId, out var student);
        return Task.FromResult(student);
    }

    public Task<IReadOnlyList<Student>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Student> students = _students.Values
            .OrderBy(s => s.Name)
            .ToList();

        return Task.FromResult(students);
    }

    public Task<bool> IdentifierExistsAsync(
        string normalizedStudentNumber,
        int? exceptStudentId = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_students.Values.Any(s =>
            s.StudentNumberNormalized == normalizedStudentNumber &&
            (!exceptStudentId.HasValue || s.Id != exceptStudentId.Value)));

    public Task AddAsync(Student student, CancellationToken cancellationToken = default)
    {
        student.Id = _students.Count == 0 ? 1 : _students.Keys.Max() + 1;
        _students.Add(student.Id, student);
        return Task.CompletedTask;
    }

    public Task SaveAsync(Student student, CancellationToken cancellationToken = default)
    {
        _students[student.Id] = student;
        return Task.CompletedTask;
    }

    public Task SaveEligibilityAsync(int studentId, bool isAllowedToBorrow,
        CancellationToken cancellationToken = default)
    {
        _students[studentId].IsAllowedToBorrow = isAllowedToBorrow;
        return Task.CompletedTask;
    }
}

public class InMemoryEquipmentRepository : IEquipmentRepository
{
    private readonly Dictionary<int, Equipment> _equipment;

    public InMemoryEquipmentRepository(
        Dictionary<int, Equipment>? equipment = null)
    {
        _equipment = equipment ?? new Dictionary<int, Equipment>();
    }

    public Task<IReadOnlyList<Equipment>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Equipment> equipment = _equipment.Values.ToList();
        return Task.FromResult(equipment);
    }

    public Task<IReadOnlyList<Equipment>> GetAvailableAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Equipment> equipment = _equipment.Values
            .Where(e => e.IsAvailable)
            .ToList();

        return Task.FromResult(equipment);
    }

    public Task<Equipment?> GetByIdAsync(
        int equipmentId,
        CancellationToken cancellationToken = default)
    {
        _equipment.TryGetValue(equipmentId, out var item);
        return Task.FromResult(item);
    }

    public Task SaveAsync(
        Equipment equipment,
        CancellationToken cancellationToken = default)
    {
        _equipment[equipment.Id] = equipment;
        return Task.CompletedTask;
    }

    public Task<bool> IdentifierExistsAsync(
        string normalizedEquipmentNumber,
        int? exceptEquipmentId = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_equipment.Values.Any(e =>
            e.EquipmentNumberNormalized == normalizedEquipmentNumber &&
            (!exceptEquipmentId.HasValue || e.Id != exceptEquipmentId.Value)));

    public Task AddAsync(Equipment equipment, CancellationToken cancellationToken = default)
    {
        equipment.Id = _equipment.Count == 0 ? 1 : _equipment.Keys.Max() + 1;
        _equipment.Add(equipment.Id, equipment);
        return Task.CompletedTask;
    }
}

public class InMemoryBorrowingRepository : IBorrowingRepository
{
    private readonly Dictionary<int, Borrowing> _borrowings = new();
    private int _nextId = 1;
    private readonly IEquipmentRepository? _equipmentRepository;

    public InMemoryBorrowingRepository(IEquipmentRepository? equipmentRepository = null)
    {
        _equipmentRepository = equipmentRepository;
    }

    public Task AddAsync(
        Borrowing borrowing,
        CancellationToken cancellationToken = default)
    {
        borrowing.Id = _nextId++;
        _borrowings[borrowing.Id] = borrowing;
        return Task.CompletedTask;
    }

    public Task<int> CountActiveForStudentAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        var count = _borrowings.Values.Count(
            b => b.StudentId == studentId &&
                 b.Status == BorrowingStatus.Active);

        return Task.FromResult(count);
    }

    public Task<Borrowing?> GetByIdAsync(
        int borrowingId,
        CancellationToken cancellationToken = default)
    {
        _borrowings.TryGetValue(borrowingId, out var borrowing);
        return Task.FromResult(borrowing);
    }

    public Task<IReadOnlyList<Borrowing>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Borrowing> borrowings = _borrowings.Values.ToList();
        return Task.FromResult(borrowings);
    }

    public Task SaveAsync(
        Borrowing borrowing,
        CancellationToken cancellationToken = default)
    {
        _borrowings[borrowing.Id] = borrowing;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ActiveBorrowingDetails>> GetActiveWithDetailsAsync(
        CancellationToken cancellationToken = default)
    {
        // This repository only knows about borrowings, not about students or
        // equipment, so it can only show ids. The EF repository does a real join.
        IReadOnlyList<ActiveBorrowingDetails> details = _borrowings.Values
            .Where(b => b.Status == BorrowingStatus.Active)
            .Select(b => new ActiveBorrowingDetails(
                b.Id,
                $"Student #{b.StudentId}",
                $"Equipment #{b.EquipmentId}",
                b.BorrowedOn,
                b.ExpectedReturnOn))
            .ToList();

        return Task.FromResult(details);
    }

    public Task<IReadOnlyList<BorrowingHistoryRecord>> GetHistoryAsync(int? studentId = null,
        int? equipmentId = null, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<BorrowingHistoryRecord> rows = _borrowings.Values
            .Where(b => (!studentId.HasValue || b.StudentId == studentId) && (!equipmentId.HasValue || b.EquipmentId == equipmentId))
            .Select(b => new BorrowingHistoryRecord(b.Id, b.StudentId, $"Student #{b.StudentId}", b.EquipmentId,
                $"Equipment #{b.EquipmentId}", b.BorrowedOn, b.ExpectedReturnOn, b.ReturnedOn, b.Status)).ToList();
        return Task.FromResult(rows);
    }

    public async Task<IReadOnlyList<BorrowingHistoryRecord>> SearchAsync(string? text,
        BorrowingStatusFilter status, BorrowingSortField sortField, bool descending,
        CancellationToken cancellationToken = default)
    {
        var rows = (await GetHistoryAsync(cancellationToken: cancellationToken)).AsEnumerable();
        if (status == BorrowingStatusFilter.Active) rows = rows.Where(r => r.Status == BorrowingStatus.Active);
        if (status == BorrowingStatusFilter.Returned) rows = rows.Where(r => r.Status == BorrowingStatus.Returned);
        var ordered = sortField == BorrowingSortField.CheckoutDate ? rows.OrderBy(r => r.BorrowedOn).ThenBy(r => r.BorrowingId) : rows.OrderBy(r => r.ExpectedReturnOn).ThenBy(r => r.BorrowingId);
        return (descending ? ordered.Reverse() : ordered).ToList();
    }

    public async Task<IReadOnlyList<Borrowing>> CheckoutAtomicallyAsync(int studentId,
        IReadOnlyList<int> equipmentIds, DateTime dueDate, CancellationToken cancellationToken = default)
    {
        if (_equipmentRepository is null)
            throw new InvalidOperationException("The in-memory borrowing repository needs an equipment repository.");
        var records = new List<Borrowing>();
        foreach (var id in equipmentIds)
        {
            var item = await _equipmentRepository.GetByIdAsync(id, cancellationToken);
            if (item is null) throw new EquipmentBorrowing.Application.Errors.EquipmentNotFoundError($"Equipment {id} does not exist.");
            if (!item.IsAvailable) throw new EquipmentBorrowing.Application.Errors.EquipmentNotAvailableError($"Equipment {id} is not available.");
            records.Add(new Borrowing { Id = _nextId++, StudentId = studentId, EquipmentId = id, BorrowedOn = DateTime.Today, ExpectedReturnOn = dueDate.Date });
        }
        foreach (var id in equipmentIds)
        {
            var item = await _equipmentRepository.GetByIdAsync(id, cancellationToken);
            item!.IsAvailable = false;
            await _equipmentRepository.SaveAsync(item, cancellationToken);
        }
        foreach (var row in records) _borrowings[row.Id] = row;
        return records;
    }

    public async Task<Borrowing> ReturnAtomicallyAsync(int borrowingId, DateTime returnedOn, CancellationToken cancellationToken = default)
    {
        if (!_borrowings.TryGetValue(borrowingId, out var row)) throw new EquipmentBorrowing.Application.Errors.BorrowingNotFoundError($"Borrowing {borrowingId} does not exist.");
        if (row.Status != BorrowingStatus.Active) throw new EquipmentBorrowing.Application.Errors.BorrowingAlreadyReturnedError("This borrowing was already returned.");
        if (_equipmentRepository is null) throw new InvalidOperationException("The in-memory borrowing repository needs an equipment repository.");
        var item = await _equipmentRepository.GetByIdAsync(row.EquipmentId, cancellationToken)
            ?? throw new EquipmentBorrowing.Application.Errors.EquipmentNotFoundError($"Equipment {row.EquipmentId} does not exist.");
        row.MarkReturned(returnedOn.Date);
        item.IsAvailable = true;
        await _equipmentRepository.SaveAsync(item, cancellationToken);
        return row;
    }
}