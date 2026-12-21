using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Repository;

namespace Ocelot.UnitTests.Configuration.Repository;

public sealed class ServiceCollectionExtensionsTests : UnitTest
{
    [Fact]
    public void AddOcelotFileConfigurationRepository_RegistersCustomRepository()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Mock.Of<IFileConfigurationRepository>());

        var result = services.AddOcelotFileConfigurationRepository<FakeFileConfigurationRepository>();

        Assert.Same(services, result);
        var providers = services.Where(descriptor =>
            descriptor.ServiceType == typeof(IFileConfigurationRepository)).ToList();
        Assert.Single(providers);

        using var provider = services.BuildServiceProvider();
        Assert.IsType<FakeFileConfigurationRepository>(
            provider.GetRequiredService<IFileConfigurationRepository>());
    }

    [Fact]
    public void AddOcelotFileConfigurationRepository_WithParameters_UsesActivatorUtilities()
    {
        var services = new ServiceCollection();
        services.AddSingleton<RepositoryDependency>();
        services.AddSingleton(Mock.Of<IFileConfigurationRepository>());

        var result = services.AddOcelotFileConfigurationRepository<ParameterizedFileConfigurationRepository>(
            "custom-repository");

        Assert.Same(services, result);
        var providers = services.Where(descriptor =>
            descriptor.ServiceType == typeof(IFileConfigurationRepository)).ToList();
        Assert.Single(providers);

        using var provider = services.BuildServiceProvider();
        var repository = Assert.IsType<ParameterizedFileConfigurationRepository>(
            provider.GetRequiredService<IFileConfigurationRepository>());
        Assert.Equal("custom-repository", repository.Name);
        Assert.NotNull(repository.Dependency);
    }

    private sealed class RepositoryDependency
    {
    }

    private sealed class FakeFileConfigurationRepository : IFileConfigurationRepository
    {
        public FileConfiguration Get() => new();
        public Task<FileConfiguration> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new FileConfiguration());
        public void Set(FileConfiguration configuration) { }
        public Task SetAsync(FileConfiguration configuration, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class ParameterizedFileConfigurationRepository(
        string name,
        RepositoryDependency dependency) : IFileConfigurationRepository
    {
        public string Name { get; } = name;
        public RepositoryDependency Dependency { get; } = dependency;

        public FileConfiguration Get() => new();
        public Task<FileConfiguration> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new FileConfiguration());
        public void Set(FileConfiguration configuration) { }
        public Task SetAsync(FileConfiguration configuration, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
