using System;
using System.Collections.Generic;

namespace CommunityKit;

/// <summary>
/// Do Not Track bookkeeping in front of a progress store. A Do Not Track player's record lives only in memory
/// for the session: whatever is stored for them is deleted when they join, and nothing about them is written,
/// including awards that settle after they disconnect. Joining later without Do Not Track starts storage again.
/// </summary>
internal sealed class DoNotTrackStore<TRecord> where TRecord : class
{
    private readonly Dictionary<string, TRecord> _sessionOnly = new(StringComparer.Ordinal);
    // Kept for this server run, so awards that settle after a disconnect are still dropped.
    private readonly HashSet<string> _doNotTrack = new(StringComparer.Ordinal);

    /// <summary>
    /// Registers a join. For a Do Not Track player it calls <paramref name="deleteStored"/> and returns the
    /// session-only record from <paramref name="startSession"/>; otherwise it returns null and the caller loads
    /// the stored record. <paramref name="hadStored"/> is what <paramref name="deleteStored"/> reported.
    /// </summary>
    public TRecord? Join(string id, bool doNotTrack, Func<bool> deleteStored, Func<TRecord> startSession, out bool hadStored)
    {
        if (!doNotTrack)
        {
            _doNotTrack.Remove(id);
            _sessionOnly.Remove(id);
            hadStored = false;
            return null;
        }

        _doNotTrack.Add(id);
        hadStored = deleteStored();
        TRecord session = startSession();
        _sessionOnly[id] = session;
        return session;
    }

    /// <summary>
    /// Applies a change: a connected Do Not Track player's record is changed in memory, a disconnected one's change
    /// is dropped (null), and anyone else's goes to <paramref name="write"/>.
    /// </summary>
    public TRecord? Change(string id, Action<TRecord> inMemory, Func<TRecord> write)
    {
        if (_sessionOnly.TryGetValue(id, out TRecord record))
        {
            inMemory(record);
            return record;
        }

        return _doNotTrack.Contains(id) ? null : write();
    }

    /// <summary>True for a player who joined with Do Not Track during this server run and has not rejoined without it.</summary>
    public bool IsUntracked(string id) => _doNotTrack.Contains(id);

    public void Leave(string id) => _sessionOnly.Remove(id);
}
