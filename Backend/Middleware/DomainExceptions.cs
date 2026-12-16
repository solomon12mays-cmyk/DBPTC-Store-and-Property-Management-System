namespace DbptcSpms.Api.Exceptions;

public sealed class ResourceNotFoundException : Exception
{
    public ResourceNotFoundException(string message) : base(message) { }

    public ResourceNotFoundException(string resourceName, object identifier)
        : base($"{resourceName} not found with identifier: {identifier}") { }
}

public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}

public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

public sealed class UnauthorizedActionException : Exception
{
    public UnauthorizedActionException(string message) : base(message) { }
}

public sealed class AuthenticationFailedException : Exception
{
    public AuthenticationFailedException(string message) : base(message) { }
}

public sealed class SystemLockedException : Exception
{
    public SystemLockedException(string message) : base(message) { }
}
