# Part A — Question 1: Compute Request Scheduler (C#)

A console-based priority scheduler with an aging mechanism, built on
.NET 8 / C# 12.

## Files

| File                              | Purpose                                |
| --------------------------------- | -------------------------------------- |
| `ComputeRequest.cs`               | Data class for a single request        |
| `SchedulerQueue.cs`               | The priority queue with aging logic    |
| `Program.cs`                      | Console front-end (entry point)        |
| `ComputeRequestScheduler.csproj`  | Project file                           |

## Requirements

- .NET 8 SDK or higher  (https://dotnet.microsoft.com/download)
- Any terminal / Visual Studio 2022 / VS Code with C# Dev Kit / Rider

## How to compile and run

From inside this folder:

```
dotnet run
```

That's it.  `dotnet run` compiles and launches the program in one step.

If you want a standalone executable instead:

```
dotnet build -c Release
dotnet bin/Release/net8.0/ComputeRequestScheduler.dll
```

## How to test  (suggested viva walkthrough)

1.  Start the program with X = 10  (aging threshold).
2.  Submit:  alice   / CPU / priority 5
3.  Submit:  bob     / GPU / priority 7
4.  Display the queue   ->  bob comes first  (higher priority).
5.  Advance time by 25 seconds.
6.  Display the queue   ->  alice's current priority is now 7
                            (5 + 2 aging steps);  both are 7 but bob
                            still wins because he was submitted first
                            (FIFO tie-break).
7.  Submit:  charlie / CPU / priority 9
8.  Allocate top 2      ->  charlie (9), then bob (7, earliest of 7s).
9.  Display the queue   ->  only alice remains, tagged <-- AGED.

## Design notes  (short version  --  the report has the long version)

- The queue is a `PriorityQueue<ComputeRequest, (int, long)>` ordered by
  the composite key  (-currentPriority, entryTimestamp):
    1. Negative priority pushes "highest real priority" to the front.
    2. Timestamp ascending breaks ties FIFO.

- Time is **simulated**, not real wall-clock.  This makes the program
  fully deterministic for the viva and reproducible across machines.

- When aging is applied, the priority of each request changes
  in-place.  Because .NET's `PriorityQueue` does not auto-reheapify
  when keys change externally, we drain and re-enqueue with fresh keys
  after every aging pass.
