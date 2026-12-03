using CustomerFields.Application.Exceptions;
using CustomerFields.Application.Interfaces;
using CustomerFields.Domain.Entities;
using CustomerFields.Domain.Exceptions;

namespace CustomerFields.Application.Commands.DeactivateFieldOption;

/// <summary>Deactivates one option of a dropdown. Deactivating it again changes nothing.</summary>
/// <remarks>
/// Two requests that deactivate a dropdown's last two active options at the same moment both pass the domain's
/// check, each for a different row; the field's concurrency token makes the second save a conflict (409),
/// so the dropdown keeps an active option.
/// </remarks>
public sealed class DeactivateFieldOptionHandler
{
    private readonly ICustomerFieldRepository _fields;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivateFieldOptionHandler(ICustomerFieldRepository fields, IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(unitOfWork);

        _fields = fields;
        _unitOfWork = unitOfWork;
    }

    /// <returns>False if there is no such field, it isn't a dropdown, or it has no such option.</returns>
    /// <exception cref="InvalidFieldDefinitionException">It is the dropdown's last active option (422).</exception>
    /// <exception cref="ConflictException">Someone else changed the same field at the same time (409).</exception>
    public async Task<bool> HandleAsync(DeactivateFieldOptionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Only a dropdown has options, so for a textbox the option doesn't exist either. Checked here because
        // the domain treats an unknown option as a bug (ArgumentException), and for a request it is a 404.
        var field = await _fields.FindAsync(command.FieldId, cancellationToken).ConfigureAwait(false);
        if (field is not DropdownField dropdown || dropdown.FindOption(command.OptionId) is null)
        {
            return false;
        }

        dropdown.DeactivateOption(command.OptionId);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
