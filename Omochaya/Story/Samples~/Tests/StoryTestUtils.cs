namespace OmochayaTests
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Diagnostics;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Omochaya;
    using Omochaya.HiddenPiece;
    using Omochaya.HiddenStory;
    using Time = UnityEngine.Time;

    // ------------------------------------------------------------------------
    // テスト共通基底クラス
    // ------------------------------------------------------------------------
    public abstract class StoryTestBase
    {
        protected GameObject ownerObj;
        protected Story.Behaviour owner;

        [SetUp]
        public virtual void Setup()
        {
            StoryTestRunner.Require();
            Utils.GCAlloc = 0;

            this.ownerObj = new GameObject("StoryTestOwner");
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

            // compaction を処理させて次のテストへ影響させない
            yield return null;
            Utils.GCAlloc = 0;
        }
    }

    // ------------------------------------------------------------------------
    // テスト用のランナー（共有）
    // ------------------------------------------------------------------------
    internal class StoryTestRunner : MonoBehaviour
    {
        static StoryTestRunner instance;

        internal static void Require()
        {
            if (instance == null)
            {
                instance = new GameObject("StoryTestRunner").AddComponent<StoryTestRunner>();
            }
        }

        internal static void Dispose()
        {
            if (instance != null)
            {
                UnityEngine.Object.DestroyImmediate(instance.gameObject);
                instance = null;
            }
        }

        void Awake()
        {
            // 【任意】キャンセルモードの指定
            Story.DefaultCancelMode = Story.CancelMode.Safe;

            // 【任意】一度に実行するおおよそのタスク数の指定（実際に使用するタスク数よりも多めに指定してください）
            Story.Warmup(1024);

            // 【任意】各タスクのプールの事前確保
            using (Story.WarmupMode())
            {
                // 使用するタスクのプールを事前確保する
                Story.WaitTime(0f).Warmup();
            }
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

    // ------------------------------------------------------------------------
    // ユーティリティ
    // ------------------------------------------------------------------------
    static class Utils
    {
        // inner classes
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
            Utils.AssertIsTrue(count == 0, string.Format("[アロケーションが発生していないこと] {0}", count));
        }

        internal static void Take(List<int> note) => note.Add(Time.frameCount);
        internal static void Result(List<int> noteA, List<int> noteB)
        {
            Assert.IsTrue(noteA.Count == noteB.Count, string.Format("[記録数が同じこと] {0} == {1}", noteA.Count, noteB.Count));
            for (var i = 0; i < noteA.Count; ++i)
            {
                Assert.IsTrue(noteA[i] == noteB[i], string.Format("[タイミングが同じこと] {0} ({1}, {2})", i, noteA[i], noteB[i]));
            }
        }

        internal static void Take(List<double> note) => note.Add(Time.realtimeSinceStartupAsDouble);
        internal static void Result(List<double> noteA, List<double> noteB)
        {
            Assert.IsTrue(noteA.Count == noteB.Count, string.Format("[記録数が同じこと] {0} == {1}", noteA.Count, noteB.Count));
            for (var i = 0; i < noteA.Count; ++i)
            {
                var delta = noteA[i] - noteB[i];
                Assert.IsTrue(Mathf.Abs((float)delta) < 0.005f, string.Format("[タイミングが同じこと] {0} ({1})", i, delta));
            }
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
