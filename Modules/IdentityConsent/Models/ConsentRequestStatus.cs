namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public enum ConsentRequestStatus
{
    PendingFayda,
    Completing,
    AwaitingPatientApproval,
    Approving,
    Approved,
    Declined,
    Failed
}
