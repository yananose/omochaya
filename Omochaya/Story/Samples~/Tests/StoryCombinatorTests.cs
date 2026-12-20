namespace OmochayaTests
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine.TestTools;
    using Omochaya;
    using Time = UnityEngine.Time;

    public class StoryCombinatorTests : StoryTestBase
    {
        sealed class ConditionState
        {
            public bool Flag;
            public int Step;
        }

        struct PureValueData : IEquatable<PureValueData>
        {
            public int A;
            public float B;
            public bool Equals(PureValueData other) => this.A == other.A && this.B.Equals(other.B);
        }

        struct RefContainsData : IEquatable<RefContainsData>
        {
            public string Text;
            public int Count;
            public bool Equals(RefContainsData other) => this.Text == other.Text && this.Count == other.Count;
        }

        // ------------------------------------------------------------------------
        // 待機ユーティリティ（WaitFrame / WaitTime / WaitUntil / WaitWhile）のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_WaitFrameおよびWaitFrameHandleが指定フレーム数だけ待機すること()
        {
            var startFrame = Time.frameCount;
            var endFrameA = 0;
            var endFrameB = 0;

            var taskA = FrameTask();
            var taskB = HandleFrameTask();
            taskA.Start(this.owner);
            taskB.Start(this.owner);

            while (endFrameA == 0 || endFrameB == 0)
            {
                yield return null;
                if (Time.frameCount - startFrame > 12) { break; }
            }

            var waitedA = endFrameA - startFrame;
            var waitedB = endFrameB - startFrame;
            Assert.IsTrue(waitedA == 5 || waitedA == 6, $"WaitFrame(5)は指定フレーム数経過後に再開されるべき（実測: {waitedA}）");
            Assert.AreEqual(waitedA, waitedB, "WaitFrameとWaitFrameHandleは同じフレームで完了するべき");

            Utils.LogGCAlloc();

            async Story.Task FrameTask()
            {
                await Story.WaitFrame(5);
                endFrameA = Time.frameCount;
            }

            async Story.Task HandleFrameTask()
            {
                var handle = new Story.WaitFrameHandle(5);
                while (handle.IsBusy()) { await Story.Yield; }
                endFrameB = Time.frameCount;
            }
        }

        [UnityTest]
        public IEnumerator Task_WaitTimeが指定時間だけ待機すること()
        {
            var targetWaitTime = 0.1f;
            var startTime = Time.time;
            var endTime = 0f;

            var task = TimeTask();
            task.Start(this.owner);

            while (endTime == 0f)
            {
                yield return null;
                if (Time.time - startTime > 1.0f) { break; }
            }

            var duration = endTime - startTime;
            Assert.IsTrue(duration >= targetWaitTime && duration < targetWaitTime + 0.1f,
                $"WaitTime({targetWaitTime}f)は指定時間経過後に再開されるべき（実測: {duration}秒）");

            Utils.LogGCAlloc();

            async Story.Task TimeTask()
            {
                await Story.WaitTime(targetWaitTime);
                endTime = Time.time;
            }
        }

        [UnityTest]
        public IEnumerator Task_WaitTimeUnscaledがTimeScaleゼロでも指定時間だけ待機すること()
        {
            var originalTimeScale = Time.timeScale;
            var targetWaitTime = 0.1f;
            var startUnscaled = Time.unscaledTime;
            var startScaled = Time.time;
            var endUnscaled = 0f;

            Time.timeScale = 0f;
            try
            {
                var task = UnscaledTimeTask();
                task.Start(this.owner);

                while (endUnscaled == 0f)
                {
                    yield return null;
                    if (Time.unscaledTime - startUnscaled > 1.0f) { break; }
                }

                Assert.AreEqual(startScaled, Time.time, "Time.timeScale=0 のため通常時間は進んでいないべき");
                var duration = endUnscaled - startUnscaled;
                Assert.IsTrue(duration >= targetWaitTime && duration < targetWaitTime + 0.1f,
                    $"WaitTimeUnscaled({targetWaitTime}f)は非スケール時間で完了するべき（実測: {duration}秒）");
            }
            finally
            {
                Time.timeScale = originalTimeScale;
            }

            Utils.LogGCAlloc();

            async Story.Task UnscaledTimeTask()
            {
                await Story.WaitTimeUnscaled(targetWaitTime);
                endUnscaled = Time.unscaledTime;
            }
        }

        [UnityTest]
        public IEnumerator Task_WaitUntilとWaitWhileが条件変化までアロケーションなしで待機すること()
        {
            var state = new ConditionState { Flag = false };

            var untilTask = Story.WaitUntil(state, static s => s.Flag);
            untilTask.Start(this.owner);

            yield return null;
            yield return null;
            Assert.IsTrue(untilTask.IsValid, "条件がfalseの間はWaitUntilが継続しているべき");

            state.Flag = true;
            yield return null;
            Assert.IsFalse(untilTask.IsValid, "条件がtrueになるとWaitUntilが完了するべき");

            var whileTask = Story.WaitWhile(state, static s => s.Flag);
            whileTask.Start(this.owner);

            yield return null;
            yield return null;
            Assert.IsTrue(whileTask.IsValid, "条件がtrueの間はWaitWhileが継続しているべき");

            state.Flag = false;
            yield return null;
            Assert.IsFalse(whileTask.IsValid, "条件がfalseになるとWaitWhileが完了するべき");

            Utils.LogGCAlloc();
        }

        // ------------------------------------------------------------------------
        // With コンビネータ（並行待機）のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_Withコンビネータで先行完了順に関わらず両方の完了を待機すること()
        {
            var countAFirst = 0;
            var countBFirst = 0;
            var fallbackDone = false;

            // 1. Aが先に終わり、Bが後で終わるケース
            var with1 = StepTaskA(1).With(StepTaskA(3));
            with1.Start(this.owner);

            while (with1.IsValid) { yield return null; }
            Assert.AreEqual(2, countAFirst, "A先行完了時も両方完了するまで待機するべき");

            // 2. Bが先に終わり、Aが後で終わるケース
            var with2 = StepTaskB(3).With(StepTaskB(1));
            with2.Start(this.owner);

            while (with2.IsValid) { yield return null; }
            Assert.AreEqual(2, countBFirst, "B先行完了時も両方完了するまで待機するべき");

            // 3. 片方が無効タスク（default）の場合は有効なタスクがそのまま返ること
            Story.Task empty = default;
            var withFallback = empty.With(FallbackTask());
            withFallback.Start(this.owner);

            yield return null;
            Assert.IsTrue(fallbackDone, "無効タスクとのWithでも有効側のタスクが正常完走するべき");
            Assert.IsFalse(withFallback.IsValid);

            Utils.LogGCAlloc();

            async Story.Task StepTaskA(int frames)
            {
                for (int i = 0; i < frames; i++) { await Story.Yield; }
                countAFirst++;
            }

            async Story.Task StepTaskB(int frames)
            {
                for (int i = 0; i < frames; i++) { await Story.Yield; }
                countBFirst++;
            }

            async Story.Task FallbackTask()
            {
                await Story.Yield;
                fallbackDone = true;
            }
        }

        [UnityTest]
        public IEnumerator Task_Withコンビネータで一部がキャンセルされても他のタスクは道連れにされないこと()
        {
            var taskAFinally = false;
            var taskBCompleted = false;

            var taskA = TaskA();
            var taskB = TaskB();

            var withTask = taskA.With(taskB);
            withTask.Start(this.owner);

            yield return null;

            // TaskAだけを外部から強制キャンセル
            taskA.Stop();
            Assert.IsTrue(taskAFinally, "キャンセルされたTaskAのfinallyは実行されるべき");
            Assert.IsTrue(withTask.IsValid, "TaskBが残っているためWith全体はまだ継続中であるべき");

            while (withTask.IsValid) { yield return null; }

            Assert.IsTrue(taskBCompleted, "TaskAがキャンセルされてもTaskBは道連れにされず完走するべき");

            async Story.Task TaskA()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    taskAFinally = true;
                }
            }

            async Story.Task TaskB()
            {
                await Story.WaitFrame(3);
                taskBCompleted = true;
            }
        }

        [UnityTest]
        public IEnumerator Task_Withコンビネータで複数タスクを束ねた際の完走および親Stop時の連動解放が機能すること()
        {
            var completedCount = 0;
            var stopFinallyCount = 0;

            // 1. 4タスク並列の完走確認
            var multiWith = WaitFrames(1).With(WaitFrames(2), WaitFrames(3), WaitFrames(4));
            multiWith.Start(this.owner);

            while (multiWith.IsValid) { yield return null; }
            Assert.AreEqual(4, completedCount, "4つ全てのタスクが完了するまで待機するべき");

            // 2. With自体をStopした際に、By紐付けされた全子タスクがCompactで連動解放されること
            var c1 = InfiniteSubTask();
            var c2 = InfiniteSubTask();
            var c3 = InfiniteSubTask();
            var cancelWith = c1.With(c2, c3);
            cancelWith.Start(this.owner);

            yield return null;
            cancelWith.Stop();
            Assert.IsFalse(cancelWith.IsValid);

            // 次フレームの manualBand.Compact() で子タスクが連動キャンセルされる
            yield return null;
            Assert.AreEqual(3, stopFinallyCount, "親のWithが停止したら全子タスクも連動キャンセルされfinallyが呼ばれるべき");
            Assert.IsFalse(c1.IsValid);
            Assert.IsFalse(c2.IsValid);
            Assert.IsFalse(c3.IsValid);

            async Story.Task WaitFrames(int frames)
            {
                for (int i = 0; i < frames; i++) { await Story.Yield; }
                completedCount++;
            }

            async Story.Task InfiniteSubTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    stopFinallyCount++;
                }
            }
        }

        // ------------------------------------------------------------------------
        // Until / Timeout コンビネータ（競争待機：戻り値なし）のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_Untilコンビネータで1つが正常完了すると敗者のタスクは即座にStopされfinallyが実行されること()
        {
            var loser1Finally = false;
            var loser2Finally = false;

            var winner = WinnerTask();
            var loser1 = LoserTask1();
            var loser2 = LoserTask2();

            var untilTask = winner.Until(loser1, loser2);
            untilTask.Start(this.owner);

            while (untilTask.IsValid) { yield return null; }

            Assert.IsFalse(winner.IsValid);
            Assert.IsFalse(loser1.IsValid);
            Assert.IsFalse(loser2.IsValid);
            Assert.IsTrue(loser1Finally, "勝者決定時に敗者1のfinallyが実行されているべき");
            Assert.IsTrue(loser2Finally, "勝者決定時に敗者2のfinallyが実行されているべき");

            async Story.Task WinnerTask()
            {
                await Story.WaitFrame(2);
            }

            async Story.Task LoserTask1()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    loser1Finally = true;
                }
            }

            async Story.Task LoserTask2()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    loser2Finally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_Untilコンビネータで片方がキャンセル脱落しても残りのタスクは継続し正常完走できること()
        {
            var survivorCompleted = false;
            var parentValidResult = false;

            var parent = ParentTask();
            parent.Start(this.owner);

            while (parent.IsValid) { yield return null; }

            Assert.IsTrue(survivorCompleted, "片方がBreak/Stopで脱落しても正常完了ではないため残りタスクは継続完走するべき");
            Assert.IsTrue(parentValidResult, "残りタスクが正常完走したためUntil全体のHasValidResultはtrueになるべき");

            async Story.Task ParentTask()
            {
                await EarlyBreakTask().Until(SurvivorTask());
                parentValidResult = Story.HasValidResult();
            }

            async Story.Task EarlyBreakTask()
            {
                await Story.Yield;
                await Story.Break;
            }

            async Story.Task SurvivorTask()
            {
                await Story.WaitFrame(3);
                survivorCompleted = true;
            }
        }

        [UnityTest]
        public IEnumerator Task_Untilコンビネータで全タスクがキャンセル脱落した場合はHasValidResultがfalseになること()
        {
            var parentResumed = false;
            var untilResultValid = true;

            var parent = ParentTask();
            parent.Start(this.owner);

            while (parent.IsValid) { yield return null; }

            Assert.IsTrue(parentResumed, "全タスク脱落後に親タスクが再開されるべき");
            Assert.IsFalse(untilResultValid, "勝者が1つもないまま全滅した場合はHasValidResultがfalseになるべき");

            async Story.Task ParentTask()
            {
                await BreakAtFrame(1).Until(BreakAtFrame(2));
                untilResultValid = Story.HasValidResult();
                parentResumed = true;
            }

            async Story.Task BreakAtFrame(int frames)
            {
                for (int i = 0; i < frames; i++) { await Story.Yield; }
                await Story.Break;
            }
        }

        [UnityTest]
        public IEnumerator Task_TimeoutおよびTimeoutUnscaledが指定時間でタスクをキャンセルすること()
        {
            var scaledFinally = false;
            var unscaledFinally = false;

            // 1. 通常 Timeout
            var scaledTask = ScaledInfiniteTask().Timeout(0.05f);
            scaledTask.Start(this.owner);

            var start = Time.realtimeSinceStartup;
            while (scaledTask.IsValid && Time.realtimeSinceStartup - start < 1.0f) { yield return null; }
            Assert.IsFalse(scaledTask.IsValid);
            Assert.IsTrue(scaledFinally, "Timeoutにより元タスクがキャンセルされfinallyが呼ばれるべき");

            // 2. TimeoutUnscaled (timeScale = 0 下でも動作すること)
            var originalTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            try
            {
                var unscaledTask = UnscaledInfiniteTask().TimeoutUnscaled(0.05f);
                unscaledTask.Start(this.owner);

                start = Time.realtimeSinceStartup;
                while (unscaledTask.IsValid && Time.realtimeSinceStartup - start < 1.0f) { yield return null; }
                Assert.IsFalse(unscaledTask.IsValid);
                Assert.IsTrue(unscaledFinally, "timeScale=0でもTimeoutUnscaledによりfinallyが呼ばれるべき");
            }
            finally
            {
                Time.timeScale = originalTimeScale;
            }

            async Story.Task ScaledInfiniteTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    scaledFinally = true;
                }
            }

            async Story.Task UnscaledInfiniteTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    unscaledFinally = true;
                }
            }
        }

        // ------------------------------------------------------------------------
        // Until<R> コンビネータ（競争待機：戻り値あり 全パターン）のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_UntilRで先に正常完了したタスクの結果が返却され敗者がキャンセルされること()
        {
            var received2 = string.Empty;
            var valid2 = false;
            var loser2Finally = false;

            var received3 = 0;
            var valid3 = false;
            var loser3Count = 0;

            var testTask = ExecuteTest();
            testTask.Start(this.owner);

            while (testTask.IsValid) { yield return null; }

            Assert.IsTrue(valid2);
            Assert.AreEqual("Winner", received2, "2タスク競争で先に完了したタスクの結果が返るべき");
            Assert.IsTrue(loser2Finally, "敗者タスクのfinallyが実行されているべき");

            Assert.IsTrue(valid3);
            Assert.AreEqual(200, received3, "3タスク競争で最短完了タスクの結果が返るべき");
            Assert.AreEqual(2, loser3Count, "残り2つの敗者タスクのfinallyが実行されているべき");

            async Story.Task ExecuteTest()
            {
                received2 = await SlowLoserStringTask().Until(FastWinnerStringTask());
                valid2 = Story.HasValidResult();

                received3 = await Story.Until(
                    SlowLoserIntTask(100),
                    FastWinnerIntTask(200),
                    SlowLoserIntTask(300));
                valid3 = Story.HasValidResult();
            }

            async Story.Task<string> FastWinnerStringTask()
            {
                await Story.WaitFrame(2);
                return "Winner";
            }

            async Story.Task<string> SlowLoserStringTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    loser2Finally = true;
                }
            }

            async Story.Task<int> FastWinnerIntTask(int val)
            {
                await Story.WaitFrame(2);
                return val;
            }

            async Story.Task<int> SlowLoserIntTask(int val)
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    loser3Count++;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_UntilRで先行タスクがキャンセル脱落しても残りのタスクが完走すればその結果を受け取れること()
        {
            var received = 0;
            var valid = false;

            var dropper = CandidateTask(10, 999); // Stopで途中脱落させる
            var survivor = CandidateTask(4, 42);  // 4フレーム後に完走

            var parent = ParentTask(dropper, survivor);
            parent.Start(this.owner);

            yield return null;

            // 片方を外部からキャンセル脱落させる
            dropper.Stop();

            while (parent.IsValid) { yield return null; }

            Assert.IsTrue(valid, "残りのタスクが正常完走したためHasValidResultはtrueであるべき");
            Assert.AreEqual(42, received, "生き残って完走した側の戻り値が取得できるべき");

            async Story.Task ParentTask(Story.Task<int> a, Story.Task<int> b)
            {
                received = await a.Until(b);
                valid = Story.HasValidResult();
            }

            async Story.Task<int> CandidateTask(int frames, int result)
            {
                for (int i = 0; i < frames; i++) { await Story.Yield; }
                return result;
            }
        }

        [UnityTest]
        public IEnumerator Task_UntilRで全タスクがキャンセル脱落した場合はdefaultが返りHasValidResultがfalseになること()
        {
            var received = "Initial";
            var valid = true;

            var parent = ParentTask();
            parent.Start(this.owner);

            while (parent.IsValid) { yield return null; }

            Assert.IsFalse(valid, "全候補がキャンセル脱落したためHasValidResultはfalseになるべき");
            Assert.IsNull(received, "失敗時はdefault値が返却されるべき");

            async Story.Task ParentTask()
            {
                received = await BreakResultTask(1).Until(BreakResultTask(2));
                valid = Story.HasValidResult();
            }

            async Story.Task<string> BreakResultTask(int frames)
            {
                for (int i = 0; i < frames; i++) { await Story.Yield; }
                await Story.Break;
                return "Never";
            }
        }

        [UnityTest]
        public IEnumerator Task_UntilR自体または親タスクがStopされた際に全子タスクが停止しハンドル汚染も起きないこと()
        {
            var childFinallyCount = 0;
            var nextReceived = -1;

            var c1 = InfiniteResultTask();
            var c2 = InfiniteResultTask();
            var untilTask = c1.Until(c2);
            var parent = ParentTask(untilTask);

            parent.Start(this.owner);
            yield return null;

            // 親ごと強制停止
            parent.Stop();
            Assert.IsFalse(parent.IsValid);
            Assert.IsFalse(untilTask.IsValid);

            // 次フレームの Compact で内部の UntilResult / 子タスクも全解放される
            yield return null;
            Assert.AreEqual(2, childFinallyCount, "親停止に伴い全候補タスクのfinallyが実行されるべき");
            Assert.IsFalse(c1.IsValid);
            Assert.IsFalse(c2.IsValid);

            // 直後に別の Until<int> を実行してもプールされた Handle<int> が健全に動作すること
            var verifyParent = VerifyNextUntilTask();
            verifyParent.Start(this.owner);
            while (verifyParent.IsValid) { yield return null; }

            Assert.AreEqual(77, nextReceived);

            async Story.Task ParentTask(Story.Task<int> u)
            {
                var _ = await u;
            }

            async Story.Task VerifyNextUntilTask()
            {
                nextReceived = await QuickResultTask(1, 77).Until(QuickResultTask(5, 88));
            }

            async Story.Task<int> InfiniteResultTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    childFinallyCount++;
                }
            }

            async Story.Task<int> QuickResultTask(int frames, int val)
            {
                for (int i = 0; i < frames; i++) { await Story.Yield; }
                return val;
            }
        }

        // ------------------------------------------------------------------------
        // Then コンビネータ（直列連結）のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_Thenコンビネータで先行タスク完了後に後続タスクおよびActionが順番に実行されること()
        {
            var log = new List<int>(4);
            var secondStarted = false;
            var state = new ConditionState { Step = 0 };

            var first = FirstTask();
            var second = SecondTask();

            var chain = first.Then(second).Then(state, static s => s.Step = 99);
            chain.Start(this.owner);

            // 1フレーム目：まだ first が実行中であり second は未開始であるべき
            yield return null;
            Assert.IsFalse(secondStarted, "先行タスク完了前は後続タスクが開始されないべき");
            Assert.AreEqual(0, state.Step);

            while (chain.IsValid) { yield return null; }

            Assert.AreEqual(4, log.Count);
            Assert.AreEqual(1, log[0]);
            Assert.AreEqual(2, log[1]);
            Assert.AreEqual(3, log[2]);
            Assert.AreEqual(4, log[3]);
            Assert.AreEqual(99, state.Step, "後続タスク完了後にThenのActionが実行されるべき");

            // 無効タスクに対する Then(args, action) も即実行されること
            Story.Task empty = default;
            var immediateChain = empty.Then(state, static s => s.Step = 100);
            immediateChain.Start(this.owner);
            Assert.AreEqual(100, state.Step);

            Utils.LogGCAlloc();

            async Story.Task FirstTask()
            {
                log.Add(1);
                await Story.WaitFrame(2);
                log.Add(2);
            }

            async Story.Task SecondTask()
            {
                secondStarted = true;
                log.Add(3);
                await Story.Yield;
                log.Add(4);
            }
        }

        // ------------------------------------------------------------------------
        // Piece.Ref.Handle<T> / Piece.Ref.Handle の再利用ゼロクリアテスト
        // ------------------------------------------------------------------------

        [Test]
        public void Handle_値型_参照含有構造体_クラス型の再利用時に前回の値がdefaultクリアされていること()
        {
            // 1. 純粋な値型 (Piece.Ref.Handle<PureValueData> / Piece.Ref.Handle)
            for (int i = 0; i < 16; i++)
            {
                using (var h = Piece.Ref.Handle<PureValueData>.Alloc())
                {
                    Assert.AreEqual(default(PureValueData), h.Get(), "再利用された値型ハンドルがdefault初期化されているべき");
                    h.Get() = new PureValueData { A = 123 + i, B = 4.5f };
                }

                var raw = Piece.Ref.Handle.Alloc<int>();
                Assert.AreEqual(0, raw.Get<int>(), "非ジェネリックHandle<int>の再利用時も0クリアされているべき");
                raw.Get<int>() = 999 + i;
                raw.Free();
            }

            // 2. 参照を含む構造体 (MonoNode / Stock 経路)
            for (int i = 0; i < 16; i++)
            {
                using (var h = Piece.Ref.Handle<RefContainsData>.Alloc())
                {
                    Assert.AreEqual(default(RefContainsData), h.Get(), "再利用された参照含有構造体ハンドルがdefault初期化されているべき");
                    h.Get() = new RefContainsData { Text = "Dirty", Count = 77 + i };
                }
            }

            // 3. クラス型（参照型）
            for (int i = 0; i < 16; i++)
            {
                using (var h = Piece.Ref.Handle<string>.Alloc())
                {
                    Assert.IsNull(h.Get(), "再利用された参照型ハンドルがnullクリアされているべき");
                    h.Get() = "Occupied";
                }

                var raw = Piece.Ref.Handle.Alloc<string>();
                Assert.IsNull(raw.Get<string>(), "非ジェネリックHandle<string>の再利用時もnullクリアされているべき");
                raw.Get<string>() = "OccupiedRaw";
                raw.Free();
            }
        }

        [UnityTest]
        public IEnumerator Task_3引数以上のWithにdefaultタスクが混ざってもエラーなく有効タスクが完走すること()
        {
            var doneCount = 0;
            Story.Task empty = default;
            var task = empty.With(DoneTask(), empty, DoneTask());
            task.Start(this.owner);

            while (task.IsValid) { yield return null; }
            Assert.AreEqual(2, doneCount);

            async Story.Task DoneTask()
            {
                await Story.Yield;
                doneCount++;
            }
        }

    }
}
