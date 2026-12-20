namespace OmochayaTests.PieceTests
{
    using System;
    using System.Diagnostics;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Omochaya.HiddenPiece;

    public abstract class PieceTestBase
    {
        [SetUp]
        public virtual void Setup()
        {
            Utils.GCAlloc = 0;
        }

        [TearDown]
        public virtual void Teardown()
        {
            Utils.GCAlloc = 0;
        }
    }

    static class Utils
    {
        public struct Checker : IDisposable
        {
            long lastValue;
            public Checker(int dummy)
            {
                this.lastValue = Utils.LastValue;
            }
            public void Dispose()
            {
                var delta = Utils.LastValue - this.lastValue;
                if (0 < delta) { Utils.GCAlloc += delta; }
            }
        }

        internal static long GCAlloc { get; set; }
        internal static long LastValue => GC.GetTotalMemory(false);

        internal static Checker Check() => new Checker(0);

        internal static void LogGCAlloc()
        {
            var count = Utils.GCAlloc;
            Utils.GCAlloc = 0;
            AssertIsTrue(count == 0, string.Format("[アロケーションが発生していないこと] {0}", count));
        }

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
        internal static void ExpectError(string message) => LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex($".*{message}.*"));
#else
        [Conditional("DUMMY")] internal static void ExpectError(string message) { }
#endif

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG && !OMOCHAYA_FULL_TUNE
        internal static void ExpectAssert(string message, TestDelegate action)
        {
            LogAssert.Expect(LogType.Assert, new System.Text.RegularExpressions.Regex($".*{message}.*"));
            Assert.Throws<Dev.AssertException>(action);
        }
        internal static void ExpectException(string message) => LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex($".*{message}.*"));
        [Conditional("DUMMY")] static void AssertIsTrue(bool condition, string message) { }
#else
        internal static void ExpectAssert(string message, TestDelegate action) => action();
#if OMOCHAYA_FULL_TUNE || OMOCHAYA_NO_DEBUG
        [Conditional("DUMMY")] internal static void ExpectException(string message) { }
        static void AssertIsTrue(bool condition, string message) => NUnit.Framework.Assert.IsTrue(condition, message);
#else
        internal static void ExpectException(string message) => LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex($".*{message}.*"));
        [Conditional("DUMMY")] static void AssertIsTrue(bool condition, string message) { }
#endif
#endif

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG && !OMOCHAYA_FULL_TUNE
        internal static void ExpectRuntimeAssert(string message, TestDelegate action) => ExpectAssert(message, action);
#elif OMOCHAYA_FULL_TUNE
        internal static void ExpectRuntimeAssert(string message, TestDelegate action) => action();
#else
        internal static void ExpectRuntimeAssert(string message, TestDelegate action) => Assert.Throws<Dev.AssertException>(action);
#endif

    }
}