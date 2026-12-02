using CustomerFields.Application.Interfaces;

namespace CustomerFields.Application.Commands.DeactivateCustomerField;

/// <summary>Deactivates a field. Deactivating it again changes nothing.</summary>
public sealed class DeactivateCustomerFieldHandler
{
    private readonly ICustomerFieldRepository _fields;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivateCustomerFieldHandler(ICustomerFieldRepository fields, IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(unitOfWork);

        _fields = fields;
        _unitOfWork = unitOfWork;
    }

    /// <returns>False if there is no such field.</returns>
    public async Task<bool> HandleAsync(DeactivateCustomerFieldCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var field = await _fields.FindAsync(command.FieldId, cancellationToken).ConfigureAwait(false);
        if (field is null)
        {
            return false;
        }

        field.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
