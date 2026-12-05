// NwUi.Testing allows one live TestRenderer per process, so test classes must not run in parallel.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
