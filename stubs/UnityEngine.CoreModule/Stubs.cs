using System;

// Each member mirrors one of BepInEx's interop for Unity 6000.0 (UnityEngine.CoreModule), so a reference
// compiled against it binds to the real member in the game. A body never runs: the real assembly replaces this one.

namespace UnityEngine
{
    public class MonoBehaviour
    {
        public MonoBehaviour(IntPtr pointer) => throw new NotSupportedException(StubMessage.Text);
    }

    public sealed class Application
    {
        private Application() => throw new NotSupportedException(StubMessage.Text);

        public static string companyName => throw new NotSupportedException(StubMessage.Text);

        public static string productName => throw new NotSupportedException(StubMessage.Text);
    }

    internal static class StubMessage
    {
        public const string Text = "Compile-time stub: the game's interop UnityEngine.CoreModule must be loaded instead (ADR-007).";
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public int buildIndex => throw new NotSupportedException(UnityEngine.StubMessage.Text);

        public string name => throw new NotSupportedException(UnityEngine.StubMessage.Text);
    }

    public enum LoadSceneMode
    {
        Single = 0,
        Additive = 1,
    }
}
