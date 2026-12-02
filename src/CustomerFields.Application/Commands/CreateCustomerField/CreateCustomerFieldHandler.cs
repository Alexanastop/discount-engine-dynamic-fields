using CustomerFields.Application.Exceptions;
using CustomerFields.Application.Interfaces;
using CustomerFields.Application.Queries;
using CustomerFields.Domain.Entities;
using CustomerFields.Domain.Exceptions;

namespace CustomerFields.Application.Commands.CreateCustomerField;

/// <summary>
/// Creates a field. The domain checks the definition; the name must also be unique, which only the
/// database knows, so it is checked here, and again by a unique index for two requests at the same time.
/// </summary>
public sealed class CreateCustomerFieldHandler
{
    private readonly ICustomerFieldRepository _fields;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCustomerFieldHandler(ICustomerFieldRepository fields, IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(unitOfWork);

        _fields = fields;
        _unitOfWork = unitOfWork;
    }

    /// <returns>The new field.</returns>
    /// <exception cref="InvalidFieldDefinitionException">The definition breaks a rule (422).</exception>
    /// <exception cref="ConflictException">A field with the same name exists (409).</exception>
    public async Task<CustomerFieldDto> HandleAsync(CreateCustomerFieldCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // The domain first: it validates and trims the name, and the check below needs the trimmed one
        var field = CustomerField.Create(command.Name, command.Type, command.OptionLabels);

        if (await _fields.NameExistsAsync(field.Name, cancellationToken).ConfigureAwait(false))
        {
            throw new ConflictException($"A field named '{field.Name}' already exists.");
        }

        _fields.Add(field);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return CustomerFieldDto.From(field);
    }
}
