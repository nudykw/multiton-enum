using System.Reflection;
using MultitonEnums.Tests;
using Xunit;

// Fallback runner for environments where the VSTest test host cannot start (it opens a handle to
// its parent process, which a restricted job/sandbox may deny). It re-implements the small part of
// xUnit that these tests use: one fresh instance per [Fact], no theories, no parallel collections,
// async tests are awaited.
// `dotnet test` stays the canonical entry point everywhere else.

var testAssemblies = new[]
{
    typeof(AllTests).Assembly,
    Assembly.Load("MultitonEnum.Generators.Tests"),
    Assembly.Load("MultitonEnums.WebApi.Tests"),
    Assembly.Load("MultitonEnums.Blazor.Tests")
};

var failedTests = new List<string>();
var passedCount = 0;
var skippedCount = 0;

foreach (var testAssembly in testAssemblies)
{
    foreach (var testClass in testAssembly.GetTypes().OrderBy(type => type.FullName, StringComparer.Ordinal))
    {
        if (!testClass.IsClass || testClass.IsAbstract)
        {
            continue;
        }

        var tests = testClass
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .OrderBy(method => method.Name, StringComparer.Ordinal);

        foreach (var test in tests)
        {
            if (test.GetCustomAttribute<FactAttribute>()?.Skip is not null)
            {
                skippedCount++;
                Console.WriteLine($"SKIP {testClass.Name}.{test.Name}");
                continue;
            }

            var instance = Activator.CreateInstance(testClass);

            try
            {
                Await(test.Invoke(instance, null));
                passedCount++;
                Console.WriteLine($"PASS {testClass.Name}.{test.Name}");
            }
            catch (Exception exception)
            {
                var failure = exception is TargetInvocationException { InnerException: not null } invocation
                    ? invocation.InnerException!
                    : exception;

                failedTests.Add($"{testClass.Name}.{test.Name}");
                Console.WriteLine($"FAIL {testClass.Name}.{test.Name}: {failure.GetType().Name}: {failure.Message.Split('\n')[0]}");
            }
        }
    }
}

Console.WriteLine();
Console.WriteLine($"Passed: {passedCount}, Failed: {failedTests.Count}, Skipped: {skippedCount}");

return failedTests.Count == 0 ? 0 : 1;

static void Await(object? result)
{
    switch (result)
    {
        case Task task:
            task.GetAwaiter().GetResult();
            break;
        case ValueTask valueTask:
            valueTask.AsTask().GetAwaiter().GetResult();
            break;
    }
}
