using DbUp.Engine.Output;

using Npgsql;

namespace Shared.Database;

// EnsureDatabase connects to the maintenance database ("postgres") to create the target one, and DbUp logs that
// maintenance connection string, the same for every *.Database project. Log the target database's instead.
public sealed class TargetDatabaseLog(string connectionString, IUpgradeLog inner) : IUpgradeLog
{
    private const string MasterConnectionString = "Master ConnectionString";

    public void LogTrace(string format, params object[] args) => inner.LogTrace(format, args);

    public void LogDebug(string format, params object[] args)
    {
        if (format.StartsWith(MasterConnectionString, StringComparison.Ordinal))
        {
            inner.LogDebug("Target ConnectionString => {0}", Mask(connectionString));
            return;
        }

        inner.LogDebug(format, args);
    }

    public void LogInformation(string format, params object[] args) => inner.LogInformation(format, args);

    public void LogWarning(string format, params object[] args) => inner.LogWarning(format, args);

    public void LogError(string format, params object[] args) => inner.LogError(format, args);

    public void LogError(Exception ex, string format, params object[] args) => inner.LogError(ex, format, args);

    private static string Mask(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.IsNullOrEmpty(builder.Password))
        {
            builder.Password = "******";
        }

        return builder.ConnectionString;
    }
}
