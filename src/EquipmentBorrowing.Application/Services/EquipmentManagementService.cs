using EquipmentBorrowing.Application.Errors;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System.Text.RegularExpressions;

namespace EquipmentBorrowing.Application.Services;

public class EquipmentManagementService
{
    private const string IdentifierPrefix = "EQ-";

    // Matches identifiers like EQ-001 or EQ-1042. It is applied to the
    // normalized (trimmed, upper-case) identifier, so "eq-007" counts too.
    private static readonly Regex IdentifierPattern =
        new(@"^EQ-(\d+)$", RegexOptions.CultureInvariant);

    private readonly IEquipmentRepository _equipment;

    public EquipmentManagementService(IEquipmentRepository equipment) => _equipment = equipment;

    public Task<IReadOnlyList<Equipment>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _equipment.GetAllAsync(cancellationToken);

    public Task<IReadOnlyList<Equipment>> GetAvailableAsync(CancellationToken cancellationToken = default) =>
        _equipment.GetAvailableAsync(cancellationToken);

    /// <summary>
    /// Suggests the next free identifier: the highest existing EQ-### number
    /// plus one (EQ-001 when there is none). It is only a suggestion; staff can
    /// still type another identifier, and uniqueness is enforced when saving.
    /// Identifiers that do not match the EQ-### pattern are ignored.
    /// </summary>
    public async Task<string> SuggestNextIdentifierAsync(CancellationToken cancellationToken = default)
    {
        var items = await _equipment.GetAllAsync(cancellationToken);

        var highest = 0;
        foreach (var item in items)
        {
            var match = IdentifierPattern.Match(item.EquipmentNumberNormalized);
            if (match.Success
                && int.TryParse(match.Groups[1].Value, out var number)
                && number > highest)
            {
                highest = number;
            }
        }

        return $"{IdentifierPrefix}{highest + 1:D3}";
    }

    public async Task<Equipment> RegisterAsync(
        string equipmentNumber, string name, string type, string? description,
        CancellationToken cancellationToken = default)
    {
        var number = Required(equipmentNumber, "Equipment identifier", 30);
        var cleanName = Required(name, "Equipment name", 100);
        var cleanType = CleanType(type);
        var normalized = StudentManagementService.Normalize(number);
        if (await _equipment.IdentifierExistsAsync(normalized, cancellationToken: cancellationToken))
            throw new DuplicateIdentifierError("That equipment identifier is already registered.");

        var item = new Equipment
        {
            EquipmentNumber = number,
            EquipmentNumberNormalized = normalized,
            Name = cleanName,
            Type = cleanType,
            Description = Optional(description),
            IsAvailable = true
        };
        await _equipment.AddAsync(item, cancellationToken);
        return item;
    }

    public async Task<Equipment> UpdateAsync(
        int equipmentId, string equipmentNumber, string name, string type, string? description,
        CancellationToken cancellationToken = default)
    {
        var item = await _equipment.GetByIdAsync(equipmentId, cancellationToken)
            ?? throw new EquipmentNotFoundError($"Equipment {equipmentId} no longer exists.");
        var number = Required(equipmentNumber, "Equipment identifier", 30);
        var cleanName = Required(name, "Equipment name", 100);
        var cleanType = CleanType(type);
        var normalized = StudentManagementService.Normalize(number);
        if (await _equipment.IdentifierExistsAsync(normalized, equipmentId, cancellationToken))
            throw new DuplicateIdentifierError("That equipment identifier is already registered.");

        item.EquipmentNumber = number;
        item.EquipmentNumberNormalized = normalized;
        item.Name = cleanName;
        item.Type = cleanType;
        item.Description = Optional(description);
        // Availability and borrowing state are intentionally not editable here.
        await _equipment.SaveAsync(item, cancellationToken);
        return item;
    }

    private static string Required(string? value, string label, int maxLength)
    {
        var clean = value?.Trim();
        if (string.IsNullOrWhiteSpace(clean))
            throw new ArgumentException($"{label} is required.");
        if (clean.Length > maxLength)
            throw new ArgumentException($"{label} must be {maxLength} characters or fewer.");
        return clean;
    }

    private static string? Optional(string? value)
    {
        var clean = value?.Trim();
        if (string.IsNullOrEmpty(clean)) return null;
        if (clean.Length > 500)
            throw new ArgumentException("Description must be 500 characters or fewer.");
        return clean;
    }

    private static string CleanType(string? value)
    {
        var clean = value?.Trim();
        if (string.IsNullOrEmpty(clean)) return "General";
        if (clean.Length > 50)
            throw new ArgumentException("Equipment type must be 50 characters or fewer.");
        return clean;
    }
}