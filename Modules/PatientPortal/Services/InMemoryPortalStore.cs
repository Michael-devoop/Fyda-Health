using System.Collections.Concurrent;
using FydaHealth.Api.Modules.PatientPortal.Models;

namespace FydaHealth.Api.Modules.PatientPortal.Services;

/// <summary>
/// Portal-only state: preferences and registered devices. Dev 1's Patient model has no
/// preferences/device fields, so these live here.
/// </summary>
public sealed class InMemoryPortalStore
{
    private readonly ConcurrentDictionary<Guid, PatientPreferences> _preferences = new();
    private readonly ConcurrentQueue<PatientDevice> _devices = new();

    public PatientPreferences GetOrCreate(Guid patientId) =>
        _preferences.GetOrAdd(patientId, id => new PatientPreferences { PatientId = id });

    public void Save(PatientPreferences prefs)
    {
        prefs.UpdatedAtUtc = DateTimeOffset.UtcNow;
        _preferences[prefs.PatientId] = prefs;
    }

    public void AddDevice(PatientDevice device) => _devices.Enqueue(device);

    public IReadOnlyList<PatientDevice> ListDevices(Guid patientId) =>
        _devices.Where(d => d.PatientId == patientId).OrderByDescending(d => d.RegisteredAtUtc).ToList();

    public bool RemoveDevice(Guid patientId, Guid deviceId)
    {
        // ConcurrentQueue doesn't support removal — rebuild
        var all = _devices.ToArray();
        var removed = false;
        var remaining = new List<PatientDevice>();
        foreach (var d in all)
        {
            if (d.PatientId == patientId && d.DeviceId == deviceId) { removed = true; continue; }
            remaining.Add(d);
        }
        if (!removed) return false;

        // Replace queue contents
        while (_devices.TryDequeue(out _)) { }
        foreach (var d in remaining) _devices.Enqueue(d);
        return true;
    }
}