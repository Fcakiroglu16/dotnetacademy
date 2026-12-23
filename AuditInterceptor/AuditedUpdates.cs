using Microsoft.EntityFrameworkCore.Query;

namespace AuditInterceptor;

public static class AuditedUpdates
{
    // ExecuteUpdate never calls SaveChanges, so the bulk update stamps the columns itself.
    public static UpdateSettersBuilder<T> SetAuditFields<T>(
        this UpdateSettersBuilder<T> setters, TimeProvider clock, CurrentUser user)
        where T : class, IAuditable
        => setters
            .SetProperty(e => e.UpdatedAt, clock.GetUtcNow())
            .SetProperty(e => e.UpdatedBy, user.Name);
}
