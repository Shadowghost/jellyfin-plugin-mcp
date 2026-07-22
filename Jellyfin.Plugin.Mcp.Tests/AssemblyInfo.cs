using Xunit;

// Several tests construct a Plugin, which sets the process-wide static Plugin.Instance that
// McpToolGuard reads. Running test classes in parallel would let those mutations race, so
// parallelization is disabled for this assembly.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
