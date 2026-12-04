namespace MelonLoader;

/// MelonLoader's two-argument action, the delegate of `MelonEvent<T1, T2>`.
public delegate void LemonAction<in T1, in T2>(T1 arg1, T2 arg2);
