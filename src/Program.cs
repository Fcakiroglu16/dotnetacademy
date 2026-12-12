using System.Reflection;
using System.Runtime.CompilerServices;

int result = await Report.CountAsync();
MethodInfo method = typeof(Report).GetMethod(nameof(Report.CountAsync))!;
bool hasStateMachine = method.IsDefined(typeof(AsyncStateMachineAttribute));

if (result != 3)
    throw new InvalidOperationException("Unexpected async result.");

Console.WriteLine($"Count: {result}");
Console.WriteLine($"Compiler-generated state machine: {hasStateMachine}");

public static class Report
{
    public static async Task<int> CountAsync()
    {
        await Task.Yield();
        return 3;
    }
}
