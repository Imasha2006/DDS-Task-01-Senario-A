using ComputeRequestScheduler;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Q1_ComputeRequestScheduler;


/// <summary>
/// Encapsulates the scheduling policy of the cloud provider.
///
/// Why a min-heap (PriorityQueue&lt;T,TPriority&gt;)?
///   - Insert/extract are O(log n).
///   - A sorted list would give O(1) peek but O(n) insertion.
///   - For an unbounded scheduling queue with frequent submissions and
///     allocations, the heap is the standard choice (Cormen et al., 2009).
///
/// Composite key trick:
///   .NET's PriorityQueue is a MIN-heap, so we cannot simply put the
///   priority in. We use a (negCurrentPriority, entryTimestamp) tuple
///   as the priority key:
///     -- negative priority makes "highest priority" sort first
///     -- timestamp ascending breaks ties FIFO (Rule #5)
///   Tuples implement IComparable lexicographically, so a custom
///   comparer is not even required.
/// </summary>
public class SchedulerQueue
{
    // Priority key = (negated current priority, entry timestamp).
    private readonly PriorityQueue<ComputeRequest, (int negPriority, long ts)> _heap = new();

    private readonly int _agingThresholdSeconds;   // the constant X
    private long _currentTime = 0L;                // simulated clock

    public SchedulerQueue(int agingThresholdSeconds)
    {
        if (agingThresholdSeconds <= 0)
            throw new ArgumentException(
                "Aging threshold X must be positive.",
                nameof(agingThresholdSeconds));

        _agingThresholdSeconds = agingThresholdSeconds;
    }

    public long CurrentTime => _currentTime;
    public int AgingThresholdSeconds => _agingThresholdSeconds;
    public int Count => _heap.Count;
    public bool IsEmpty => _heap.Count == 0;

    // ------------------------------------------------------------------
    //  Operation A: Submit a new request
    // ------------------------------------------------------------------
    public void Submit(string clientId,
                       ComputeRequest.ResourceType type,
                       int basePriority)
    {
        var req = new ComputeRequest(clientId, type, basePriority, _currentTime);
        _heap.Enqueue(req, BuildKey(req));
    }

    // ------------------------------------------------------------------
    //  Operation B: Time simulation (advance & age)
    // ------------------------------------------------------------------
    /// <summary>
    /// Advance the simulated clock by `seconds` and immediately re-apply
    /// aging to every waiting request. Because aging changes the keys,
    /// the heap must be rebuilt (.NET's PriorityQueue does NOT
    /// reheapify when external keys change).
    /// </summary>
    public void AdvanceTime(int seconds)
    {
        if (seconds <= 0)
            throw new ArgumentException("Time advance must be positive.",
                                        nameof(seconds));

        _currentTime += seconds;
        ApplyAgingToAll();
    }

    private void ApplyAgingToAll()
    {
        if (_heap.Count == 0) return;

        // Drain into a list, age each request, re-enqueue with fresh keys.
        var snapshot = new List<ComputeRequest>(_heap.Count);
        while (_heap.Count > 0)
            snapshot.Add(_heap.Dequeue());

        foreach (var r in snapshot)
        {
            r.ApplyAging(_currentTime, _agingThresholdSeconds);
            _heap.Enqueue(r, BuildKey(r));     // restores heap invariant
        }
    }

    // ------------------------------------------------------------------
    //  Operation C: Allocate top N requests
    // ------------------------------------------------------------------
    /// <summary>
    /// Removes and returns up to N highest-priority requests in
    /// scheduling order. If N exceeds the queue size, returns fewer.
    /// </summary>
    public List<ComputeRequest> AllocateTop(int n)
    {
        if (n <= 0)
            throw new ArgumentException(
                "Number of requests to allocate must be positive.",
                nameof(n));

        var allocated = new List<ComputeRequest>();
        while (n-- > 0 && _heap.Count > 0)
            allocated.Add(_heap.Dequeue());
        return allocated;
    }

    // ------------------------------------------------------------------
    //  Operation D: Display current queue
    // ------------------------------------------------------------------
    /// <summary>
    /// Returns a snapshot list of all requests in the EXACT order they
    /// would be processed. Iterating a PriorityQueue does not guarantee
    /// priority order, so we copy and drain a clone.
    /// </summary>
    public List<ComputeRequest> SnapshotInOrder()
    {
        var ordered = new List<ComputeRequest>(_heap.Count);
        var copy = new PriorityQueue<ComputeRequest, (int, long)>();
        foreach (var (req, key) in _heap.UnorderedItems)
            copy.Enqueue(req, key);
        while (copy.Count > 0)
            ordered.Add(copy.Dequeue());
        return ordered;
    }

    // ------------------------------------------------------------------
    //  Helpers
    // ------------------------------------------------------------------
    /// <summary>Build the composite priority key for a request.
    /// Negative current priority => higher real priority sorts first.
    /// Timestamp ascending => FIFO tie-break.</summary>
    private static (int negPriority, long ts) BuildKey(ComputeRequest r)
        => (-r.CurrentPriority, r.EntryTimestamp);
}

