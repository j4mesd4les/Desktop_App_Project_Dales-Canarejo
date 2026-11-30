namespace EquipmentBorrowing.Domain;

/// <summary>Business rule values shared by every layer.</summary>
public static class BorrowingRules
{
    /// <summary>The most items one student can have borrowed at the same time.</summary>
    public const int MaxActiveBorrowings = 3;
}