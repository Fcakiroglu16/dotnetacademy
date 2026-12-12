double freezing = ITemperature.ToCelsius(32);
double boiling = ITemperature.ToCelsius(212);

if (freezing != 0 || boiling != 100)
    throw new InvalidOperationException("Unexpected temperature conversion.");

Console.WriteLine($"Freezing: {freezing} °C; boiling: {boiling} °C");
