using System.Reflection;

namespace UmbracoHeadlessBFF.SharedModules.Common.Versioning;

public static class AssemblyVersionExtensions
{
    /// <summary>
    /// Version of the running application. Use for anything owned by a single app.
    /// </summary>
    public static string GetAppVersion() => Read(Assembly.GetEntryAssembly());

    /// <summary>
    /// Version of this shared library. Use for caches that several apps access, so they all compute the same key prefix.
    /// </summary>
    public static string GetSharedVersion() => Read(Assembly.GetExecutingAssembly());

    private static string Read(Assembly? assembly)
    {
        var infoVersion = assembly
            ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        var version = infoVersion
            ?? assembly?.GetName()?.Version?.ToString()
            ?? "0.0.1";

        return version;
    }
}
