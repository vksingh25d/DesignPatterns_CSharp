using DesignPatterns.Distributed.CacheAside;
using DesignPatterns.Distributed.IdempotentConsumer;
using DesignPatterns.Distributed.PublishSubscribe;
using DesignPatterns.Distributed.SagaOrchestration;
using DesignPatterns.Distributed.TransactionalOutbox;
using Choreo = DesignPatterns.Distributed.SagaChoreography;

namespace DesignPatterns.Tests;

public class DistributedTests
{
    [Fact]
    public async Task Orchestrated_saga_compensates_completed_steps_in_reverse_order()
    {
        var inventory = new InventoryService();
        var payments = new PaymentService(1_000m);
        var saga = new SagaOrchestrator<OrderContext>(
        [
            new ReserveInventoryStep(inventory),
            new ChargePaymentStep(payments),
            new ScheduleShippingStep(new ShippingService(available: false)),
        ]);

        var result = await saga.RunAsync(new OrderContext("o-1", "WIDGET", 4, 100m));

        Assert.False(result.Succeeded);
        Assert.Equal(["↺ compensated Charge payment", "↺ compensated Reserve inventory"], result.Log.Where(l => l.StartsWith('↺')));
        Assert.Equal(10, inventory.Stock["WIDGET"]);
        Assert.Equal(0m, payments.Charged);
    }

    [Fact]
    public async Task Orchestrated_saga_succeeds_when_every_step_succeeds()
    {
        var inventory = new InventoryService();
        var context = new OrderContext("o-2", "WIDGET", 4, 100m);
        var saga = new SagaOrchestrator<OrderContext>(
        [
            new ReserveInventoryStep(inventory),
            new ChargePaymentStep(new PaymentService(1_000m)),
            new ScheduleShippingStep(new ShippingService()),
        ]);

        var result = await saga.RunAsync(context);

        Assert.True(result.Succeeded);
        Assert.Equal(6, inventory.Stock["WIDGET"]);
        Assert.Equal("SHP-o-2", context.ShipmentId);
    }

    [Fact]
    public void Choreographed_saga_releases_stock_when_payment_fails()
    {
        var bus = new Choreo.EventBus();
        var orders = new Choreo.OrderService(bus);
        var inventory = new Choreo.InventoryService(bus);
        _ = new Choreo.PaymentService(bus, creditLimit: 100m);

        orders.PlaceOrder("o-1", "WIDGET", 2, 500m);

        Assert.StartsWith("Cancelled", orders.Status["o-1"]);
        Assert.Equal(5, inventory.Stock["WIDGET"]);
        Assert.Equal(["OrderPlaced", "InventoryReserved", "PaymentFailed"], bus.Trace);
    }

    [Fact]
    public async Task Pub_sub_delivers_only_to_current_topic_subscribers()
    {
        var broker = new MessageBroker();
        var received = new List<string>();
        var subscription = broker.Subscribe("a", m => { received.Add(m.Payload); return Task.CompletedTask; });

        Assert.Equal(1, await broker.PublishAsync("a", "one"));
        Assert.Equal(0, await broker.PublishAsync("b", "ignored"));
        subscription.Dispose();
        Assert.Equal(0, await broker.PublishAsync("a", "two"));
        Assert.Equal(["one"], received);
    }

    [Fact]
    public async Task Outbox_rows_are_published_once_broker_recovers()
    {
        var db = new OrdersDatabase();
        var broker = new FlakyBrokerPublisher(failFirst: 1);
        new OrderPlacementService(db).PlaceOrder("widget");
        var relay = new OutboxRelay(db, broker);

        Assert.Equal(0, await relay.ProcessPendingAsync());
        Assert.Equal(1, await relay.ProcessPendingAsync());
        Assert.Equal(0, await relay.ProcessPendingAsync());
        Assert.Single(broker.Delivered);
        Assert.Equal(2, db.Outbox[0].Attempts);
    }

    [Fact]
    public void Outbox_transaction_rolls_back_order_and_message_together()
    {
        var db = new OrdersDatabase();

        Assert.Throws<InvalidOperationException>(() => db.InTransaction(tx =>
        {
            tx.Orders[Guid.NewGuid()] = "x";
            tx.Outbox.Add(new OutboxMessage(Guid.NewGuid(), "OrderPlaced", "{}", DateTimeOffset.UtcNow));
            throw new InvalidOperationException();
        }));

        Assert.Empty(db.Orders);
        Assert.Empty(db.Outbox);
    }

    [Fact]
    public async Task Idempotent_consumer_processes_duplicates_once_and_allows_retry_after_failure()
    {
        var handled = 0;
        var failNext = true;
        var consumer = new IdempotentConsumer<PaymentRequested>(
            m => m.MessageId,
            _ =>
            {
                if (failNext)
                {
                    failNext = false;
                    throw new TimeoutException();
                }

                handled++;
                return Task.CompletedTask;
            },
            new InMemoryProcessedMessageStore());
        var message = new PaymentRequested(Guid.NewGuid(), "acc", 10m);

        await Assert.ThrowsAsync<TimeoutException>(() => consumer.ConsumeAsync(message));
        Assert.True(await consumer.ConsumeAsync(message));
        Assert.False(await consumer.ConsumeAsync(message));
        Assert.Equal(1, handled);
        Assert.Equal(1, consumer.Duplicates);
    }

    [Fact]
    public void Cache_aside_reads_through_on_miss_invalidates_on_write_and_expires()
    {
        var clock = new ManualTimeProvider();
        var database = new ProductDatabase();
        var catalog = new ProductCatalog(database, new TtlCache<string, ProductDetails>(TimeSpan.FromMinutes(1), clock));

        catalog.Get("SKU-1");
        catalog.Get("SKU-1");
        Assert.Equal(1, database.Reads);

        catalog.UpdatePrice("SKU-1", 1m);
        Assert.Equal(1m, catalog.Get("SKU-1")!.Price);
        Assert.Equal(3, database.Reads);

        clock.Advance(TimeSpan.FromMinutes(2));
        catalog.Get("SKU-1");
        Assert.Equal(4, database.Reads);
    }
}
