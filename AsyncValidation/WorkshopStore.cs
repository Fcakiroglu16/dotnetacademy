namespace AsyncValidation;

public sealed record Workshop(string Code, int Capacity, bool IsOpen);

// Stands in for a database. Every method awaits, like a real query would.
public sealed class WorkshopStore
{
    private readonly Dictionary<string, Workshop> _workshops = new()
    {
        ["AOT-101"] = new("AOT-101", Capacity: 10, IsOpen: true),
        ["EF-201"] = new("EF-201", Capacity: 3, IsOpen: true),
        ["OLD-001"] = new("OLD-001", Capacity: 20, IsOpen: false),
    };

    private readonly List<(string Email, string Code, int Seats)> _bookings =
    [
        ("ada@example.com", "AOT-101", 1),
        ("linus@example.com", "EF-201", 2),
    ];

    public int Queries { get; private set; }

    public async Task<bool> HasBookingAsync(string email, CancellationToken ct)
    {
        Queries++;
        await Task.Delay(5, ct);
        return _bookings.Any(b => string.Equals(b.Email, email, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<(Workshop? Workshop, int SeatsTaken)> GetWorkshopAsync(string code, CancellationToken ct)
    {
        Queries++;
        await Task.Delay(5, ct);
        var workshop = _workshops.GetValueOrDefault(code);
        return (workshop, _bookings.Where(b => b.Code == code).Sum(b => b.Seats));
    }

    public void Add(string email, string code, int seats) => _bookings.Add((email, code, seats));
}
