namespace CustomerFields.Domain.Exceptions;

/// <summary>
/// A field definition breaks a rule: for example a dropdown without options, two options with the same
/// label, or deactivating the last active option of a dropdown.
/// </summary>
public sealed class InvalidFieldDefinitionException : DomainException
{
    public InvalidFieldDefinitionException(string message)
        : base(message)
    {
    }
}
