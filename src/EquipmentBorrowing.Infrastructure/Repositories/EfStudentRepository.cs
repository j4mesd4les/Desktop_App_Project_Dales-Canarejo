using EquipmentBorrowing.Application.Errors;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Repositories;

/// <summary>
/// Database-backed student repository. It implements the same
/// IStudentRepository interface as the in-memory version, so the application
/// services do not know (or care) that PostgreSQL is now behind it.
///
/// Each method creates its own short-lived DbContext from the factory and
/// disposes it when done. A desktop app keeps its ViewModels alive for the
/// whole session, so a single long-lived DbContext would slowly go stale.
/// </summary>
public class EfStudentRepository : IStudentRepository
{
    private readonly IDbContextFactory<EquipmentBorrowingDbContext> _contextFactory;

    public EfStudentRepository(
        IDbContextFactory<EquipmentBorrowingDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Student?> GetByIdAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync(cancellationToken);

        // AsNoTracking: the borrow service only reads the student (name,
        // IsAllowedToBorrow) and never changes it, so EF does not need to
        // watch this object for changes.
        return await context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
    }

    public async Task<IReadOnlyList<Student>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync(cancellationToken);

        // Display-only list for the student dropdown, so no tracking.
        return await context.Students
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IdentifierExistsAsync(
        string normalizedStudentNumber,
        int? exceptStudentId = null,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.Students.AnyAsync(
            s => s.StudentNumberNormalized == normalizedStudentNumber &&
                 (!exceptStudentId.HasValue || s.Id != exceptStudentId.Value),
            cancellationToken);
    }

    public async Task AddAsync(Student student, CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        context.Students.Add(student);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAsync(Student student, CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await context.Students.FirstOrDefaultAsync(
            s => s.Id == student.Id, cancellationToken);
        if (existing is null)
            throw new StudentNotFoundError("The selected student no longer exists.");

        context.Entry(existing).CurrentValues.SetValues(student);

        // This save is for descriptive edits only. The caller's eligibility
        // value may be out of date, so it is never written here (BR-03).
        context.Entry(existing).Property(s => s.IsAllowedToBorrow).IsModified = false;

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveEligibilityAsync(int studentId, bool isAllowedToBorrow,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await context.Students.FirstOrDefaultAsync(
            s => s.Id == studentId, cancellationToken);
        if (existing is null)
            throw new StudentNotFoundError("The selected student no longer exists.");

        existing.IsAllowedToBorrow = isAllowedToBorrow;
        await context.SaveChangesAsync(cancellationToken);
    }
}