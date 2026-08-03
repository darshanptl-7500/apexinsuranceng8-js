using Xunit;

// D-20: parallel workers = CPU count. Individual test isolation is provided by
// per-test `NewContextAsync` calls rather than xUnit collections.
[assembly: CollectionBehavior(MaxParallelThreads = 0)]
