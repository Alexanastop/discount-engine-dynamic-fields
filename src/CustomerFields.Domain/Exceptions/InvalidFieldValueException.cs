namespace CustomerFields.Domain.Exceptions;

/// <summary>
/// A value doesn't fit its field: a text for a dropdown, an option for a textbox, an unknown or inactive
/// option, a text that is too long, or any change to an inactive field.
/// </summary>
public sealed class InvalidFieldValueException : DomainException
{
    public InvalidFieldValueException(string message)
        : base(message)
    {
    }
}
