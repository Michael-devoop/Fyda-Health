namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Module-local error types (the module shares NOTHING with the Pharmacy module, so it
/// carries its own copy). v1 API status-code matrix: 400 shape, 403 not-authorized, 404
/// missing, 409 state conflict — mapped to HTTP by the middleware in Program.cs.
/// </summary>
public abstract class AppException(string message) : Exception(message);

public sealed class NotFoundException(string what) : AppException($"{what} was not found.");

public sealed class ForbiddenError(string message) : AppException(message);

public sealed class BadRequestError(string message) : AppException(message);

public sealed class ConflictError(string message) : AppException(message);
