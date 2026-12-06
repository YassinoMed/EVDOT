using MediaLib.Web.Client.Api;
using Microsoft.AspNetCore.Components.Forms;

namespace MediaLib.Web.Client.Auth;

public static class ApiValidation
{
    public static void Apply(EditContext editContext, ApiException exception)
    {
        ArgumentNullException.ThrowIfNull(editContext);
        ArgumentNullException.ThrowIfNull(exception);

        var messages = new ValidationMessageStore(editContext);
        foreach (var error in exception.Errors)
        {
            messages.Add(editContext.Field(error.Key), error.Value);
        }

        messages.Add(
            editContext.Field(string.Empty),
            exception.Detail ?? exception.Title);
    }
}
