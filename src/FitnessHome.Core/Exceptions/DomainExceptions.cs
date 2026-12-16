using FitnessHome.Core.Enums;

namespace FitnessHome.Core.Exceptions;

public class FitnessHomeException : Exception
{
    public FitnessHomeException(string message) : base(message) { }
    public FitnessHomeException(string message, Exception innerException) : base(message, innerException) { }
}

public sealed class EntityNotFoundException : FitnessHomeException
{
    public EntityNotFoundException(string message) : base(message) { }
}

public sealed class DuplicateRegistrationException : FitnessHomeException
{
    public RegistrationConflict Conflict { get; }

    public DuplicateRegistrationException(RegistrationConflict conflict, string message)
        : base(message)
    {
        Conflict = conflict;
    }
}

public sealed class ConcurrencyConflictException : FitnessHomeException
{
    public ConcurrencyConflictException(string message, Exception innerException)
        : base(message, innerException) { }
}

public sealed class DatabaseUnavailableException : FitnessHomeException
{
    public DatabaseUnavailableException(string message, Exception innerException)
        : base(message, innerException) { }
}

public sealed class ValidationException : FitnessHomeException
{
    public ValidationException(string message) : base(message) { }
}
