using CaptiveDependency;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddScoped<RequestContext>();
services.AddSingleton<AuditLogger>();
services.AddSingleton<CleanupJob>();

// 1) No validation: the container happily builds the captive dependency.
Console.WriteLine("1) Captive dependency (validation off)");
using (ServiceProvider provider = services.BuildServiceProvider(validateScopes: false))
{
    foreach (string user in new[] { "alice", "bob", "carol" })
    {
        using IServiceScope scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RequestContext>();
        context.Users.Add(user);

        var logger = scope.ServiceProvider.GetRequiredService<AuditLogger>();
        Console.WriteLine($"   {user,-5}: scope context {context.Id} | logger {logger.Log(user)}");
    }
}

// 2) Validation on: the mistake fails at startup instead of in production.
Console.WriteLine();
Console.WriteLine("2) ValidateScopes + ValidateOnBuild");
try
{
    services.BuildServiceProvider(new ServiceProviderOptions
    {
        ValidateScopes = true,
        ValidateOnBuild = true
    });
}
catch (AggregateException ex)
{
    Console.WriteLine($"   {ex.InnerExceptions[0].Message}");
}

// 3) The fix: the singleton depends on IServiceScopeFactory, not the scoped service.
Console.WriteLine();
Console.WriteLine("3) IServiceScopeFactory");
services.Remove(services.Single(d => d.ServiceType == typeof(AuditLogger)));
using (ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateScopes = true,
    ValidateOnBuild = true
}))
{
    var job = provider.GetRequiredService<CleanupJob>();
    Console.WriteLine($"   run 1: {job.RunOnce()}");
    Console.WriteLine($"   run 2: {job.RunOnce()}");
}
