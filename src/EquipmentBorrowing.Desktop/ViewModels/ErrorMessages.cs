using EquipmentBorrowing.Application.Errors;
using System;
using System.Diagnostics;

namespace EquipmentBorrowing.Desktop.ViewModels;

/// <summary>
/// Turns exceptions into messages staff can act on. Only our own business-rule
/// errors are shown as written; anything else (EF Core, Npgsql, ...) is logged
/// for the developer and replaced with a generic message so no technical
/// details or connection information reach the screen (BR-18).
/// </summary>
internal static class ErrorMessages
{
    public static string ForStaff(Exception ex, string fallback)
    {
        if (ex is StudentNotFoundError or StudentNotAllowedToBorrowError
            or EquipmentNotFoundError or EquipmentNotAvailableError
            or BorrowingLimitExceededError or BorrowingNotFoundError
            or BorrowingAlreadyReturnedError or DuplicateIdentifierError
            or CommitOutcomeUnknownError or ArgumentException)
        {
            return ex.Message;
        }

        Debug.WriteLine(ex);
        return fallback;
    }
}