using VitaLink.Platform.API.IAM.Domain.Model.Aggregates;
using VitaLink.Platform.API.IAM.Infrastructure.Pipeline.Middleware.Components;

namespace VitaLink.Platform.API.IAM.Infrastructure.Pipeline.Middleware.Extensions;

/// <summary>
///     Reads the signed-in user that <see cref="RequestAuthorizationMiddleware" /> left in the request.
/// </summary>
public static class HttpContextUserExtensions
{
    /// <summary>
    ///     Gets the signed-in user, or <c>null</c> when the request has no valid token.
    ///     Inside an endpoint with <c>[Authorize]</c> it is never <c>null</c>.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    public static User? GetSignedInUser(this HttpContext context)
    {
        return context.Items[RequestAuthorizationMiddleware.UserKey] as User;
    }
}
