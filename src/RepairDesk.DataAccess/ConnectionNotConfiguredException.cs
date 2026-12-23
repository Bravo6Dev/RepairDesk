namespace RepairDesk.DataAccess;

public sealed class ConnectionNotConfiguredException(string message) : InvalidOperationException(message)
{
}
