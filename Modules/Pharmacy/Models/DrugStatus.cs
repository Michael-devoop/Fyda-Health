namespace FaydaHealth.Pharmacy.Models;

/// <summary>Drug catalog lifecycle (FR-608: expired or recalled drugs cannot be dispensed).</summary>
public enum DrugStatus
{
    Active = 0,
    Expired = 1,
    Recalled = 2
}
