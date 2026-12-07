namespace LogHub;

public sealed record ProcessedLog(LogEntry Entry, string Rendered);

public enum NotificationModel { Push, Pull }

public sealed class PipelineNotifications
{
    private readonly List<Action<ProcessedLog>> _subscribers = [];

    public IDisposable SubscribePush(Action<ProcessedLog> subscriber)
    {
        void Notify(ProcessedLog notification) => subscriber(notification);
        _subscribers.Add(Notify);
        return new Subscription(() => _subscribers.Remove(Notify));
    }

    public IDisposable SubscribePull(Action<Func<ProcessedLog>> subscriber) =>
        SubscribePush(notification => subscriber(() => notification));

    public int Publish(ProcessedLog notification)
    {
        var failures = 0;
        foreach (var notify in _subscribers.ToArray())
        {
            try
            {
                notify(notification);
            }
            catch (Exception)
            {
                failures++;
            }
        }

        return failures;
    }

    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private Action? _unsubscribe = unsubscribe;

        public void Dispose() => Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
    }
}

internal sealed class ProcessingObservers(TextWriter output)
{
    public int Processed { get; private set; }
    public int Critical { get; private set; }

    public void Count(ProcessedLog _) => Processed++;

    public void Alert(ProcessedLog notification)
    {
        if (notification.Entry.Severity == "Critical")
        {
            Critical++;
            output.WriteLine($"ALERT Critical: {notification.Entry.Message}");
        }
    }

    public void Write(ProcessedLog notification) => output.WriteLine($"[pipeline] {notification.Rendered}");
}
