using System;
using System.Collections.Generic;

namespace MelonLoader;

/// MelonLoader 0.7.3's event: subscribers in ascending priority, each called on its own.
public abstract class MelonEventBase<T>
    where T : Delegate
{
    private readonly List<Subscription> subscriptions = new();

    public void Subscribe(T action, int priority = 0, bool unsubscribeOnFirstInvocation = false)
    {
        lock (subscriptions)
        {
            // MelonLoader keeps one subscription per handler.
            if (subscriptions.Exists(subscription => subscription.Action.Equals(action)))
                return;
            // Before the first of higher priority value: equal priorities keep the order of subscription.
            var index = subscriptions.FindIndex(subscription => subscription.Priority > priority);
            subscriptions.Insert(index < 0 ? subscriptions.Count : index, new Subscription(action, priority, unsubscribeOnFirstInvocation));
        }
    }

    private protected void Invoke(Action<T> call)
    {
        Subscription[] current;
        lock (subscriptions)
        {
            current = subscriptions.ToArray();
            subscriptions.RemoveAll(subscription => subscription.Once);
        }
        foreach (var subscription in current)
        {
            try
            {
                call(subscription.Action);
            }
            catch (Exception error)
            {
                // A subscriber's failure must not cost the others their call, as in MelonLoader.
                MelonLogger.ReportFailure($"A {GetType().Name} subscriber threw: {error}");
            }
        }
    }

    private sealed record Subscription(T Action, int Priority, bool Once);
}

public class MelonEvent<T1, T2> : MelonEventBase<LemonAction<T1, T2>>
{
    public void Invoke(T1 arg1, T2 arg2) => Invoke(action => action(arg1, arg2));
}
