using Ocelot.Configuration.ChangeTracking;

namespace Ocelot.Configuration.Repository;

public class InMemoryInternalConfigurationRepository : IInternalConfigurationRepository
{
    private static readonly Lock Locker = new();

    private IInternalConfiguration _internalConfiguration;
    private readonly IOcelotConfigurationChangeTokenSource _changeTokenSource;

    public InMemoryInternalConfigurationRepository(IOcelotConfigurationChangeTokenSource changeTokenSource)
    {
        _changeTokenSource = changeTokenSource;
    }

    public IInternalConfiguration Get()
    {
        lock (Locker)
        {
            return _internalConfiguration;
        }
    }

    public string AddOrReplace(IInternalConfiguration internalConfiguration)
    {
        lock (Locker)
        {
            _internalConfiguration = internalConfiguration;
        }

        _changeTokenSource.Activate();
        return string.Empty; 
    }
}
