namespace OmochayaTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Omochaya;
    using Omochaya.HiddenStory;

    public class StoryTaskCancelTests : StoryTestBase
    {
        // ------------------------------------------------------------------------
        // 基本キャンセル（Stop / 未開始 / オーナー破棄 / 一時停止中）のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_Stopを呼ぶとキャンセルされfinallyブロックが実行されること()
        {
            var hasReachedFinally = false;
            var hasExecutedAfterYield = false;

            var task = CancelTestTask();
            task.Start(this.owner);

            task.Stop();

            yield return null;

            Assert.IsFalse(hasExecutedAfterYield, "キャンセルされたため、Yield以降の通常処理は実行されないべき");
            Assert.IsTrue(hasReachedFinally, "キャンセルされた場合でも、finallyブロックは確実に実行されるべき");
            Assert.IsFalse(task.IsValid);

            async Story.Task CancelTestTask()
            {
                try
                {
                    await Story.Yield;
                    hasExecutedAfterYield = true;
                }
                finally
                {
                    hasReachedFinally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_未開始タスクをStopした場合はSafeやDontThrowでもfinallyを通らず即解放されること()
        {
            var safeStarted = false;
            var safeFinally = false;
            var dontThrowStarted = false;
            var dontThrowFinally = false;

            var safeTask = UnstartedSafeTask();
            safeTask.Keep();

            var dontThrowTask = UnstartedDontThrowTask();
            dontThrowTask.Keep();

            safeTask.Stop();
            dontThrowTask.Stop();

            Assert.IsFalse(safeTask.IsValid);
            Assert.IsFalse(safeStarted);
            Assert.IsFalse(safeFinally, "未開始タスクのキャンセルではステートマシン自体が動かずfinallyも呼ばれないべき");

            Assert.IsFalse(dontThrowTask.IsValid);
            Assert.IsFalse(dontThrowStarted);
            Assert.IsFalse(dontThrowFinally);

            Utils.LogGCAlloc();
            yield return null;

            async Story.Task UnstartedSafeTask()
            {
                safeStarted = true;
                try
                {
                    await Story.Yield;
                }
                finally
                {
                    safeFinally = true;
                }
            }

            async Story.Task UnstartedDontThrowTask()
            {
                dontThrowStarted = true;
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                try
                {
                    await Story.Yield;
                }
                finally
                {
                    dontThrowFinally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_オーナー破棄時にIOwnerと通常Componentの両方で自動キャンセルされること()
        {
            var fastOwnerFinally = false;
            var normalOwnerFinally = false;

            // 1. Story.IOwner (Story.Behaviour)
            var fastObj = new GameObject("FastOwner");
            var fastOwner = fastObj.AddComponent<Story.Behaviour>();

            // 2. 通常 Component (偽装nullチェック経路)
            var normalObj = new GameObject("NormalOwner");
            var normalOwner = normalObj.transform;

            var fastTask = FastOwnerTask();
            fastTask.Start(fastOwner);

            var normalTask = NormalOwnerTask();
            normalTask.Start(normalOwner);

            yield return null;

            Object.Destroy(fastObj);
            Object.Destroy(normalObj);

            yield return null;

            Assert.IsTrue(fastOwnerFinally, "Story.IOwner破棄時にfinallyが実行されるべき");
            Assert.IsTrue(normalOwnerFinally, "通常Component破棄時（偽装null検知）にもfinallyが実行されるべき");
            Assert.IsFalse(fastTask.IsValid);
            Assert.IsFalse(normalTask.IsValid);

            async Story.Task FastOwnerTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    fastOwnerFinally = true;
                }
            }

            async Story.Task NormalOwnerTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    normalOwnerFinally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_一時停止中のタスクにStopを呼ぶと再開を待たずに即座にキャンセル解放されること()
        {
            var safeFinally = false;
            var dontThrowDetected = false;
            var dropFinally = false;

            var safeTask = SafeTask();
            var dontThrowTask = DontThrowTask();
            var dropTask = DropTask();

            safeTask.Start(this.owner);
            dontThrowTask.Start(this.owner);
            dropTask.Start(this.owner);

            yield return null;

            // オーナーを非アクティブ化（IsPaused = true）
            this.owner.enabled = false;
            yield return null;

            // 一時停止中に外部から Stop()
            safeTask.Stop();
            dontThrowTask.Stop();
            dropTask.Stop();

            // 再アクティブ化を待たずにその場で全て解放完了していること
            Assert.IsFalse(safeTask.IsValid, "一時停止中でもSafeタスクは即座に解放されるべき");
            Assert.IsTrue(safeFinally, "一時停止中でもSafeタスクのfinallyは即座に実行されるべき");

            Assert.IsFalse(dontThrowTask.IsValid, "一時停止中でもDontThrowタスクは即座に再開・終了できるべき");
            Assert.IsTrue(dontThrowDetected, "DontThrowタスク内でIsCanceledを検知できているべき");

            Assert.IsFalse(dropTask.IsValid, "一時停止中でもDropタスクは即座に破棄されるべき");
            Assert.IsFalse(dropFinally, "Dropタスクではfinallyが実行されないべき");

            this.owner.enabled = true;

            async Story.Task SafeTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    safeFinally = true;
                }
            }

            async Story.Task DontThrowTask()
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                await Story.WaitTime(10f);
                dontThrowDetected = Story.IsCanceled;
            }

            async Story.Task DropTask()
            {
                Story.TaskCancelMode = Story.CancelMode.Drop;
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    dropFinally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_親が一時停止中に別オーナーの子TaskRが完了し同フレームに別タスクが完了してもアサートやリークが起きないこと()
        {
            var otherReceived = 0;
            var childObj = new GameObject("ActiveChildOwner");
            var childOwner = childObj.AddComponent<Story.Behaviour>();

            var pausedParent = PausedParentTask(childOwner);
            pausedParent.Start(this.owner);

            var activeParent = ActiveParentTask(childOwner);
            activeParent.Start(childOwner);

            // 親オーナーだけ一時停止させる
            this.owner.enabled = false;

            // このフレームで両方の ChildResultTask が完了する（pausedParent は一時停止で受け取れず、activeParent は受け取る）
            yield return null;

            Assert.AreEqual(777, otherReceived, "別タスクの戻り値受け取りが壊れないこと");
            Assert.IsTrue(pausedParent.IsValid, "一時停止中の親タスクはまだ待機中であるべき");

            // 親を再開
            this.owner.enabled = true;
            yield return null;

            Assert.IsFalse(pausedParent.IsValid);
            Object.Destroy(childObj);

            async Story.Task PausedParentTask(Story.Behaviour subOwner)
            {
                var _ = await ChildResultTask(111).At(subOwner);
            }

            async Story.Task ActiveParentTask(Story.Behaviour subOwner)
            {
                otherReceived = await ChildResultTask(777).At(subOwner);
            }

            async Story.Task<int> ChildResultTask(int val)
            {
                await Story.Yield;
                return val;
            }
        }

        [UnityTest]
        public IEnumerator Task_実行中のタスク内から自身をStopした場合のモード別挙動が仕様通りであること()
        {
            var safeFinally = false;
            var safeReachedAfterStopYield = false;
            var dontThrowSawCanceled = false;
            var dropFinally = false;

            Story.Task selfSafe = default;
            Story.Task selfDontThrow = default;
            Story.Task selfDrop = default;

            selfSafe = SelfStopSafeTask();
            selfDontThrow = SelfStopDontThrowTask();
            selfDrop = SelfStopDropTask();

            // Drop は Start 内の初回実行中に Stop -> Yield した直後に同一回で即解放される
            var dropContinued = selfDrop.Start(this.owner);
            Assert.IsFalse(dropContinued, "実行中に自己StopしたDropタスクはYield直後に即解放されるべき");
            Assert.IsFalse(selfDrop.IsValid);
            Assert.IsFalse(dropFinally);

            // Safe と DontThrow は次回再開時に処理される
            Assert.IsTrue(selfSafe.Start(this.owner));
            Assert.IsTrue(selfDontThrow.Start(this.owner));

            yield return null;

            Assert.IsFalse(selfSafe.IsValid, "次フレーム再開時のGetResultでキャンセル終了しているべき");
            Assert.IsTrue(safeFinally, "Safeモードの自己Stopでは次フレームにfinallyが実行されるべき");
            Assert.IsFalse(safeReachedAfterStopYield);

            Assert.IsFalse(selfDontThrow.IsValid);
            Assert.IsTrue(dontThrowSawCanceled, "DontThrowモードの自己Stopでは次フレーム再開時にIsCanceledがtrueであるべき");

            async Story.Task SelfStopSafeTask()
            {
                try
                {
                    selfSafe.Stop();
                    await Story.Yield;
                    safeReachedAfterStopYield = true;
                }
                finally
                {
                    safeFinally = true;
                }
            }

            async Story.Task SelfStopDontThrowTask()
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                selfDontThrow.Stop();
                await Story.Yield;
                dontThrowSawCanceled = Story.IsCanceled;
            }

            async Story.Task SelfStopDropTask()
            {
                Story.TaskCancelMode = Story.CancelMode.Drop;
                try
                {
                    selfDrop.Stop();
                    await Story.Yield;
                }
                finally
                {
                    dropFinally = true;
                }
            }
        }

        // ------------------------------------------------------------------------
        // 親子チェインキャンセル・stopIndex境界・Uncancel のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_子タスクをawait中に親がキャンセルされた場合_親子両方のfinallyが実行されること()
        {
            var parentFinally = false;
            var childFinally = false;

            var parentTask = ParentTask();
            parentTask.Start(this.owner);

            yield return null;

            parentTask.Stop();

            Assert.IsTrue(childFinally, "親がキャンセルされた際、実行中の子タスクにもキャンセルが伝播してfinallyが実行されるべき");
            Assert.IsTrue(parentFinally, "子タスクのキャンセル処理が終わった後、親タスクのfinallyも実行されるべき");

            async Story.Task ParentTask()
            {
                try
                {
                    await ChildTask();
                }
                finally
                {
                    parentFinally = true;
                }
            }

            async Story.Task ChildTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    childFinally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_非Topの中間子タスク単体をStopした際に孫と子のみが即解放され親は次フレームに継続すること()
        {
            var leafFinally = false;
            var middleFinally = false;
            var parentResumed = false;
            var parentSawInvalidResult = false;

            var middle = MiddleTask();
            var parent = ParentTask(middle);
            parent.Start(this.owner);

            yield return null;

            // 孫(Leaf)を実行中の中間タスク(Middle)だけを Stop
            middle.Stop();

            Assert.IsTrue(leafFinally, "孫タスクのfinallyが即座に実行されるべき");
            Assert.IsTrue(middleFinally, "中間タスクのfinallyが即座に実行されるべき");
            Assert.IsFalse(middle.IsValid);
            Assert.IsTrue(parent.IsValid, "親タスクは道連れにされず生存しているべき");
            Assert.IsFalse(parentResumed, "stopIndex境界により、子のStop呼び出しスタック上では親の続きは同期実行されないべき");

            // 次フレームで親が再開して完了すること
            yield return null;

            Assert.IsTrue(parentResumed, "次フレームで親タスクが再開されるべき");
            Assert.IsTrue(parentSawInvalidResult, "中間タスクがキャンセルされたためHasValidResultはfalseであるべき");
            Assert.IsFalse(parent.IsValid);

            async Story.Task ParentTask(Story.Task mid)
            {
                await mid;
                parentSawInvalidResult = !Story.HasValidResult();
                parentResumed = true;
            }

            async Story.Task MiddleTask()
            {
                try
                {
                    await LeafTask();
                }
                finally
                {
                    middleFinally = true;
                }
            }

            async Story.Task LeafTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    leafFinally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_キャンセル時にfinally内でUncancelするとowner消失後もawaitして完走できること()
        {
            var finallyAwaitCompleted = false;

            var tempObj = new GameObject("TempOwner");
            var tempOwner = tempObj.AddComponent<Story.Behaviour>();

            var task = FinallyAwaitTask();
            task.Start(tempOwner);

            yield return null;

            Object.Destroy(tempObj);
            yield return null;

            Assert.IsTrue(task.IsValid, "Uncancel後のfinally内await中のためタスクは生き残っているべき");
            Assert.IsFalse(finallyAwaitCompleted);

            for (int i = 0; i < 6; i++) { yield return null; }

            Assert.IsTrue(finallyAwaitCompleted, "finally内のawaitが完了し後続処理が実行されるべき");
            Assert.IsFalse(task.IsValid);

            async Story.Task FinallyAwaitTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    Story.Uncancel();
                    await Story.WaitFrame(5);
                    finallyAwaitCompleted = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_finally内でUncancelを呼ばずにawaitした場合は子タスクが実行されず中断されること()
        {
            var childStarted = false;
            var reachedAfterAwaitInFinally = false;

            var task = ForgotUncancelTask();
            task.Start(this.owner);

            yield return null;

            task.Stop();
            yield return null;

            Assert.IsFalse(childStarted, "Uncancel無しのfinally内awaitでは子タスクは開始されないべき");
            Assert.IsFalse(reachedAfterAwaitInFinally, "再キャンセル例外によりfinally内のawait後には到達しないべき");
            Assert.IsFalse(task.IsValid);

            async Story.Task ForgotUncancelTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    await ChildTask();
                    reachedAfterAwaitInFinally = true;
                }
            }

            async Story.Task ChildTask()
            {
                childStarted = true;
                await Story.Yield;
            }
        }

        [UnityTest]
        public IEnumerator Task_親子のキャンセル時に子がfinally内でUncancelしてawaitすると_親の解放は子の完了を待つこと()
        {
            var childFinallyCompleted = false;
            var parentFinallyCompleted = false;

            var parentTask = ParentTask();
            parentTask.Start(this.owner);

            yield return null;

            parentTask.Stop();
            yield return null;

            Assert.IsFalse(childFinallyCompleted);
            Assert.IsFalse(parentFinallyCompleted, "子が完了していないため親のfinallyは保留されているべき");

            for (int i = 0; i < 6; i++) { yield return null; }

            Assert.IsTrue(childFinallyCompleted);
            Assert.IsTrue(parentFinallyCompleted, "子が完了した後に親のfinallyが実行されているべき");

            async Story.Task ParentTask()
            {
                try
                {
                    await ChildTask();
                }
                finally
                {
                    parentFinallyCompleted = true;
                }
            }

            async Story.Task ChildTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    Story.Uncancel();
                    await Story.WaitFrame(5);
                    childFinallyCompleted = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_多重キャンセル時にfinally内のawaitが例外をスローし_正しくcatchすれば後続処理が実行されること()
        {
            var unprotectedReachedEnd = false;
            var protectedReachedEnd = false;
            var exceptionCaught = false;

            var unprotectedTask = UnprotectedTask();
            unprotectedTask.Start(this.owner);
            yield return null;

            unprotectedTask.Stop();
            yield return null;

            unprotectedTask.Stop();

            Assert.IsFalse(unprotectedReachedEnd, "多重キャンセルされたためfinally内のawait以降は実行されないべき");
            Assert.IsFalse(unprotectedTask.IsValid);

            var protectedTask = ProtectedTask();
            protectedTask.Start(this.owner);
            yield return null;

            protectedTask.Stop();
            yield return null;

            protectedTask.Stop();

            Assert.IsTrue(exceptionCaught, "多重キャンセルによるCanceledExceptionがcatchされているべき");
            Assert.IsTrue(protectedReachedEnd, "例外消化後にfinally内の後続同期処理が完走しているべき");
            Assert.IsFalse(protectedTask.IsValid);

            async Story.Task UnprotectedTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    Story.Uncancel();
                    await Story.WaitFrame(10);
                    unprotectedReachedEnd = true;
                }
            }

            async Story.Task ProtectedTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    Story.Uncancel();
                    try
                    {
                        await Story.WaitFrame(10);
                    }
                    catch (System.Exception e) when (Story.IsCanceledException(e))
                    {
                        exceptionCaught = true;
                    }
                    protectedReachedEnd = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_キャンセル捕捉後のUncancel有無でHasValidResultと戻り値が仕様通り切り替わること()
        {
            var valWithUncancel = -1;
            var validWithUncancel = false;
            var valWithoutUncancel = -1;
            var validWithoutUncancel = true;

            var tempObjA = new GameObject("TempOwnerA");
            var tempOwnerA = tempObjA.AddComponent<Story.Behaviour>();
            var tempObjB = new GameObject("TempOwnerB");
            var tempOwnerB = tempObjB.AddComponent<Story.Behaviour>();

            var parent = ParentTask(tempOwnerA, tempOwnerB);
            parent.Start(this.owner);

            yield return null;
            Object.Destroy(tempObjA);
            yield return null;

            Assert.IsTrue(validWithUncancel, "Uncancelして完遂した場合はHasValidResultがtrueになるべき");
            Assert.AreEqual(123, valWithUncancel, "Uncancelして完遂した場合は戻り値が親に届くべき");

            Object.Destroy(tempObjB);
            yield return null;

            Assert.IsFalse(validWithoutUncancel, "Uncancelせずに終了した場合はHasValidResultがfalseになるべき");
            Assert.AreEqual(0, valWithoutUncancel, "Uncancelせずに終了した場合はdefault値が返るべき");

            async Story.Task ParentTask(Story.Behaviour ownerA, Story.Behaviour ownerB)
            {
                valWithUncancel = await RecoverChildTask(true).At(ownerA);
                validWithUncancel = Story.HasValidResult();

                valWithoutUncancel = await RecoverChildTask(false).At(ownerB);
                validWithoutUncancel = Story.HasValidResult();
            }

            async Story.Task<int> RecoverChildTask(bool callUncancel)
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                catch (System.Exception e) when (Story.IsCanceledException(e))
                {
                    if (callUncancel) { Story.Uncancel(); }
                }
                return 123;
            }
        }

        // ------------------------------------------------------------------------
        // Cancel・Break・操作境界・CancelMode・例外伝播のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Task_Cancelをawaitした際に各CancelModeに応じた終了処理が行われHasValidResultがfalseになること()
        {
            var safeEnd = false;
            var dontThrowEnd = false;
            var dropEnd = false;
            var safeFinally = false;
            var dontThrowFinally = false;
            var dropFinally = false;
            var allInvalidResults = false;

            var parent = ParentTask();
            parent.Start(this.owner);

            yield return null;
            yield return null;

            Assert.IsTrue(parent.IsValid, "タスクがまだ完了していないこと");

            yield return null;

            Assert.IsFalse(parent.IsValid, "タスクが完了していること");
            Assert.IsFalse(safeEnd, "SafeモードでのCancelは処理を中断すべき");
            Assert.IsFalse(dontThrowEnd, "DontThrowモードでのCancelは処理を中断すべき");
            Assert.IsFalse(dropEnd, "DropモードでのCancelは処理を中断すべき");
            Assert.IsTrue(safeFinally, "SafeモードでのCancelはfinallyを実行するべき");
            Assert.IsTrue(dontThrowFinally, "DontThrowモードでのCancelはfinallyを実行するべき");
            Assert.IsFalse(dropFinally, "DropモードでのCancelはfinallyを実行せず終了するべき");
            Assert.IsTrue(allInvalidResults, "Cancelで終了した全タスクのHasValidResultはfalseであるべき");

            async Story.Task ParentTask()
            {
                await CancelSafeTask();
                var r1 = !Story.HasValidResult();

                await CancelDontThrowTask();
                var r2 = !Story.HasValidResult();

                await CancelDropTask();
                var r3 = !Story.HasValidResult();

                allInvalidResults = r1 && r2 && r3;
            }

            async Story.Task CancelSafeTask()
            {
                try
                {
                    await Story.Yield;
                    await Story.Cancel;
                    safeEnd = true;
                }
                finally
                {
                    safeFinally = true;
                }
            }

            async Story.Task CancelDontThrowTask()
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                try
                {
                    await Story.Yield;
                    if (Story.IsCanceled) { return; }
                    await Story.Cancel;
                    if (Story.IsCanceled) { return; }
                    dontThrowEnd = true;
                }
                finally
                {
                    dontThrowFinally = true;
                }
            }

            async Story.Task CancelDropTask()
            {
                Story.TaskCancelMode = Story.CancelMode.Drop;
                try
                {
                    await Story.Yield;
                    await Story.Cancel;
                    dropEnd = true;
                }
                finally
                {
                    dropFinally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_Breakをawaitした際に各CancelModeに応じた終了処理が行われHasValidResultがfalseになること()
        {
            var safeEnd = false;
            var dontThrowEnd = false;
            var dropEnd = false;
            var safeFinally = false;
            var dontThrowFinally = false;
            var dropFinally = false;
            var allInvalidResults = false;

            var parent = ParentTask();
            parent.Start(this.owner);

            yield return null;
            yield return null;

            Assert.IsTrue(parent.IsValid, "タスクがまだ完了していないこと");

            yield return null;

            Assert.IsFalse(parent.IsValid, "タスクが完了していること");
            Assert.IsFalse(safeEnd, "SafeモードでのBreakは処理を中断すべき");
            Assert.IsFalse(dontThrowEnd, "DontThrowモードでのBreakは処理を中断すべき");
            Assert.IsFalse(dropEnd, "DropモードでのBreakは処理を中断すべき");
            Assert.IsFalse(safeFinally, "SafeモードでのBreakはfinallyを実行せず終わるべき");
            Assert.IsFalse(dontThrowFinally, "DontThrowモードでのBreakはfinallyを実行せず終わるべき");
            Assert.IsFalse(dropFinally, "DropモードでのBreakはfinallyを実行せず終了するべき");
            Assert.IsTrue(allInvalidResults, "Breakで終了した全タスクのHasValidResultはfalseであるべき");

            async Story.Task ParentTask()
            {
                await BreakSafeTask();
                var r1 = !Story.HasValidResult();

                await BreakDontThrowTask();
                var r2 = !Story.HasValidResult();

                await BreakDropTask();
                var r3 = !Story.HasValidResult();

                allInvalidResults = r1 && r2 && r3;
            }

            async Story.Task BreakSafeTask()
            {
                try
                {
                    await Story.Yield;
                    await Story.Break;
                    safeEnd = true;
                }
                finally
                {
                    safeFinally = true;
                }
            }

            async Story.Task BreakDontThrowTask()
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                try
                {
                    await Story.Yield;
                    if (Story.IsCanceled) { return; }
                    await Story.Break;
                    if (Story.IsCanceled) { return; }
                    dontThrowEnd = true;
                }
                finally
                {
                    dontThrowFinally = true;
                }
            }

            async Story.Task BreakDropTask()
            {
                Story.TaskCancelMode = Story.CancelMode.Drop;
                try
                {
                    await Story.Yield;
                    await Story.Break;
                    dropEnd = true;
                }
                finally
                {
                    dropFinally = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_ShouldCancel状態のタスクから別オーナーへのStartは成功しMoveNextは拒否されること()
        {
            var independentCompleted = false;
            var manualSubExecuted = false;
            var moveNextResult = true;
            var safeMoveNextThrew = false;

            // 1. DontThrow で IsCanceled 状態になったタスクからの Start / MoveNext
            var dontThrowTask = CanceledCallerDontThrowTask();
            dontThrowTask.Start(this.owner);
            yield return null;
            dontThrowTask.Stop();

            Assert.IsFalse(moveNextResult, "キャンセル状態からのMoveNextはfalseで即失敗するべき");
            Assert.IsFalse(manualSubExecuted, "拒否された手動タスクの中身は実行されないべき");

            // Start した独立タスクは次フレームに完走すること
            yield return null;
            Assert.IsTrue(independentCompleted, "キャンセル状態からでも別オーナー指定でStartしたタスクは独立完走するべき");

            // 2. Safe の finally 内（Uncancel前）での MoveNext はその場で CanceledException を投げること
            var safeTask = CanceledCallerSafeTask();
            safeTask.Start(this.owner);
            yield return null;
            safeTask.Stop();

            Assert.IsTrue(safeMoveNextThrew, "SafeモードでUncancel前にMoveNextを呼ぶと即座にCanceledExceptionがスローされるべき");

            async Story.Task CanceledCallerDontThrowTask()
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                await Story.WaitTime(10f);

                // ここは Story.IsCanceled == true の状態
                IndependentTask().Start(this.owner);

                var sub = ManualSubTask().At(this.owner);
                moveNextResult = sub.MoveNext();
                sub.Stop();
            }

            async Story.Task CanceledCallerSafeTask()
            {
                try
                {
                    while (true) { await Story.Yield; }
                }
                finally
                {
                    var sub = ManualSubTask().At(this.owner);
                    try
                    {
                        sub.MoveNext();
                    }
                    catch (System.Exception e) when (Story.IsCanceledException(e))
                    {
                        safeMoveNextThrew = true;
                    }
                    sub.Stop();
                }
            }

            async Story.Task IndependentTask()
            {
                await Story.Yield;
                independentCompleted = true;
            }

            async Story.Task ManualSubTask()
            {
                manualSubExecuted = true;
                await Story.Yield;
            }
        }

        [UnityTest]
        public IEnumerator Task_CancelMode_Drop_キャンセル時に処理が消失しfinallyも実行されないこと()
        {
            var nextLineReached = false;
            var finallyReached = false;

            var task = DropCancelTask();
            task.Start(this.owner);

            yield return null;

            task.Stop();
            yield return null;

            Assert.IsFalse(nextLineReached);
            Assert.IsFalse(finallyReached, "Dropモードではfinallyブロックも実行されないべき");
            Assert.IsFalse(task.IsValid);

            Utils.LogGCAlloc();

            async Story.Task DropCancelTask()
            {
                Story.TaskCancelMode = Story.CancelMode.Drop;
                try
                {
                    await Story.WaitTime(10f);
                    nextLineReached = true;
                }
                finally
                {
                    finallyReached = true;
                }
            }
        }

#if (OMOCHAYA_DEBUG && !OMOCHAYA_NO_DEBUG) || UNITY_EDITOR
        [UnityTest]
        public IEnumerator Task_CancelMode_デフォルトモードの切り替えが新規タスクに反映されること()
        {
            var nextLineReached = false;
            var finallyReached = false;

            StoryManager.Shared.DefaultCancelModeForDebug = Story.CancelMode.Drop;

            var task = DefaultModeTask();
            task.Start(this.owner);
            yield return null;

            task.Stop();
            yield return null;

            Assert.IsFalse(nextLineReached);
            Assert.IsFalse(finallyReached, "デフォルトDrop時はfinallyが実行されないべき");
            Assert.IsFalse(task.IsValid);

            StoryManager.Shared.DefaultCancelModeForDebug = Story.CancelMode.Safe;
            nextLineReached = false;
            finallyReached = false;

            task = DefaultModeTask();
            task.Start(this.owner);
            yield return null;

            task.Stop();
            yield return null;

            Assert.IsFalse(nextLineReached);
            Assert.IsTrue(finallyReached, "デフォルトSafe時はfinallyが実行されるべき");
            Assert.IsFalse(task.IsValid);

            async Story.Task DefaultModeTask()
            {
                try
                {
                    await Story.WaitTime(10f);
                    nextLineReached = true;
                }
                finally
                {
                    finallyReached = true;
                }
            }
        }
#endif

        [UnityTest]
        public IEnumerator Task_CancelMode_DontThrow_例外を出さずにIsCanceledがtrueになり正常なフローで終了できること()
        {
            var nextLineReached = false;
            var endLineReached = false;
            var finallyReached = false;

            var task = DontThrowCancelTask();
            task.Start(this.owner);

            yield return null;

            task.Stop();
            yield return null;

            Assert.IsTrue(nextLineReached, "DontThrowモードでは例外がスローされず次の行へ進行するべき");
            Assert.IsFalse(endLineReached);
            Assert.IsTrue(finallyReached, "正常なreturnによってfinallyが実行されるべき");
            Assert.IsFalse(task.IsValid);

            Utils.LogGCAlloc();

            async Story.Task DontThrowCancelTask()
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                try
                {
                    await Story.WaitTime(10f);
                    nextLineReached = true;
                    if (Story.IsCanceled) { return; }
                    endLineReached = true;
                }
                finally
                {
                    finallyReached = true;
                }
            }
        }

        [UnityTest]
        public IEnumerator Task_CancelMode_DontThrow_キャンセル状態が別のタスクへ汚染されないこと()
        {
            var taskBCounter = 3;
            var taskCIsCompleted = false;

            var taskA = TaskA_Canceled();
            var taskB = TaskB_Survivor();

            taskA.Start(this.owner);
            taskA.Stop();
            Assert.IsFalse(taskA.IsValid);

            taskB.Start(this.owner);
            yield return null;

            var tempObj = new GameObject("TempOwner");
            var tempOwner = tempObj.AddComponent<Story.Behaviour>();

            taskA = TaskA_Canceled().At(tempOwner);
            var taskC = TaskC_Survivor(taskA);
            taskC.Start(this.owner);

            yield return null;
            Object.Destroy(tempObj);
            yield return null;
            yield return null;

            Assert.IsFalse(taskA.IsValid);
            Assert.IsFalse(taskB.IsValid);
            Assert.IsFalse(taskC.IsValid);
            Assert.AreEqual(0, taskBCounter);
            Assert.IsTrue(taskCIsCompleted);

            Utils.LogGCAlloc();

            async Story.Task TaskA_Canceled()
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                await Story.WaitTime(10f);
                if (Story.IsCanceled) { return; }
            }

            async Story.Task TaskB_Survivor()
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                while (!Story.IsCanceled)
                {
                    if (--taskBCounter <= 0) { break; }
                    await Story.Yield;
                }
            }

            async Story.Task TaskC_Survivor(Story.Task subTaskA)
            {
                Story.TaskCancelMode = Story.CancelMode.DontThrow;
                await subTaskA;
                if (Story.IsCanceled) { return; }
                taskCIsCompleted = true;
            }
        }

        [Test]
        public void Task_CancelMode_タスク外からのTaskCancelMode変更は弾かれること()
        {
            Utils.ExpectAssert(Messages.Exceptions.CannotSetTaskCancelModeOutsideTask, () => {
                Story.TaskCancelMode = Story.CancelMode.Safe;
            });
        }

        [Test]
        public void Task_CancelMode_DefaultCancelModeに対するDontThrowの設定または開始後の変更は弾かれること()
        {
            Utils.ExpectAssert(Messages.Exceptions.CannotSetDefaultCancelModeAfterStart, () => {
                Story.DefaultCancelMode = Story.CancelMode.DontThrow;
            });
        }

        [UnityTest]
        public IEnumerator Task_子タスクがキャンセルされた際_HasValidResultで検知でき戻り値がdefaultになること()
        {
            var isResultInvalid = false;
            var receivedResult = "Not Set";

            var child = ChildTaskWithResult();
            var parent = ParentTask(child);
            parent.Start(this.owner);

            yield return null;
            child.Stop();
            yield return null;

            Assert.IsTrue(isResultInvalid);
            Assert.AreEqual(default(string), receivedResult);
            Utils.LogGCAlloc();

            async Story.Task ParentTask(Story.Task<string> c)
            {
                receivedResult = await c;
                isResultInvalid = !Story.HasValidResult();
            }

            async Story.Task<string> ChildTaskWithResult()
            {
                await Story.WaitTime(10f);
                return "Success";
            }
        }

        [UnityTest]
        public IEnumerator Task_子タスクで発生した例外を親タスクのtry_catchで正常に捕捉できること()
        {
            var hasCaughtException = false;
            var testException = new System.Exception("ExpectedTestException");

            var task = ParentTask();
            task.Start(this.owner);

            yield return null;

            Assert.IsTrue(hasCaughtException);

            async Story.Task ParentTask()
            {
                try
                {
                    await ThrowChildTask();
                }
                catch (System.Exception e)
                {
                    hasCaughtException = true;
                    Assert.AreEqual("ExpectedTestException", e.Message);
                }
            }

            async Story.Task ThrowChildTask()
            {
                await Story.Yield;
                throw testException;
            }
        }

        [UnityTest]
        public IEnumerator Task_警告_すべてのExceptionをcatchするとキャンセル処理も握りつぶしてしまうことの確認()
        {
            var hasCaughtException = false;
            var hasReachedNextLine = false;

            var task = GoodCancelTask();
            task.Start(this.owner);
            yield return null;
            task.Stop();

            Assert.IsTrue(hasCaughtException);
            Assert.IsFalse(hasReachedNextLine);

            task = BadCancelTask();
            task.Start(this.owner);
            yield return null;
            task.Stop();

            Assert.IsTrue(hasCaughtException);
            Assert.IsTrue(hasReachedNextLine);

            async Story.Task GoodCancelTask()
            {
                hasCaughtException = false;
                hasReachedNextLine = false;
                try
                {
                    await Story.WaitTime(1f);
                }
                catch (System.Exception e)
                {
                    hasCaughtException = true;
                    if (Story.IsCanceledException(e)) { throw; }
                }
                hasReachedNextLine = true;
            }

            async Story.Task BadCancelTask()
            {
                hasCaughtException = false;
                hasReachedNextLine = false;
                try
                {
                    await Story.WaitTime(1f);
                }
                catch (System.Exception)
                {
                    hasCaughtException = true;
                }
                hasReachedNextLine = true;
            }
        }

        [UnityTest]
        public IEnumerator Task_誰もawaitしていないタスクの例外が発生しても_マネージャーの更新ループがクラッシュしないこと()
        {
            Utils.ExpectException("UnhandledException");

            var isSurvivorExecuted = false;
            var unhandledException = new System.Exception("UnhandledException");

            var throwTask = ThrowTask();
            var survivorTask = SurvivorTask();

            throwTask.Start(this.owner);
            survivorTask.Start(this.owner);

            yield return null;
            yield return null;

            Assert.IsTrue(isSurvivorExecuted);

            async Story.Task ThrowTask()
            {
                await Story.Yield;
                throw unhandledException;
            }

            async Story.Task SurvivorTask()
            {
                await Story.Yield;
                await Story.Yield;
                isSurvivorExecuted = true;
            }
        }

#if UNITY_EDITOR
        [Test]
        public void Task_CancelMode_未開始状態でDefaultCancelModeにDontThrowを設定すると弾かれること()
        {
            StoryTestRunner.Dispose();
            Piece.DomainReloadResetter.ResetAll();
            try
            {
                Utils.ExpectAssert(Messages.Exceptions.CannotSetDontThrowAsDefault, () =>
                {
                    Story.DefaultCancelMode = Story.CancelMode.DontThrow;
                });
            }
            finally
            {
                Piece.DomainReloadResetter.ResetAll();
                StoryTestRunner.Require();
            }
        }
#endif

        [UnityTest]
        public IEnumerator Task_未処理例外がUpdate前半で発生しても残りのタスクが処理され次フレームに再発しないこと()
        {
            Utils.ExpectException("UnhandledFirstException");

            var isSurvivorExecuted = false;
            var unhandledException = new System.Exception("UnhandledFirstException");

            var survivorTask = SurvivorTask();
            var throwTask = ThrowTask();

            // BandInvoke は後着優先のため、throwTask が先に実行される
            survivorTask.Start(this.owner);
            throwTask.Start(this.owner);

            yield return null;
            Assert.IsTrue(isSurvivorExecuted, "前半の未処理例外の後も同じUpdate内の別タスクが実行されるべき");

            // 次フレーム以降に同じ例外が再出力されないこと
            yield return null;
            yield return null;

            async Story.Task ThrowTask()
            {
                await Story.Yield;
                throw unhandledException;
            }

            async Story.Task SurvivorTask()
            {
                await Story.Yield;
                isSurvivorExecuted = true;
            }
        }
    }
}
