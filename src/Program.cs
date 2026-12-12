int temperature = 21;
int* address = &temperature;
int result = unsafe(Read(address));

if (result != temperature)
    throw new InvalidOperationException("Unexpected pointer value.");

Console.WriteLine($"Temperature: {result}");

static unsafe int Read(int* address) => unsafe(*address);
