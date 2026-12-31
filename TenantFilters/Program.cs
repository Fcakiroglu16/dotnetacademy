using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TenantFilters;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
var options = new DbContextOptionsBuilder<InvoiceDb>().UseSqlite(connection).Options;

await using (var seed = new InvoiceDb(options, tenantId: "acme"))
{
    await seed.Database.EnsureCreatedAsync();
    seed.Invoices.AddRange(
        new Invoice { TenantId = "acme", Number = "ACME-001" },
        new Invoice { TenantId = "acme", Number = "ACME-002", IsDeleted = true },
        new Invoice { TenantId = "globex", Number = "GLOBEX-001" },
        new Invoice { TenantId = "globex", Number = "GLOBEX-002", IsDeleted = true });
    await seed.SaveChangesAsync();
}

await using var db = new InvoiceDb(options, tenantId: "acme");

// Both filters apply: only live acme invoices.
Print("Default query", await db.Invoices.ToListAsync());

// Archive view, the old way: every filter is gone, including the tenant one.
Print("IgnoreQueryFilters()", await db.Invoices.IgnoreQueryFilters().ToListAsync());

// Archive view with named filters: lift only the soft-delete rule.
var archive = db.Invoices.IgnoreQueryFilters([Filters.SoftDelete]);
Print("IgnoreQueryFilters([SoftDelete])", await archive.ToListAsync());

Console.WriteLine();
Console.WriteLine("SQL for the archive view:");
Console.WriteLine(archive.ToQueryString());

static void Print(string title, List<Invoice> invoices)
{
    var rows = invoices.Select(i => $"{i.Number}{(i.IsDeleted ? " (deleted)" : "")}");
    Console.WriteLine($"{title,-34} -> {string.Join(", ", rows)}");
}
