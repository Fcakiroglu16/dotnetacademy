using JasperFx;
using Marten;

namespace MartenUnions;

public static class Store
{
    public static DocumentStore Create(string connectionString, string schema = "unions_demo") =>
        DocumentStore.For(options =>
        {
            options.Connection(connectionString);
            options.DatabaseSchemaName = schema;
            options.AutoCreateSchemaObjects = AutoCreate.All;

            // Registering the union registers each of its cases as an event type.
            options.Events.AddEventType<AccountOpened>();
            options.Events.AddEventType<AccountEvent>();
        });

    public static async Task SeedInvoicesAsync(IDocumentStore store)
    {
        await using var session = store.LightweightSession();
        session.Store(
            new Invoice { Name = "Alpha", Payment = new Card("1234") },
            new Invoice { Name = "Beta", Payment = new Card("9876") },
            new Invoice { Name = "Gamma", Payment = new Cash(75m) },
            new Invoice { Name = "Delta", Payment = new Cash(20m) },
            new Invoice { Name = "Epsilon" }); // default(Payment): no case
        await session.SaveChangesAsync();
    }
}
