namespace FaydHealth.Api.Modules.IdentityConsent.Models;

public enum ConsentRequestStatus
{
    PendingFayda,
    Completing,
    AwaitingPatientApproval,
    Approving,
    PendingOtp,
    VerifyingOtp,
    Approved,
    Declined,
    Failed
}
