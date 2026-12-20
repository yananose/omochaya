namespace OmochayaTests
{
    using System;
    using System.Collections;
    using System.Diagnostics;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Omochaya;
    using Omochaya.HiddenStory;
    using Omochaya.HiddenPiece;

    public abstract class StoryTweenTestBase
    {
        protected GameObject ownerObj;
        protected Story.Behaviour owner;

        [SetUp]
        public virtual void Setup()
        {
            StoryTweenTestRunner.Require();
            Utils.GCAlloc = 0;

            this.ownerObj = new GameObject("StoryTweenTestOwner");
            this.owner = this.ownerObj.AddComponent<Story.Behaviour>();
        }

        [UnityTearDown]
        public virtual IEnumerator Teardown()
        {
            if (this.ownerObj != null)
            {
                UnityEngine.Object.DestroyImmediate(this.ownerObj);
                this.ownerObj = null;
                this.owner = null;
            }
#if (OMOCHAYA_DEBUG && !OMOCHAYA_NO_DEBUG) || UNITY_EDITOR
            StoryManager.Shared.DefaultCancelModeForDebug = Story.CancelMode.Safe;
#endif

            yield return null;
            Utils.GCAlloc = 0;
        }
    }

    internal class StoryTweenTestRunner : MonoBehaviour
    {
        static StoryTweenTestRunner instance;

        internal static void Require()
        {
            if (instance == null)
            {
                instance = new GameObject("StoryTweenTestRunner").AddComponent<StoryTweenTestRunner>();
            }
        }

        void Awake()
        {
            // Story.DefaultCancelMode = Story.CancelMode.Safe;
            Story.Warmup(1024);
        }

        void Update()
        {
            using (Utils.Check()) { Story.Update(); }
        }

        void LateUpdate()
        {
            using (Utils.Check()) { Story.LateUpdate(); }
        }

        void FixedUpdate()
        {
            using (Utils.Check()) { Story.FixedUpdate(); }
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