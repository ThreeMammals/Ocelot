using Ocelot.Configuration.File;
using Ocelot.Infrastructure.Extensions;

namespace Ocelot.Configuration;

public sealed class AuthenticationOptions
{
    public AuthenticationOptions()
    {
        AllowAnonymous = false;
        AllowedScopes = new();
        AuthenticationProviderKeys = Array.Empty<string>();
        BearerErrorDescription = null;
        BearerRealm = null;
        BearerResourceMetadata = null;
        HideCredentials = false;
        RequireHttps = false;
    }

    public AuthenticationOptions(FileAuthenticationOptions options)
    {
        AllowAnonymous = options.AllowAnonymous ?? false;
        AllowedScopes = options.AllowedScopes ?? new();
        AuthenticationProviderKeys = Merge(options.AuthenticationProviderKey, options.AuthenticationProviderKeys ?? Array.Empty<string>());
        BearerErrorDescription = options.BearerErrorDescription;
        BearerRealm = options.BearerRealm;
        BearerResourceMetadata = options.BearerResourceMetadata;
        HideCredentials = options.HideCredentials ?? false;
        RequireHttps = options.RequireHttps ?? false;
    }

    public AuthenticationOptions(List<string> allowedScopes, string[] authenticationProviderKeys)
    {
        AllowAnonymous = false;
        AllowedScopes = allowedScopes ?? new();
        AuthenticationProviderKeys = authenticationProviderKeys ?? Array.Empty<string>();
        BearerErrorDescription = null;
        BearerRealm = null;
        BearerResourceMetadata = null;
        HideCredentials = false;
        RequireHttps = false;
    }

    private static string[] Merge(string primaryKey, string[] keys)
    {
        if (primaryKey.IsEmpty())
        {
            return keys;
        }

        List<string> merged = new(1 + keys.Length) { primaryKey };
        merged.AddRange(keys);
        return merged.ToArray();
    }

    /// <summary>Allows anonymous authentication for route when global authentication options are used.</summary>
    /// <value><see langword="true"/> if it is allowed; otherwise, <see langword="false"/>.</value>
    public bool AllowAnonymous { get; init; }
    public List<string> AllowedScopes { get; init; }

    /// <summary>Multiple authentication schemes registered in DI services with appropriate authentication providers.</summary>
    /// <remarks>The order in the collection matters: first successful authentication result wins.</remarks>
    /// <value>An array of <see langword="string"/> values of the scheme names.</value>
    public string[] AuthenticationProviderKeys { get; init; }

    /// <summary>Gets the optional description appended to invalid Bearer credentials in the WWW-Authenticate challenge.</summary>
    /// <value>The Bearer challenge error description.</value>
    public string BearerErrorDescription { get; init; }

    /// <summary>Gets the optional realm added to Bearer challenges.</summary>
    /// <value>The Bearer challenge realm.</value>
    public string BearerRealm { get; init; }

    /// <summary>Gets the optional OAuth protected-resource metadata URL added to Bearer challenges.</summary>
    /// <value>The protected-resource metadata URL.</value>
    public string BearerResourceMetadata { get; init; }

    /// <summary>Gets whether credential headers are removed before forwarding the request downstream.</summary>
    /// <remarks>When enabled, Authorization and Proxy-Authorization headers are not forwarded.</remarks>
    /// <value><see langword="true"/> if credentials are hidden; otherwise, <see langword="false"/>.</value>
    public bool HideCredentials { get; init; }

    /// <summary>Gets whether authenticated credential-bearing requests are required to use HTTPS.</summary>
    /// <remarks>Plain HTTP requests carrying Authorization or Proxy-Authorization are rejected with Forbidden.</remarks>
    /// <value><see langword="true"/> if HTTPS is required; otherwise, <see langword="false"/>.</value>
    public bool RequireHttps { get; init; }

    public bool HasScheme => AuthenticationProviderKeys.Any(k => k.IsNotEmpty());
}
