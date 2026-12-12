int[] weights = [450, 1000, 1001];
int[] billable = weights.Select(IShippingWeight.ToBillableKilograms).ToArray();

if (!billable.SequenceEqual([1, 1, 2]))
    throw new InvalidOperationException("The shipment fell into the wrong billing bracket.");

for (int i = 0; i < weights.Length; i++)
    Console.WriteLine($"{weights[i]} g → {billable[i]} kg");
