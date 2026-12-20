namespace OmochayaTests
{
    using System.Collections;
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Omochaya;
    using Omochaya.HiddenStory;

    public class StoryTaskLifecycleTests : StoryTestBase
    {
        static async Story.Task PureStaticPoolChildTask(int frames)
        {
            for (int i = 0; i < frames; i++) { await Story.Yield; }
        }

        static async Story.Task PureStaticPoolRunnerTask()
        {
            // Story.Update() 内で初回の子タスク生成・await を走らせる
            await Story.Yield;
            await PureStaticPoolChildTask(1);
            await PureStaticPoolChildTask(1);
        }

        static async Story.Task<int> RefStockChildTask(object marker, int value)
        {
            await Story.Yield;
            return marker != null ? value : 0;
        }

        // ------------------------------------------------------------------------
        // コルーチンとの比較・基本起動・定常ゼロアロケーションテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_コルーチンとの比較()
        {
            // StoryMain / StorySub は参照型(List<int>)を引数に持つため Stock 管理となる。
            // 定常状態でのゼロアロケーションを検証するため、未開始生成→即Stopで1ノードだけStockに蓄えておく。
            StoryMain(null).Stop();
            StorySub(null).Stop();

            var coroutineNote = new List<int>(1024);
            var storyNote = new List<int>(1024);

            var coroutineTask = CoroutineMain(coroutineNote);
            var storyTask = StoryMain(storyNote);

            storyTask.Keep();

            yield return new WaitForSeconds(0.1f);

            this.owner.StartCoroutine(coroutineTask);
            storyTask.Start(this.owner);

            yield return new WaitForSeconds(0.5f);

            this.owner.StopCoroutine(coroutineTask);
            storyTask.Stop();

            yield return new WaitForSeconds(0.1f);

            Utils.Result(coroutineNote, storyNote);
            Utils.LogGCAlloc();

            IEnumerator CoroutineMain(List<int> note)
            {
                Utils.Take(note);
                yield return null;

                Utils.Take(note);
                yield return CoroutineSub(note).GetEnumerator();

                Utils.Take(note);
                foreach (var _ in CoroutineSub(note))
                {
                    yield return null;
                    Utils.Take(note);
                }

                Utils.Take(note);
                while (true)
                {
                    yield return null;
                    Utils.Take(note);
                }
            }

            async Story.Task StoryMain(List<int> note)
            {
                Utils.Take(note);
                await Story.Yield;

                Utils.Take(note);
                await StorySub(note);

                Utils.Take(note);
                foreach (var _ in StorySub(note))
                {
                    await Story.Yield;
                    Utils.Take(note);
                }

                Utils.Take(note);
                while (true)
                {
                    await Story.Yield;
                    Utils.Take(note);
                }
            }

            IEnumerable CoroutineSub(List<int> note)
            {
                Utils.Take(note);
                yield return null;
                Utils.Take(note);
                yield return null;
                Utils.Take(note);
            }

            async Story.Task StorySub(List<int> note)
            {
                Utils.Take(note);
                await Story.Yield;
                Utils.Take(note);
                await Story.Yield;
                Utils.Take(note);
            }
        }

        [UnityTest]
        public IEnumerator Task_Pool管理タスクとStock管理タスクの定常ゼロアロケーションが機能すること()
        {
            // 1. Pool管理（参照を含まない純粋値型 static タスク）：WarmupMode により初回実行から 0 B であること
            using (Story.WarmupMode())
            {
                PureStaticPoolChildTask(0).Warmup();
            }

            Utils.GCAlloc = 0;
            var poolRunner = PureStaticPoolRunnerTask();
            poolRunner.Start(this.owner);
            while (poolRunner.IsValid) { yield return null; }

            Utils.LogGCAlloc();

            // 2. Stock管理（参照を含むタスクおよび戻り値 Task<int>）：1回目でオンデマンド確保された後、2回目以降の定常状態で 0 B であること
            var marker = new object();
            var sum = 0;

            var warmupStockRunner = StockRunnerTask();
            warmupStockRunner.Start(this.owner);
            while (warmupStockRunner.IsValid) { yield return null; }

            // ピーク分のノードが Stock に返却された定常状態から計測開始
            Utils.GCAlloc = 0;

            var steadyStockRunner = StockRunnerTask();
            steadyStockRunner.Start(this.owner);
            while (steadyStockRunner.IsValid) { yield return null; }

            Assert.AreEqual(60, sum);
            Utils.LogGCAlloc();

            async Story.Task StockRunnerTask()
            {
                await Story.Yield; // Story.Update() 内で動的に子タスクを生成・await する
                sum += await RefStockChildTask(marker, 10);
                sum += await RefStockChildTask(marker, 20);
            }
        }

        [UnityTest]
        public IEnumerator Task_オーナーを指定せずに開始できないこと()
        {
            var task = SimpleTask();

            Utils.ExpectAssert(Messages.Exceptions.OwnerNotSet, () => {
                task.Start();
            });
            yield return null;
            task.Stop();

            yield return null;
            Utils.LogGCAlloc();

            async Story.Task SimpleTask()
            {
                await Story.Yield;
            }
        }

        [UnityTest]
        public IEnumerator Task_Start拡張メソッドによる差し替えで旧タスクのStop完了後に新タスクが開始すること()
        {
            var order = new List<string>(4);
            Story.Task current = default;

            current.Start(this.owner, FirstTask());
            Assert.AreEqual(1, order.Count);
            Assert.AreEqual("FirstStart", order[0]);

            yield return null;

            // 差し替え：旧タスクの finally が走ってから新タスクの初回同期処理が走るべき
            current.Start(this.owner, SecondTask());

            Assert.AreEqual(3, order.Count);
            Assert.AreEqual("FirstFinally", order[1], "新タスク開始より先に旧タスクのfinallyが実行されるべき");
            Assert.AreEqual("SecondStart", order[2], "旧タスク停止後に新タスクの初回同期処理が実行されるべき");

            current.Stop();

            async Story.Task FirstTask()
            {
                order.Add("FirstStart");
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    order.Add("FirstFinally");
                }
            }

            async Story.Task SecondTask()
            {
                order.Add("SecondStart");
                while (true) { await Story.Yield; }
            }
        }

        // ------------------------------------------------------------------------
        // プール・ID（世代管理）・再利用時の初期化整合性テスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_完了後にIDが無効になること()
        {
            var task = SimpleTask();
            Assert.IsTrue(task.IsValid, "生成直後はタスクが有効であるべき");

            task.Start(this.owner);
            yield return null;

            Assert.IsFalse(task.IsValid, "実行が完了したタスクはプールに返却され、自動的に無効になるべき");
            Utils.LogGCAlloc();

            async Story.Task SimpleTask()
            {
                await Story.Yield;
            }
        }

        [UnityTest]
        public IEnumerator Task_解放済みタスクに対する操作のフェイルセーフが仕様通り機能すること()
        {
            var caller = EmptyTask();
            caller.Keep();

            var task = EmptyTask();
            task.Stop();

            Assert.IsFalse(task.IsValid, "Stopを呼んだ後は無効になるべき");

            // 終了後も許容される操作
            Assert.DoesNotThrow(() => task.Stop(), "解放済みタスクの二重Stopは安全に無視されるべき");
            Assert.DoesNotThrow(() => task.MoveNext(), "解放済みタスクのMoveNextは例外を出さず安全に無視されるべき");
            Assert.IsFalse(task.MoveNext(), "解放済みタスクのMoveNextは状態を進めずfalseを返すこと");

            // 終了後は禁止される操作
            Utils.ExpectError(Messages.Exceptions.CannotOperateInvalidTask);
            task.Keep();

            Utils.ExpectError(Messages.Exceptions.CannotOperateInvalidTask);
            task.By(caller);

            Utils.ExpectError(Messages.Exceptions.CannotOperateInvalidTask);
            task.SetOwner(this.owner);

            Utils.ExpectError(Messages.Exceptions.CannotOperateInvalidTask);
            Utils.ExpectException(Messages.Exceptions.CannotOperateInvalidTask);
            task.Start(this.owner);

            caller.Stop();
            Utils.LogGCAlloc();
            yield return null;

            async Story.Task EmptyTask() { await Story.Void; }
        }

        [UnityTest]
        public IEnumerator Task_大量生成と解放で世代管理とフラグ初期化が正しく機能すること()
        {
            var oldTasks = new List<Story.Task>(2000);
            var completedCount = 0;

            for (int i = 0; i < 2000; i++)
            {
                var t = ReusableTask();
                if ((i & 1) == 0) { t.Keep(); } // 半分に IsPinned を立てておく
                oldTasks.Add(t);
            }

            // 全て Stop して WillCancel 等を経由させつつ返却
            foreach (var t in oldTasks)
            {
                t.Stop();
                Assert.IsFalse(t.IsValid, "解放されたタスクは直ちに無効になるべき");
            }

            // 再割り当て
            var newTasks = new List<Story.Task>(2000);
            for (int i = 0; i < 2000; i++)
            {
                newTasks.Add(ReusableTask());
            }

            foreach (var t in oldTasks)
            {
                Assert.IsFalse(t.IsValid, "同じインデックスが再利用されても世代(Age)が古いため無効判定になること");
            }

            // 再利用されたスロットに前回の WillCancel / IsPinned 等が残留せず正常完走できること
            foreach (var t in newTasks)
            {
                t.Start(this.owner);
            }

            yield return null;

            Assert.AreEqual(2000, completedCount, "再利用スロットの全タスクが前回の状態に汚染されず完走するべき");
            Utils.LogGCAlloc();

            async Story.Task ReusableTask()
            {
                await Story.Yield;
                completedCount++;
            }
        }

        // ------------------------------------------------------------------------
        // 手動タスク（Keep / By / MoveNext / foreach）と未回収結果の破棄テスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_タスク外で生成し放置された手動タスクは次フレームに自動破棄され_Keepで維持されること()
        {
            var unkeptStarted = false;
            var keptCompleted = false;

            var unkept = UnkeptTask();
            var kept = KeptTask();
            kept.Keep();

            Assert.IsTrue(unkept.IsValid);
            Assert.IsTrue(kept.IsValid);

            // 1フレーム経過で manualBand.Compact() が走る
            yield return null;

            Assert.IsFalse(unkept.IsValid, "オーナーもKeepもないタスク外生成タスクは次フレームに自動破棄されるべき");
            Assert.IsFalse(unkeptStarted, "一度も開始されずに破棄されたタスクの中身は実行されないべき");
            Assert.IsTrue(kept.IsValid, "Keepしたタスクはフレームをまたいでも維持されるべき");

            // Keepされたタスクを開始して完走できること
            kept.Start(this.owner);
            yield return null;

            Assert.IsTrue(keptCompleted, "Keep後にStartしたタスクが正常に完了するべき");
            Assert.IsFalse(kept.IsValid);
            Utils.LogGCAlloc();

            async Story.Task UnkeptTask()
            {
                unkeptStarted = true;
                await Story.Yield;
            }

            async Story.Task KeptTask()
            {
                await Story.Yield;
                keptCompleted = true;
            }
        }

        [UnityTest]
        public IEnumerator Task_手動タスクのBy指定で親タスクの終了に連動して自動キャンセルされること()
        {
            var manualFinallyCalled = false;

            var caller = CallerTask();
            caller.Start(this.owner);

            var manual = ManualSubTask();
            manual.By(caller);

            // タスク外から1ステップだけ進めて IsStarted = true（tryブロック突入済み）にしておく
            Assert.IsTrue(manual.MoveNext());

            yield return null;
            Assert.IsTrue(manual.IsValid, "Callerが生存中は手動タスクも維持されるべき");

            // Caller を停止させ、次フレームの Compact() で連動キャンセルされることを確認
            caller.Stop();
            yield return null;

            Assert.IsFalse(manual.IsValid, "Byで紐付けたCallerが終了したら次フレームで自動解放されるべき");
            Assert.IsTrue(manualFinallyCalled, "既に開始済みの手動タスクが連動解放された際はfinallyが実行されるべき");

            async Story.Task CallerTask()
            {
                while (true) { await Story.Yield; }
            }

            async Story.Task ManualSubTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    manualFinallyCalled = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_foreachによる手動実行でbreak中断した際に即座にStopされfinallyが実行されること()
        {
            var step = 0;
            var finallyCalled = false;

            var manual = IterTask().At(this.owner);

            foreach (var _ in manual)
            {
                if (step == 2)
                {
                    break; // Dispose() 経由で即座に Stop() されるはず
                }
                yield return null;
            }

            Assert.AreEqual(2, step);
            Assert.IsTrue(finallyCalled, "foreachをbreakで抜けた瞬間にDispose経由でfinallyが実行されるべき");
            Assert.IsFalse(manual.IsValid, "Dispose後はタスクが解放されているべき");
            Utils.LogGCAlloc();

            async Story.Task IterTask()
            {
                Story.TaskCancelMode = Story.CancelMode.Safe;
                try
                {
                    step = 1;
                    await Story.Yield;
                    step = 2;
                    await Story.Yield;
                    step = 3;
                }
                finally
                {
                    finallyCalled = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_戻り値ありTaskをawaitせずStartやMoveNextで完走させても結果が残留しないこと()
        {
            // 1. 即完了する Task<int> を Start
            var immediateTask = ImmediateResultTask();
            Assert.IsFalse(immediateTask.Start(this.owner));

            // 2. 非同期完了する Task<int> を Start
            var asyncStartedTask = AsyncResultTask(10);
            Assert.IsTrue(asyncStartedTask.Start(this.owner));
            yield return null;
            Assert.IsFalse(asyncStartedTask.IsValid);

            // 3. 非同期完了する Task<int> を手動 MoveNext で完走
            var manualTask = AsyncResultTask(20);
            manualTask.Keep();
            Assert.IsTrue(manualTask.MoveNext());
            Assert.IsFalse(manualTask.MoveNext()); // 完了（GetResult -> CaptureResult で破棄されるはず）

            // 4. 直後に通常の Task<int> を await しても未回収結果のアサートが出ず正常な値を受け取れること
            var received = 0;
            var verifyTask = VerifyParentTask();
            verifyTask.Start(this.owner);
            yield return null;

            Assert.AreEqual(99, received, "直前の未await結果に汚染されず正しい戻り値を受け取れるべき");

            async Story.Task<int> ImmediateResultTask()
            {
                await Story.Void;
                return 1;
            }

            async Story.Task<int> AsyncResultTask(int value)
            {
                await Story.Yield;
                return value;
            }

            async Story.Task VerifyParentTask()
            {
                received = await AsyncResultTask(99);
            }
        }

        // ------------------------------------------------------------------------
        // オーナー継承・指定（At / Story.At / RunningOwner）のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_await時に子タスクのオーナーを指定できRunningOwnerも一致すること()
        {
            var state = 0;
            var ownerMatches = true;

            var tempObjA = new GameObject("TempOwnerA");
            var tempOwnerA = tempObjA.AddComponent<Story.Behaviour>();
            var tempObjB = new GameObject("TempOwnerB");
            var tempOwnerB = tempObjB.AddComponent<Story.Behaviour>();
            var tempObjC = new GameObject("TempOwnerC");
            var tempOwnerC = tempObjC.AddComponent<TempOwner>();

            var parentTask = ParentTask(tempOwnerA, tempOwnerB, tempOwnerC);
            parentTask.Start(this.owner);

            yield return null;
            UnityEngine.Object.Destroy(tempObjA);

            yield return null;
            yield return null;
            Assert.AreEqual(1, state, "引数なしの子タスクが終了していること");

            UnityEngine.Object.Destroy(tempObjB);

            yield return null;
            yield return null;
            Assert.AreEqual(2, state, "戻り値ありの子タスクが終了していること");

            UnityEngine.Object.Destroy(tempObjC);

            yield return null;
            Assert.AreEqual(3, state, "Story.Atで指定した子タスクが終了していること");
            Assert.IsTrue(ownerMatches && tempOwnerC.OwnerMatched, "各実行コンテキストでのRunningOwnerが指定オーナーと一致していること");

            // ※ Safeモードでのオーナー破棄キャンセルは例外スローを伴うため LogGCAlloc 対象外

            async Story.Task ParentTask(Story.Behaviour ownerA, Story.Behaviour ownerB, TempOwner ownerC)
            {
                ownerMatches &= ReferenceEquals(this.owner, Story.RunningOwner);
                state = 0;
                await ChildTaskA(ownerA).At(ownerA);
                ownerMatches &= ReferenceEquals(this.owner, Story.RunningOwner);
                state = 1;
                await ChildTaskB(ownerB).At(ownerB);
                state = 2;
                await ownerC.Task();
                state = 3;
            }

            async Story.Task ChildTaskA(Component expected)
            {
                ownerMatches &= ReferenceEquals(expected, Story.RunningOwner);
                await Story.WaitTime(10f);
            }

            async Story.Task<int> ChildTaskB(Component expected)
            {
                ownerMatches &= ReferenceEquals(expected, Story.RunningOwner);
                await Story.WaitTime(10f);
                return 0;
            }
        }

        class TempOwner : Story.Behaviour
        {
            public bool OwnerMatched;

            public async Story.Task Task()
            {
                Story.At(this);
                this.OwnerMatched = ReferenceEquals(this, Story.RunningOwner);
                await Story.WaitTime(10f);
            }
        }

        // ------------------------------------------------------------------------
        // 実行バンド・タイミング・一時停止・Void・Extra・プールのテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_指定した実行バンド_Late_Fixed_で正確に再開されること()
        {
            var executionStep = 0;
            var task = BandTestTask();

            task.Start(this.owner);
            Assert.AreEqual(1, executionStep, "Start直後に最初のawaitまで同期的に実行されるべき");

            yield return new WaitForEndOfFrame();
            Assert.AreEqual(2, executionStep, "LateUpdateが経過したので、YieldFixedの待機まで進んでいるべき");

            yield return new WaitForFixedUpdate();
            Assert.AreEqual(3, executionStep, "FixedUpdateが経過したので、最後まで完了しているべき");

            Utils.LogGCAlloc();

            async Story.Task BandTestTask()
            {
                executionStep = 1;
                await Story.YieldLate;

                executionStep = 2;
                await Story.YieldFixed;

                executionStep = 3;
            }
        }

        [UnityTest]
        public IEnumerator Task_子タスクでバンド移動した場合は子完了後も移動先バンドを維持すること()
        {
            // ChildMoveToLate は外部変数をキャプチャしないため Pool 管理（WarmupMode が有効）
            using (Story.WarmupMode())
            {
                ChildMoveToLate().Warmup();
            }

            var step = 0;
            var startFrame = Time.frameCount;
            var resumedFrame = -1;

            var task = ParentTask();
            task.Start(this.owner);

            // 同フレームの LateUpdate 通過後に確認
            yield return new WaitForEndOfFrame();
            Assert.AreEqual(1, step, "子タスク完了直後に同フレームのLateUpdate内で親が再開されるべき");
            Assert.AreEqual(startFrame, resumedFrame);

            // 次フレームの Update 直後（LateUpdate 前）に確認
            yield return null;
            Assert.AreEqual(1, step, "元のUpdateバンドには勝手に戻らず、Update時点ではまだ再開していないべき");

            // 次フレームの LateUpdate 通過後に確認
            yield return new WaitForEndOfFrame();
            Assert.AreEqual(2, step, "移動先のLateUpdateバンドのまま再開・完了するべき");

            Utils.LogGCAlloc();

            async Story.Task ParentTask()
            {
                await ChildMoveToLate();
                resumedFrame = Time.frameCount;
                step = 1;
                await Story.YieldSame;
                step = 2;
            }

            async Story.Task ChildMoveToLate()
            {
                await Story.YieldLate;
            }
        }

        [UnityTest]
        public IEnumerator Task_指定した実行バンドが変更されずに再開されること()
        {
            var executionStep = 0;

            // SubStory はローカル変数(executionStep)をキャプチャするため Stock 管理となる。
            // FixedUpdate 内での初回生成を定常状態（再利用）にするため、未開始生成→即Stopで1ノード蓄えておく。
            SubStory().Stop();

            var fixedDeltaTime = Time.fixedDeltaTime;
            Time.fixedDeltaTime = 0.1f;

            try
            {
                var task = RootStory();
                task.Start(this.owner);
                this.owner.StartCoroutine(RootCoroutine());

                while (task.IsValid) { yield return null; }
            }
            finally
            {
                Time.fixedDeltaTime = fixedDeltaTime;
            }

            Utils.LogGCAlloc();

            async Story.Task RootStory()
            {
                executionStep++;
                await Story.YieldFixed;
                await SubStory();

                executionStep++;
                await Story.YieldLate;
                await SubStory();

                executionStep++;
                await Story.Yield;
                await SubStory();

                executionStep++;
                await Story.YieldFixed;
                var sub = SubStory();
                sub.Start();
                while (sub.IsValid) { await Story.Yield; }
            }

            async Story.Task SubStory()
            {
                executionStep++;
                await Story.YieldSame;

                executionStep++;
                await Story.YieldSame;
            }

            IEnumerator RootCoroutine()
            {
                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForFixedUpdate();
                yield return FixedCoroutine();

                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForEndOfFrame();
                yield return LateCoroutine();

                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return null;
                yield return MainCoroutine();

                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForFixedUpdate();
                this.owner.StartCoroutine(FixedCoroutineB());
            }

            IEnumerator FixedCoroutine()
            {
                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForFixedUpdate();

                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForFixedUpdate();
            }

            IEnumerator LateCoroutine()
            {
                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForEndOfFrame();

                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForEndOfFrame();
            }

            IEnumerator MainCoroutine()
            {
                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return null;

                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return null;
            }

            IEnumerator FixedCoroutineB()
            {
                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForFixedUpdate();

                executionStep--;
                Assert.AreEqual(0, executionStep);
                yield return new WaitForFixedUpdate();
            }
        }

        [UnityTest]
        public IEnumerator Task_オーナーが非アクティブになるとタスクが一時停止し_アクティブで再開されること()
        {
            var step = 0;
            var task = PauseTestTask();
            task.Start(this.owner);

            Assert.AreEqual(1, step);
            yield return null;
            Assert.AreEqual(2, step);

            this.owner.enabled = false;

            for (var i = 0; i < 5; i++) { yield return null; }
            Assert.AreEqual(2, step, "オーナーが非アクティブの間はタスクが進行しないべき");

            this.owner.enabled = true;
            yield return null;
            Assert.AreEqual(3, step, "オーナーがアクティブに戻るとタスクが再開されるべき");

            Utils.LogGCAlloc();

            async Story.Task PauseTestTask()
            {
                step = 1;
                await Story.Yield;
                step = 2;
                await Story.Yield;
                step = 3;
            }
        }

        [UnityTest]
        public IEnumerator Task_Voidをawaitしてもフレームを消費しないこと()
        {
            var startFrame = Time.frameCount;
            var endFrame = 0;

            var task = VoidTask();
            task.Start(this.owner);

            Assert.AreEqual(startFrame, endFrame, "Story.VoidのawaitはStart時点で同フレーム内に即完了するべき");
            Assert.IsFalse(task.IsValid);

            yield return null;
            Utils.LogGCAlloc();

            async Story.Task VoidTask()
            {
                await Story.Void;
                endFrame = Time.frameCount;
            }
        }

        [UnityTest]
        public IEnumerator Task_Extra領域にタスク内外からデータを保存し取得できること()
        {
            var observedInTask = 0;
            var task = ExtraTestTask();

            task.SetExtra(new TestExtraData { Value = 42 });
            Assert.AreEqual(42, task.GetExtra<TestExtraData>().Value);

            task.Start(this.owner);
            Assert.AreEqual(42, observedInTask, "タスク内からStory.GetExtraで同じデータを参照できるべき");
            Assert.AreEqual(100, task.GetExtra<TestExtraData>().Value, "タスク内での書き換えが外部からも参照できるべき");

            yield return null;
            Assert.IsFalse(task.IsValid);
            Utils.LogGCAlloc();

            async Story.Task ExtraTestTask()
            {
                observedInTask = Story.GetExtra<TestExtraData>().Value;
                Story.GetExtra<TestExtraData>().Value = 100;
                await Story.Yield;
            }
        }

        struct TestExtraData
        {
            public int Value;
        }

        [UnityTest]
        public IEnumerator Task_WorstCountが1フレーム内の生成スパイクを正確に記録すること()
        {
            var tasks = new List<Story.Task>(50);

            for (int i = 0; i < 50; i++)
            {
                var t = SpikeTask();
                t.Start(this.owner);
                tasks.Add(t);
            }

#if (OMOCHAYA_DEBUG && !OMOCHAYA_NO_DEBUG) || UNITY_EDITOR
            var monitors = Omochaya.HiddenPiece.IPieceMonitorForDebug.Monitors;
            if (0 < monitors.Count)
            {
                var monitor = monitors.Find(m => m != null && m.PieceName.Contains("SpikeTask"));
                Assert.IsNotNull(monitor, "対象のプールモニターが見つかること");
                Assert.IsTrue(monitor.WorstCount >= 50, $"WorstCountは瞬間的なスパイク数(50)を記録しているべき 実測: {monitor.WorstCount}");
            }
#endif

            foreach (var t in tasks) { t.Stop(); }
            Utils.LogGCAlloc();
            yield return null;

            async Story.Task SpikeTask()
            {
                await Story.WarmupByAwait(100);
                await Story.Yield;
            }
        }

        [Test]
        public void Task_WarmupMode_ネストしたスコープの整合性テスト()
        {
            using (var scope1 = Story.WarmupMode())
            {
                using (var scope2 = Story.WarmupMode())
                {
                    Assert.AreSame(scope2, StoryWarmupper.Shared, "内側のスコープが有効であるべき");
                }
                Assert.AreSame(scope1, StoryWarmupper.Shared, "外側のスコープに正しく復元されるべき");
            }
            Assert.IsNull(StoryWarmupper.Shared, "すべてのスコープ終了後は無効であるべき");
        }

        [UnityTest]
        public IEnumerator Task_SetOwnerとByの併用でCaller終了とOwner破棄の両方に連動すること()
        {
            var subOwnerObj1 = new GameObject("SubOwner1");
            var subOwner1 = subOwnerObj1.AddComponent<Story.Behaviour>();
            var subOwnerObj2 = new GameObject("SubOwner2");
            var subOwner2 = subOwnerObj2.AddComponent<Story.Behaviour>();

            // 1. SetOwner + By：Caller が終了すると、subOwner1 が生存していても連動キャンセルされること
            var caller1 = InfiniteTask();
            caller1.Start(this.owner);

            var task1 = InfiniteTask().By(caller1).SetOwner(subOwner1);
            task1.MoveNext();
            Assert.IsTrue(task1.IsValid);

            caller1.Stop();
            yield return null;
            Assert.IsFalse(task1.IsValid, "SetOwnerはCaller紐付けを維持するため、Caller終了時に連動キャンセルされるべき");

            // 2. SetOwner + By：Caller が生存中でも、subOwner2 が破棄されると連動キャンセルされること
            var caller2 = InfiniteTask();
            caller2.Start(this.owner);

            var task2 = InfiniteTask().By(caller2).SetOwner(subOwner2);
            task2.MoveNext();
            Assert.IsTrue(task2.IsValid);

            Object.Destroy(subOwnerObj2);
            yield return null;
            Assert.IsFalse(task2.IsValid, "SetOwnerで指定したOwner破棄時にも連動キャンセルされるべき");

            caller2.Stop();
            Object.DestroyImmediate(subOwnerObj1);

            async Story.Task InfiniteTask()
            {
                while (true) { await Story.Yield; }
            }
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Task_Customで追加したカスタムバンドがYieldNoとBandUpdateで駆動されること()
        {
            // 一旦マネージャをリセットし、カスタムバンド(bandNo = 3)を含む4バンド構成で初期化
            StoryTestRunner.Dispose();
            Piece.DomainReloadResetter.ResetAll();
            Story.Custom(bandCount: 4, taskCount: 64);

            try
            {
                var step = 0;
                var task = CustomBandTask();
                task.Start(this.owner);

                Assert.AreEqual(1, step);
                Assert.IsTrue(task.IsValid);

                // 標準の Story.Update では bandNo=3 のタスクは進まない
                Story.Update();
                Assert.AreEqual(1, step, "標準のUpdateではカスタムバンド(3)のタスクは進行しないべき");

                // BandUpdate(3) を呼ぶと進行して完了する
                Story.BandUpdate(3);
                Assert.AreEqual(2, step, "BandUpdate(3)によってカスタムバンドのタスクが再開・完了するべき");
                Assert.IsFalse(task.IsValid);
                yield return null;

                async Story.Task CustomBandTask()
                {
                    step = 1;
                    await Story.YieldNo(3);
                    step = 2;
                }
            }
            finally
            {
                // 後続テストのために標準のランナー構成へ復元
                Piece.DomainReloadResetter.ResetAll();
                StoryTestRunner.Require();
            }
        }
#endif

#if UNITY_EDITOR
        [Test]
        public void Task_BandUpdateの未初期化ガードと範囲境界アサートが機能すること()
        {
            StoryTestRunner.Dispose();
            Piece.DomainReloadResetter.ResetAll();
            try
            {
                // 未初期化状態で呼んでも NullReferenceException が出ないこと
                Assert.DoesNotThrow(() =>
                {
                    Story.LateUpdate();
                    Story.FixedUpdate();
                });

                var band0Msg = System.Text.RegularExpressions.Regex.Escape(
                    string.Format(Messages.Exceptions.NotSupportedBandUpdate, 0));
                Utils.ExpectAssert(band0Msg, () => Story.BandUpdate(0));

#if !OMOCHAYA_NO_DEBUG && !OMOCHAYA_FULL_TUNE
                // 3バンドで初期化後、範囲外 bandNo = 3 を弾くこと
                // ※ StoryManager.BandUpdate のメッセージ定数を InvalidBandCount 以外にした場合は合わせてください
                Story.Warmup(64);
                var outOfRangeMsg = System.Text.RegularExpressions.Regex.Escape(
                    string.Format(Messages.Exceptions.InvalidBandCount, 3));
                Utils.ExpectAssert(outOfRangeMsg, () => Story.BandUpdate(3));
#endif
            }
            finally
            {
                Piece.DomainReloadResetter.ResetAll();
                StoryTestRunner.Require();
            }
        }
#endif

#if UNITY_EDITOR && !OMOCHAYA_NO_DEBUG
        [Test]
        public void Task_StoryDevToStringが無効および再利用済みタスクで例外を起こさず6カラムを維持すること()
        {
            // 1. 未初期化状態の default(Story.Task).ToString()
            StoryTestRunner.Dispose();
            Piece.DomainReloadResetter.ResetAll();
            try
            {
                string emptyStr = null;
                Assert.DoesNotThrow(() => emptyStr = default(Story.Task).ToString());
                Assert.AreEqual(6, emptyStr.Split('|').Length, $"6カラム形式を維持すべき: {emptyStr}");
                StringAssert.Contains("INVALID Task", emptyStr);
            }
            finally
            {
                Piece.DomainReloadResetter.ResetAll();
                StoryTestRunner.Require();
            }

            // 2. 解放後に別タスクへ再利用された旧ハンドルの ToString()
            var oldTask = OldTargetTask();
            oldTask.Stop();
            var newTask = NewTargetTask();
            try
            {
                Assert.AreEqual(oldTask.Id.Index, newTask.Id.Index, "同一スロットが再利用されている前提");

                var oldStr = oldTask.ToString();
                Assert.AreEqual(6, oldStr.Split('|').Length, $"6カラム形式を維持すべき: {oldStr}");
                StringAssert.Contains("INVALID Task", oldStr);
                Assert.IsFalse(oldStr.Contains("NewTargetTask"), $"再利用先の新タスク名を出してはいけない: {oldStr}");
            }
            finally
            {
                newTask.Stop();
            }

            async Story.Task OldTargetTask() { await Story.Yield; }
            async Story.Task NewTargetTask() { await Story.Yield; }
        }
#endif

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
        [Test]
        public void Task_WarmupMode外でのWarmupが既確保プールを指定サイズまで拡張すること()
        {
            var t1 = ResizeTargetTask();
            t1.Stop(); // 初期拡張(16)を済ませる

            var t2 = ResizeTargetTask();
            try
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("割り当て済みのプールをリサイズ"));
                t2.Warmup(64);

                var monitor = Omochaya.HiddenPiece.IPieceMonitorForDebug.Monitors.Find(
                    m => m != null && m.PieceName.Contains("ResizeTargetTask"));
                Assert.IsNotNull(monitor);
                Assert.GreaterOrEqual(monitor.CapacityCount, 64);
            }
            finally
            {
                t2.Stop();
            }

            async Story.Task ResizeTargetTask() { await Story.Yield; }
        }
#endif

    }
}
