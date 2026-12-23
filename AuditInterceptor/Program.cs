using AuditInterceptor;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();

var clock = new StepClock();
var user = new CurrentUser();
var audit = new AuditStampInterceptor(clock, user);

await using (var setup = new InvoicingContext(connection, audit))
{
    await setup.Database.EnsureCreatedAsync();
}

// 1. maria creates the invoice through SaveChanges.
user.Name = "maria";
await using (var db = new InvoicingContext(connection, audit))
{
    db.Invoices.Add(new Invoice { Number = "INV-001" });
    await db.SaveChangesAsync();
}
await Print("1. Add + SaveChanges (maria)");

// 2. luis issues it by changing a tracked entity.
user.Name = "luis";
await using (var db = new InvoicingContext(connection, audit))
{
    var invoice = await db.Invoices.SingleAsync(i => i.Number == "INV-001");
    invoice.Status = InvoiceStatus.Issued;
    await db.SaveChangesAsync();
}
await Print("2. Tracked change + SaveChanges (luis)");

// 3. ana voids it with a bulk update. The interceptor is not called.
user.Name = "ana";
await using (var db = new InvoicingContext(connection, audit))
{
    await db.Invoices
        .Where(i => i.Number == "INV-001")
        .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, InvoiceStatus.Void));
}
await Print("3. ExecuteUpdate (ana)");

// 4. ana repeats the bulk update, this time stamping the audit columns herself.
await using (var db = new InvoicingContext(connection, audit))
{
    await db.Invoices
        .Where(i => i.Number == "INV-001")
        .ExecuteUpdateAsync(s => s
            .SetProperty(i => i.Status, InvoiceStatus.Void)
            .SetAuditFields(clock, user));
}
await Print("4. ExecuteUpdate + SetAuditFields (ana)");

async Task Print(string step)
{
    await using var db = new InvoicingContext(connection, audit);
    var i = await db.Invoices.AsNoTracking().SingleAsync();
    Console.WriteLine(step);
    Console.WriteLine(
        $"   Status={i.Status,-6} Created {i.CreatedAt:HH:mm} by {i.CreatedBy,-5} " +
        $"Updated {i.UpdatedAt:HH:mm} by {i.UpdatedBy}");
}
