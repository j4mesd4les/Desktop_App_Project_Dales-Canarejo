using EquipmentBorrowing.Application.Errors;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;

namespace EquipmentBorrowing.Application.Services;

public class ReturnEquipmentService
{
    private readonly IBorrowingRepository _borrowings;
    private readonly IBusinessClock _clock;

    public ReturnEquipmentService(
        IBorrowingRepository borrowingRepository)
        : this(borrowingRepository, new SystemBusinessClock())
    {
    }

    private ReturnEquipmentService(IBorrowingRepository borrowingRepository, IBusinessClock clock)
    {
        _borrowings = borrowingRepository;
        _clock = clock;
    }

    // Kept for the original in-memory Lab 1–3 demonstration constructor.
    public ReturnEquipmentService(IEquipmentRepository equipmentRepository,
        IBorrowingRepository borrowingRepository) : this(borrowingRepository) { }

    public ReturnEquipmentService(IEquipmentRepository equipmentRepository,
        IBorrowingRepository borrowingRepository, IBusinessClock clock) : this(borrowingRepository, clock) { }

    public async Task<Borrowing> ReturnAsync(
        int borrowingId,
        CancellationToken cancellationToken = default)
    {
        return await _borrowings.ReturnAtomicallyAsync(borrowingId, _clock.Today.ToDateTime(TimeOnly.MinValue), cancellationToken);
    }
}
