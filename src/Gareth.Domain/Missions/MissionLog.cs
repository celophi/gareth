using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Missions;

public sealed class MissionLog(IEnumerable<MissionRecord> records, IEnumerable<BingoSheetRecord> sheets, DateTimeOffset? lastSeenAt)
{
    public const long MissionPointId = 401020004;

    private readonly Dictionary<long, MissionRecord> _records = records.ToDictionary(record => record.MasterMissionId);
    private readonly Dictionary<long, int> _lines = sheets.ToDictionary(sheet => sheet.MasterBingoMissionSheetId, sheet => sheet.LineCount);
    private readonly List<long> _touched = [];

    public static MissionLog Empty => new([], [], null);

    public IReadOnlyCollection<MissionRecord> Records => _records.Values;

    public IReadOnlyList<BingoSheetRecord> Sheets => [.. _lines.Select(pair => new BingoSheetRecord(pair.Key, pair.Value))];

    public DateTimeOffset? LastSeenAt { get; private set; } = lastSeenAt;

    internal bool StartDay(DateTimeOffset now, GameRegion region, Func<long, bool> isDaily)
    {
        var isNewDay = LastSeenAt is not { } last || region.GameDateOf(last) < region.GameDateOf(now);
        LastSeenAt = now;
        if (!isNewDay)
        {
            return false;
        }

        foreach (var masterMissionId in _records.Keys.Where(isDaily).ToList())
        {
            _records.Remove(masterMissionId);
            Touch(masterMissionId);
        }

        return true;
    }

    internal MissionRecord StateOf(MissionMasterInfo mission) =>
        _records.TryGetValue(mission.MasterMissionId, out var record) ? record : new(mission.MasterMissionId, 0, MissionStatus.Progress);

    public bool IsCleared(long masterMissionId) => _records.TryGetValue(masterMissionId, out var record) && record.IsCleared;

    public bool IsReceived(long masterMissionId) => _records.TryGetValue(masterMissionId, out var record) && record.IsReceived;

    internal void Count(MissionMasterInfo mission, long amount)
    {
        var record = StateOf(mission);
        if (!record.IsReceived && amount > 0)
        {
            Save(mission, record, record.Count + amount);
        }
    }

    internal void RaiseLoginDays(MissionMasterInfo mission, long count)
    {
        var record = StateOf(mission);
        _records[mission.MasterMissionId] = record with
        {
            Count = count,
            Status = record.IsReceived ? MissionStatus.Received : count >= mission.Goal ? MissionStatus.Clear : MissionStatus.Progress,
        };
        Touch(mission.MasterMissionId);
    }

    internal void KeepBest(MissionMasterInfo mission, long value)
    {
        var record = StateOf(mission);
        if (!record.IsReceived && value > record.Count)
        {
            Save(mission, record, value);
        }
    }

    internal void Measure(MissionMasterInfo mission, long value)
    {
        var record = StateOf(mission);
        var count = record.IsCleared ? Math.Max(record.Count, value) : value;
        if (!record.IsReceived && count != record.Count)
        {
            Save(mission, record, count);
        }
    }

    internal void Open(MissionMasterInfo next, MissionMasterInfo trigger)
    {
        if (_records.ContainsKey(next.MasterMissionId))
        {
            return;
        }

        var continues = trigger.Type == next.Type && trigger.ConditionValueA == next.ConditionValueA;
        Save(next, StateOf(next), continues ? StateOf(trigger).Count : 0);
    }

    internal bool Receive(MissionMasterInfo mission)
    {
        var record = StateOf(mission);
        if (record.Status != MissionStatus.Clear)
        {
            return false;
        }

        _records[mission.MasterMissionId] = record with { Status = MissionStatus.Received };
        Touch(mission.MasterMissionId);

        return true;
    }

    internal int LinesOf(long masterBingoMissionSheetId) => _lines.GetValueOrDefault(masterBingoMissionSheetId);

    internal void DrawLines(long masterBingoMissionSheetId, int lineCount) => _lines[masterBingoMissionSheetId] = lineCount;

    internal IReadOnlyList<long> TakeTouched()
    {
        var touched = _touched.ToList();
        _touched.Clear();

        return touched;
    }

    private void Save(MissionMasterInfo mission, MissionRecord record, long count)
    {
        var status = record.IsCleared || count >= mission.Goal ? MissionStatus.Clear : MissionStatus.Progress;
        _records[mission.MasterMissionId] = record with { Count = count, Status = status };
        Touch(mission.MasterMissionId);
    }

    private void Touch(long masterMissionId)
    {
        if (!_touched.Contains(masterMissionId))
        {
            _touched.Add(masterMissionId);
        }
    }
}
