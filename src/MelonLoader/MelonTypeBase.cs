using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MelonLoader;

/// One list of registered melons per melon type, as in MelonLoader 0.7.3.
public abstract class MelonTypeBase<T> : MelonBase
    where T : MelonTypeBase<T>
{
    private static readonly List<T> Registered = new();

    public static ReadOnlyCollection<T> RegisteredMelons => Registered.AsReadOnly();

    private protected override void RegisterInType() => Registered.Add((T)this);
}
