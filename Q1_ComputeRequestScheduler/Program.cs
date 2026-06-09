namespace ComputeRequestScheduler;

/// <summary>
/// Console front-end for the Compute Request Scheduler. Provides the
/// four operations required by the specification:
///
///   A. Submit a new compute request
///   B. Advance simulated time (drives aging)
///   C. Allocate top N requests
///   D. Display the current queue
///
/// The aging threshold X is asked once at start-up so the same value
/// is used for the entire session (per spec: "the system uses a
/// constant X seconds as the aging threshold").
/// </summary>
internal static class Program
{
    private static SchedulerQueue _scheduler = null!;   // initialised in Main

    public static void Main()
    {
        PrintBanner();

        int x = ReadInt("Enter aging threshold X (seconds, e.g. 10): ",
                        1, int.MaxValue);
        _scheduler = new SchedulerQueue(x);

        Console.WriteLine($"\nScheduler ready. Aging threshold X = {x} seconds.");
        Console.WriteLine("Simulated clock starts at t = 0.\n");

        bool running = true;
        while (running)
        {
            PrintMenu();
            string? choice = Console.ReadLine()?.Trim();
            switch (choice)
            {
                case "1": DoSubmit(); break;
                case "2": DoAdvanceTime(); break;
                case "3": DoAllocate(); break;
                case "4": DoDisplay(); break;
                case "5":
                    running = false;
                    Console.WriteLine("Exiting. Goodbye!");
                    break;
                default:
                    Console.WriteLine("Invalid choice. Please enter 1-5.\n");
                    break;
            }
        }
    }

    // ------------------------------------------------------------------
    //  Menu helpers
    // ------------------------------------------------------------------
    private static void PrintBanner()
    {
        Console.WriteLine("==================================================");
        Console.WriteLine("  Cloud Compute Request Scheduler  (Part A Q1)");
        Console.WriteLine("==================================================");
    }

    private static void PrintMenu()
    {
        Console.WriteLine($"------ Current simulated time: t = {_scheduler.CurrentTime}s ------");
        Console.WriteLine("1. Submit a new compute request");
        Console.WriteLine("2. Advance simulated time (apply aging)");
        Console.WriteLine("3. Allocate top N requests");
        Console.WriteLine("4. Display current queue");
        Console.WriteLine("5. Exit");
        Console.Write("Choose an option: ");
    }

    // ------------------------------------------------------------------
    //  Operation A
    // ------------------------------------------------------------------
    private static void DoSubmit()
    {
        Console.WriteLine("\n--- Submit New Request ---");

        Console.Write("Client ID: ");
        string clientId = (Console.ReadLine() ?? "").Trim();
        if (clientId.Length == 0)
        {
            Console.WriteLine("Client ID cannot be empty. Aborted.\n");
            return;
        }

        var type = ReadResourceType();
        int basePriority = ReadInt("Base priority (1-10, where 10 is highest): ",
                                   1, ComputeRequest.MAX_PRIORITY);
        try
        {
            _scheduler.Submit(clientId, type, basePriority);
            Console.WriteLine($"Request submitted at t = {_scheduler.CurrentTime}s.\n");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"Submission failed: {ex.Message}\n");
        }
    }

    // ------------------------------------------------------------------
    //  Operation B
    // ------------------------------------------------------------------
    private static void DoAdvanceTime()
    {
        Console.WriteLine("\n--- Advance Simulated Time ---");
        int delta = ReadInt("Seconds to advance: ", 1, int.MaxValue);
        _scheduler.AdvanceTime(delta);
        Console.WriteLine($"Clock advanced. New time: t = {_scheduler.CurrentTime}s. "
                          + "Aging applied to all waiting requests.\n");
    }

    // ------------------------------------------------------------------
    //  Operation C
    // ------------------------------------------------------------------
    private static void DoAllocate()
    {
        Console.WriteLine("\n--- Allocate Top N ---");
        if (_scheduler.IsEmpty)
        {
            Console.WriteLine("Queue is empty -- nothing to allocate.\n");
            return;
        }
        int n = ReadInt("How many requests to allocate? ", 1, int.MaxValue);

        var allocated = _scheduler.AllocateTop(n);
        Console.WriteLine($"\nAllocated {allocated.Count} request(s):");
        int rank = 1;
        foreach (var r in allocated)
            Console.WriteLine($"  #{rank++}  {r}");

        if (allocated.Count < n)
            Console.WriteLine($"(Queue exhausted -- requested {n}, only "
                              + $"{allocated.Count} were available.)");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Operation D
    // ------------------------------------------------------------------
    private static void DoDisplay()
    {
        Console.WriteLine("\n--- Current Queue (processing order) ---");
        if (_scheduler.IsEmpty)
        {
            Console.WriteLine("(Queue is empty.)\n");
            return;
        }
        int rank = 1;
        foreach (var r in _scheduler.SnapshotInOrder())
            Console.WriteLine($"  #{rank++}  {r}");
        Console.WriteLine($"Total: {_scheduler.Count} request(s).\n");
    }

    // ------------------------------------------------------------------
    //  Input helpers (with validation)
    // ------------------------------------------------------------------
    private static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            string line = (Console.ReadLine() ?? "").Trim();
            if (int.TryParse(line, out int v))
            {
                if (v < min || v > max)
                {
                    Console.WriteLine($"  Value must be between {min} and {max}.");
                    continue;
                }
                return v;
            }
            Console.WriteLine("  Please enter a valid integer.");
        }
    }

    private static ComputeRequest.ResourceType ReadResourceType()
    {
        while (true)
        {
            Console.Write("Resource type (CPU / GPU): ");
            string s = (Console.ReadLine() ?? "").Trim().ToUpper();
            if (Enum.TryParse<ComputeRequest.ResourceType>(s, out var v))
                return v;
            Console.WriteLine("  Please enter CPU or GPU.");
        }
    }
}
