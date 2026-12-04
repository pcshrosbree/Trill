# The scheduler: call Stop() before the program exits

By default, Trill owns no threads: `Config.StreamScheduler` is `StreamScheduler.Null()`, and each query runs on the threads that feed it data. `StreamScheduler.OwnedThreads(n)` gives Trill threads of its own:

```csharp
Config.StreamScheduler = StreamScheduler.OwnedThreads(2);
```

**A program that does this must call `Stop()` on the scheduler before it exits.** `OwnedThreads(n)` starts its `n` threads as soon as it is called, even before any query runs. They are foreground threads, so they keep the process alive: a program that returns from `Main` without stopping them does not exit. `Stop()` ends the threads and waits for them to finish:

```csharp
Config.StreamScheduler.Stop();
```

Assigning a new `Config.StreamScheduler` does not stop the scheduler it replaces. Call `Stop()` on a scheduler from `OwnedThreads` before you replace it, or its threads keep the process alive.

**See also:** [Row mode and the RowModeReporter hook](row-mode.md)
