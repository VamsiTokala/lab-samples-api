namespace LabSamples.Core;

public enum SampleStatus { Registered, Received }

public sealed record Sample(string Id, DateTimeOffset CollectedAt, SampleStatus Status, DateTimeOffset? ReceivedAt);

public sealed class SampleService(TimeProvider clock)
{
    private readonly object gate = new();
    private readonly Dictionary<string, Sample> samples = new(StringComparer.Ordinal);

    public static bool IsValidId(string? id) =>
        id is { Length: >= 1 and <= 64 } &&
        id.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    public Sample? Register(string id, DateTimeOffset collectedAt)
    {
        if (!IsValidId(id))
            throw new ArgumentException("Invalid sample ID.", nameof(id));

        var sample = new Sample(id, collectedAt.ToUniversalTime(), SampleStatus.Registered, null);
        lock (gate)
            return samples.TryAdd(id, sample) ? sample : null;
    }

    public Sample? Get(string id)
    {
        lock (gate)
            return samples.GetValueOrDefault(id);
    }

    public Sample? Receive(string id)
    {
        lock (gate)
        {
            if (!samples.TryGetValue(id, out var sample))
                return null;

            if (sample.Status == SampleStatus.Received)
                return sample;

            sample = sample with { Status = SampleStatus.Received, ReceivedAt = clock.GetUtcNow().ToUniversalTime() };
            samples[id] = sample;
            return sample;
        }
    }
}
