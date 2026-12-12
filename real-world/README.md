# Copy a native sensor reading into managed data

A telemetry adapter receives a pointer to a sensor reading and converts it into a managed result. The adapter reads the native struct synchronously, checks the status field, and returns a value that does not depend on the pointer's lifetime.

The executable uses local structs to model the interop boundary. It checks a valid reading and a sensor-fault status. The unsafe call and dereference are visible, while the status handling and conversion work on the copied value.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
Sensor 42: 21.5 C
Sensor 43: fault
```
