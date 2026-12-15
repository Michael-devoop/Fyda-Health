namespace FaydaHealth.Pharmacy.Services;

/// <summary>
/// SignalR event names published by THIS module only (the Prescription module has its
/// own event constants — no shared file). Names must match what the portal listens for.
/// </summary>
public static class PharmacyEvents
{
    public const string DrugRecalled = "DrugRecalled";
    public const string LowStockAlert = "LowStockAlert";
    public const string StockIssued = "StockIssued";
}
