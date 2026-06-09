using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ComputeRequestScheduler;

/// <summary>
/// Represents a single compute instance request submitted to the cloud
/// scheduler. Each request carries the five fields mandated by the
/// specification:
///
///   - ClientId          (string)
///   - ResourceType      (CPU or GPU)
///   - BasePriority      (1..10, where 10 is the highest)
///   - EntryTimestamp    (simulated time of submission, in seconds)
///   - CurrentPriority   (starts at BasePriority, may rise due to aging,
///                        capped at 10)
///
/// This class is a "plain data object" with light helpers. All
/// scheduling logic lives in SchedulerQueue so this class can be
/// unit-tested in isolation.
/// </summary>
public class ComputeRequest
{
    /// <summary>Allowed resource types. Using an enum gives compile-time
    /// safety (no typos like "Cpu" vs "CPU") and a clean ToString().</summary>
    public enum ResourceType { CPU, GPU }

    /// <summary>The hard upper bound on Current Priority, per Rule #4.</summary>
    public const int MAX_PRIORITY = 10;

    public string ClientId { get; }
    public ResourceType Type { get; }
    public int BasePriority { get; }
    public long EntryTimestamp { get; }   // simulated seconds
    public int CurrentPriority { get; private set; }

    public ComputeRequest(string clientId,
                          ResourceType type,
                          int basePriority,
                          long entryTimestamp)
    {
        // -- Input validation: fail fast on bad data, do not let it
        //    poison the queue silently.
        if (string.IsNullOrWhiteSpace(clientId))
            throw new ArgumentException("Client ID cannot be empty.",
                                        nameof(clientId));

        if (basePriority < 1 || basePriority > MAX_PRIORITY)
            throw new ArgumentException(
                $"Base priority must be between 1 and {MAX_PRIORITY}.",
                nameof(basePriority));

        ClientId = clientId.Trim();
        Type = type;
        BasePriority = basePriority;
        EntryTimestamp = entryTimestamp;
        CurrentPriority = basePriority;     // starts equal to base
    }

    /// <summary>Has this request been aged up at least once? Used by
    /// the UI to highlight aged requests (requirement D).</summary>
    public bool HasAged => CurrentPriority > BasePriority;

    /// <summary>
    /// Apply the aging rule. The caller passes in the current simulated
    /// time and the aging threshold X (in seconds). The method computes
    /// how many full X-second windows the request has waited and sets
    /// CurrentPriority = BasePriority + windows, capped at MAX_PRIORITY.
    ///
    /// Rationale for recomputing from base (rather than incrementing):
    ///   - Idempotent: calling ApplyAging() twice at the same simulated
    ///     time produces the same result.
    ///   - Removes any risk of double-counting if the simulation loop
    ///     is ever called more than once per tick.
    /// </summary>
    public void ApplyAging(long currentTime, int agingThresholdSeconds)
    {
        long waited = currentTime - EntryTimestamp;
        if (waited <= 0 || agingThresholdSeconds <= 0)
            return;             // nothing to do

        int windows = (int)(waited / agingThresholdSeconds);
        int newPriority = BasePriority + windows;
        if (newPriority > MAX_PRIORITY)
            newPriority = MAX_PRIORITY;       // Rule #4: cap at 10

        CurrentPriority = newPriority;
    }

    /// <summary>Human-readable single-line representation for the
    /// queue display.</summary>
    public override string ToString()
    {
        string agedTag = HasAged ? $"  <-- AGED (base={BasePriority})" : "";
        return $"Client={ClientId,-10} | {Type} | base={BasePriority,-2} | " +
               $"current={CurrentPriority,-2} | submittedAt=t={EntryTimestamp}s" +
               agedTag;
    }
}
