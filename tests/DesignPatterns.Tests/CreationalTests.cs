using DesignPatterns.Creational;

namespace DesignPatterns.Tests;

public class CreationalTests
{
    [Fact]
    public async Task Singleton_returns_one_instance_across_threads()
    {
        var ids = await Task.WhenAll(Enumerable.Range(0, 16).Select(_ => Task.Run(() => AppConfiguration.Instance.InstanceId)));

        Assert.Single(ids.Distinct());
    }

    [Fact]
    public void Object_pool_reuses_returned_instances()
    {
        var created = 0;
        var pool = new ObjectPool<List<int>>(() => { created++; return []; }, maxRetained: 2, list => list.Clear());

        var first = pool.Rent();
        first.Add(1);
        pool.Return(first);
        var second = pool.Rent();

        Assert.Same(first, second);
        Assert.Empty(second);
        Assert.Equal(1, created);
    }
}
