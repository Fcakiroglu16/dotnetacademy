using HotChocolate;
using HotChocolate.Execution;
using Microsoft.Extensions.DependencyInjection;
using OptInFeatures;

var executor = await new ServiceCollection()
    .AddGraphQL()
    .AddQueryType<Query>()
    .ModifyOptions(o => o.EnableOptInFeatures = true)
    .OptInFeatureStability("aiSummaries", "experimental")
    .OptInFeatureStability("audiobooks", "preview")
    .BuildRequestExecutorAsync();

await Run("1) Book fields, default introspection",
    """{ __type(name: "Book") { fields { name } } }""");

await Run("2) Book fields, opted in to aiSummaries",
    """{ __type(name: "Book") { fields(includeOptIn: ["aiSummaries"]) { name requiresOptIn } } }""");

await Run("3) BookFormat values, default introspection",
    """{ __type(name: "BookFormat") { enumValues { name } } }""");

await Run("4) BookFormat values, opted in to audiobooks",
    """{ __type(name: "BookFormat") { enumValues(includeOptIn: ["audiobooks"]) { name requiresOptIn } } }""");

await Run("5) Features the schema offers",
    """{ __schema { optInFeatures optInFeatureStability { feature stability } } }""");

await Run("6) Query the hidden field without opting in",
    """{ books { title format aiSummary } }""");

async Task Run(string label, string query)
{
    var result = await executor.ExecuteAsync(query);
    Console.WriteLine(label);
    Console.WriteLine(result.ToJson(withIndentations: false));
    Console.WriteLine();
}
