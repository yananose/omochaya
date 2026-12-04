// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryTaskManager.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Implements the centralized task manager engine and framework updater, controlling 
//   automated execution loops, lifecycle resolution, and task cancellation packing.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStory
{
    using System;
    using System.Runtime.CompilerServices;
    using UnityEngine;

    class TaskManager
    {
        // static

        internal static TaskManager Shared { get; } = new();

        class CanceledException : Exception
        {
            internal static readonly CanceledException Shared = new CanceledException();
            CanceledException() : base(Messages.Exceptions.TaskCanceled) { }
        }

        // const

        internal const int BAND_TYPE_SHIFT = 32 - 4; // なので rawOffset の有効範囲は 1 << 28 まで。

        internal const int BAND_TYPE_MASK = -1 << BAND_TYPE_SHIFT;

        internal const int BAND_TYPE_MANUAL = 0 << BAND_TYPE_SHIFT; // 手動更新 & 初期位置

        internal const int BAND_TYPE_AUTO = 1 << BAND_TYPE_SHIFT; // Update更新 & 削除位置

        const int INVALID_INDEX = -1;
        internal const int INVALID_OFFSET = -1;
        const int PENDING_OFFSET = -2;
        internal const int SAME_BAND = -2;

        // fields
        TaskBand<ManualTaskTop> manualBand;
        TaskBand<TaskTop>[] bandArray;
        int frameCount;
        int updateOffset;
        int runningIndex = INVALID_INDEX;
        Exception runningException = null;
        Piece.Ref.Handle runningResult;
        internal int LastAwaitBandNo; // 一番最後に設定された type。タスクが終了したときは参照しない。つまりゴミを気にする必要はない。
        internal bool HasValidResult;
        Story.CancelMode defaultCancelMode;
        internal bool IsCanceled;

        // properties

        internal bool IsPrepared
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this.manualBand.IsValid;
        }

        internal bool IsRunningValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => runningIndex != INVALID_INDEX;
        }

        ref TaskBand<TaskTop> AutoBand
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref this.bandArray[0];
        }

        internal Story.CancelMode DefaultCancelMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this.defaultCancelMode;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                Dev.Assert(!IsPrepared, Messages.Exceptions.CannotSetDefaultCancelModeAfterStart);
                Dev.Assert(value != Story.CancelMode.DontThrow, Messages.Exceptions.CannotSetDontThrowAsDefault);
                this.defaultCancelMode = value;
            }
        }

#if (STORY_DEBUG && !STORY_NO_DEBUG) || UNITY_EDITOR // テストで使用するので STORY_NO_DEBUG でも UNITY_EDITOR なら有効。
        internal Story.CancelMode DefaultCancelModeForDebug
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                Dev.Assert(value != Story.CancelMode.DontThrow, Messages.Exceptions.CannotSetDontThrowAsDefault);
                this.defaultCancelMode = value;
            }
        }
#endif

        internal Story.CancelMode TaskCancelMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => GetRunningInfo().TaskCancelMode;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                Dev.Assert(IsRunningValid, Messages.Exceptions.CannotSetTaskCancelModeOutsideTask);
                if (IsRunningValid) { GetRunningInfo().TaskCancelMode = value; }
            }
        }

        // constructors
        TaskManager()
        {
            this.frameCount = Time.frameCount;
            this.updateOffset = PENDING_OFFSET;
        }

        // methods

        [MethodImpl(MethodImplOptions.NoInlining)] // ジェネリクスによるコードブロート防止のため明示的にインライン化しない
        internal Story.Task Entry(in StateMachine stateMachine) // TaskMethodBuilder からのみ呼ばれる
        {
            TryCustom();
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            var id = pool.Alloc();
            var offset = this.manualBand.Add(id.Index);
            if (IsRunningValid) { this.manualBand[offset].Caller = new(pool.UnsafeGetId(this.runningIndex)); } // タスク内で生成されたタスクはそのタスクが死ぬまで消えない
            pool.UnsafeGet(id.Index).Entry(in stateMachine, offset, this.defaultCancelMode);
            pool.UnsafeGet2(id.Index).Entry(id.Index);
            FrameCheck();
            return new Story.Task(id);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] // Entry をインライン化しないのでこっちはインライン化
        internal Story.Task<R> Entry<R>(in StateMachine stateMachine) // TaskMethodBuilder からのみ呼ばれる
        {
            // if (GetRunningInfo().WillCancel) { return default; } // 削除要求されたタスク内では作成できない
            var task = Entry(stateMachine);
            return new Story.Task<R>(task);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void TryCustom() => Custom(Story.DEFAULT_BAND_COUNT, Story.DEFAULT_TASK_COUNT, false);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Custom(int bandCount, int taskCount , bool warning = true)
        {
            if (TaskManager.Shared.IsPrepared)
            {
                if (warning) { Dev.LogWarning(Messages.Warnings.CannotCustomizeAfterStart); }
                return;
            }

            Dev.Assert(1 <= bandCount && bandCount <= 7, string.Format(Messages.Exceptions.InvalidBandCount, bandCount));

            // band
            this.manualBand.Expand(taskCount);
            this.bandArray = new TaskBand<TaskTop>[bandCount];
            for (int i=0; i<bandCount; ++i)
            {
                this.bandArray[i] = new (GetBandType(i));
                this.bandArray[i].Expand(taskCount);
            }

            // info
            Piece.Pool<TaskInfo, TaskInfo2>.Shared.Expand(taskCount);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool IsManualBand(int offset) => (offset & BAND_TYPE_MASK) == BAND_TYPE_MANUAL;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ref TaskInfo GetRunningInfo()
        {
            if (runningIndex == INVALID_INDEX) { return ref TaskInfo.Invalid; }
            else { return ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(runningIndex); }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ref TaskInfo2 GetRunningInfo2()
        {
            if (runningIndex == INVALID_INDEX) { return ref TaskInfo2.Invalid; }
            else { return ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet2(runningIndex); }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void WarmupRunning(int count)
        {
            Dev.Assert(runningIndex != INVALID_INDEX);
            Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(runningIndex).Warmup(count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void By(Story.Task task, Story.Task caller)
        {
            Dev.Assert(caller.IsValid, "無効なタスクは指定できません");
            ref var info = ref task.Info();
            var offset = info.Offset;
            // if (offset == INVALID_OFFSET) { return; }
            // if ((offset & BAND_TYPE_MASK) != BAND_TYPE_MANUAL) { return; }
            if (this.manualBand.Count <= (uint)offset) { return; } // まとめて判定
            this.manualBand[offset].Caller = caller;
            info.IsPinned = false; // ピン留めは外す！
        }

        internal void SyncOwner(Story.Task task, Component owner)
        {
            ref var info = ref task.Info();
            if (info.IsTop)
            {
                info.SetOwner(owner);
                return;
            }
            if (info.Owner is not null)
            {
                Dev.LogException(new("await中にオーナーの変更はできません"));
                return;
            }

            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            var startIndex = task.Id.Index;
            var index = startIndex;

            // 先頭までチェインをたどる
Dev.LoopBreak.Init();
            while (!pool.UnsafeGet(index).IsTop)
            {
Dev.LoopBreak.Check(info.GetMethodName());
                index = pool.UnsafeGet2(index).Next;
            }

            // チェインをたどりながらオーナー未設定のタスクを探す
Dev.LoopBreak.Init();
            while (true)
            {
Dev.LoopBreak.Check(info.GetMethodName());
                if (pool.UnsafeGet(index).Owner is null) { break; }
                index = pool.UnsafeGet2(index).Next;
            }

            // チェインをたどりながらオーナーを設定する
Dev.LoopBreak.Init();
            while (true)
            {
Dev.LoopBreak.Check(info.GetMethodName());
                pool.UnsafeGet(index).SetOwner(owner);
                if (index == startIndex) { break; }
                index = pool.UnsafeGet2(index).Next;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RunningTaskSyncOwner(Component owner)
        {
            Dev.Assert(owner != null);
            if (IsRunningValid)
            {
                SyncOwner(new(Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGetId(runningIndex)), owner);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void At(Story.Task task, Component owner)
        {
            ref var info = ref task.Info();
            var offset = info.Offset;
            Dev.Assert((uint)offset < this.manualBand.Count, "手動タスク以外では使用できません");
            this.manualBand[offset].Caller = default; // 起動タスク解除
            SyncOwner(task, owner);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Keep(Story.Task task)
        {
            ref var info = ref task.Info();
            var offset = info.Offset;
            Dev.Assert((uint)offset < this.manualBand.Count, "手動タスク以外では使用できません");
            this.manualBand[offset].Caller = default; // 起動タスク解除
            info.Keep();
        }

        // 起動したフレームは AutoBand で実行しないための処理（YieldLate 等でずらした場合は同フレームも実行）
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void FrameCheck()
        {
            // Time.frameCount が重いらしいので更新済みかもチェック
            // （Time.frameCount 参照はフレーム開始〜 Update or BandUpdate開始までは1回のみ。それ以外は Update と BandUpdate 外での起動のたび）
            if (INVALID_OFFSET <= this.updateOffset) { return; }

            var frameCount = Time.frameCount;
            if (this.frameCount == frameCount) { return; }
            this.frameCount = frameCount;
            this.updateOffset = AutoBand.Count; // フレーム開始に処理すべき自動タスクを決定
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void FrameCheckDisable()
        {
            FrameCheck();
            if (this.updateOffset == PENDING_OFFSET) { this.updateOffset = INVALID_OFFSET; }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void FrameCheckEnable()
        {
            if (this.updateOffset == INVALID_OFFSET) { this.updateOffset = PENDING_OFFSET; }
        }

        internal void Update()
        {
            FrameCheckDisable();

            BandInvoke(0, this.updateOffset);
            this.updateOffset = INVALID_OFFSET;

            AutoBand.Compact();

            this.manualBand.Compact();

            // 次が遠いのでここで放す
            CaptureResult();
            CaptureException();

            FrameCheckEnable();
        }

        internal void BandUpdate(int bandNo)
        {
            Dev.Assert(0 < bandNo, string.Format(Messages.Exceptions.NotSupportedBandUpdate, bandNo));

            FrameCheckDisable();

            BandInvoke(bandNo, this.bandArray[bandNo].Count);
            this.bandArray[bandNo].Compact();

            // 次が遠いのでここで放す
            CaptureResult();
            CaptureException();

            FrameCheckEnable();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void LateUpdate() => BandUpdate(1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void FixedUpdate() => BandUpdate(2);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int GetBandNo(int offset) => (offset >> BAND_TYPE_SHIFT) - 1;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int GetBandType(int bandNo) => (bandNo + 1) << BAND_TYPE_SHIFT;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static bool IsMatchBand(int offset, int bandNo) => offset >> BAND_TYPE_SHIFT == bandNo + 1;

        void BandInvoke(int bandNo, int rawOffset)
        {
            ref var band = ref this.bandArray[bandNo];
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            while (0 < rawOffset)
            {
                var topIndex = band[--rawOffset].Index; // タスクの実行順を後着優先にしたいので逆順
                if (topIndex == INVALID_INDEX) { continue; } // ほぼ false
                if (UnsafeInvokeChain(topIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
                {
                    // switch する（ SwitchBand と同じだが最速で回すためにベタ書き）
                    var toBandNo = LastAwaitBandNo;
                    if (toBandNo == bandNo) { continue; }
                    if (toBandNo == SAME_BAND) { continue; } // 一時停止中なら更新しない
                    topIndex = band[rawOffset].Index; // 同じとは限らない
                    band[rawOffset].Index = INVALID_INDEX;
                    AddTopOnBand(ref pool.UnsafeGet(topIndex), topIndex, toBandNo);
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void UnsafeCancelManualChain(int topIndex)
        {
            // チェインをたどりながら全てキャンセル要求
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var topInfo = ref pool.UnsafeGet(topIndex);
Dev.LoopBreak.Init();
            while (true)
            {
Dev.LoopBreak.Check(topInfo.GetMethodName());
                topInfo.WillCancel = true; // 削除要求
                topIndex = pool.UnsafeGet2(topIndex).Next;
                topInfo = ref pool.UnsafeGet(topIndex);
                if (topInfo.IsTop) { break; }
            }

            // チェインで解放
            var offset = topInfo.Offset;
            if (UnsafeInvokeChain(topIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
            {
                // 残ったら switch する（元が手動タスクなので必ず他所へ行く）
                var toBandNo = LastAwaitBandNo;
                if (toBandNo == SAME_BAND) { toBandNo = 0; } // 一時停止中なら Update 層へ。
                SwitchBand(offset, toBandNo);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void SwitchBand(int fromOffset, int toBandNo)
        {
            if (IsMatchBand(fromOffset, toBandNo)) { return; }
            var topIndex = GetIndexOnBand(fromOffset);
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            AddTopOnBand(ref pool.UnsafeGet(topIndex), topIndex, toBandNo);
            SetIndexOnBand(fromOffset, INVALID_INDEX);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void AddTopOnBand(ref TaskInfo topInfo, int topIndex, int toBandNo) => topInfo.Offset = this.bandArray[toBandNo].Add(topIndex);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        int GetIndexOnBand(int offset)
        {
            Dev.Assert(0 <= offset);
            if (IsManualBand(offset)) { return this.manualBand[offset].Index; }
            else { return this.bandArray[GetBandNo(offset)].Get(offset).Index; }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void SetIndexOnBand(int offset, int index)
        {
            Dev.Assert(0 <= offset);
            if (IsManualBand(offset)) { this.manualBand[offset].Index = index; }
            else { this.bandArray[GetBandNo(offset)].Get(offset).Index = index; }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void CaptureResult()
        {
            // 受け皿のない結果があれば解放する
            if (!this.runningResult.IsEmpty)
            {
                Dev.Log(string.Format(Messages.Warnings.UnhandledResult, this.runningResult));
                this.runningResult.Free();
                this.runningResult = default;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void CaptureException()
        {
            // 受け皿のない例外があればログを出す
            if (this.runningException != null)
            {
                Dev.LogException(this.runningException);
                this.runningException = null;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void TryThrowException()
        {
            var e = this.runningException;
            if (e != null)
            {
                this.runningException = null;
                Dev.Assert(e != CanceledException.Shared);
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e).Throw();
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool IsCanceledException(Exception e)  => e == CanceledException.Shared;

        // ここから出ると
        // 「(自身以外も含めて)info 配列等のアドレスが変わってる」
        // 可能性がある。また、解放されてなくても topIndex が指すタスクは
        // 「await Story.Task して top ではなくなっている」
        // 可能性がある
        bool UnsafeInvokeChain(int topIndex, int stopIndex = INVALID_INDEX)
        {
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var topInfo = ref pool.UnsafeGet(topIndex);

            if (topInfo.IsRunning) { return true; } // 実行中ならスキップ（Freeから呼ばれた時にあり得る）

            var offset = topInfo.Offset;
            Dev.Assert(0 <= offset);

            // 初期化
            CaptureResult();
            CaptureException();

Dev.LoopBreak.Init();
            while (true)
            {
Dev.LoopBreak.Check(topInfo.GetMethodName());

                Dev.Assert(!topInfo.IsRunning);

                if (topInfo.ShouldCancel)
                {
                    // 即消失
                    if (topInfo.TaskCancelMode == Story.CancelMode.Drop)
                    {
                        // 有効な結果は受け取れない
                        HasValidResult = false;
                        CaptureResult();
                    }
                    // 使用中のみ
                    else if (topInfo.IsStarted)
                    {
                        // キャンセル要求を下ろしてピン留め
                        topInfo.WillCancel = false;
                        topInfo.IsPinned = true; // InvokeCore() 内で伝播させるのでこの位置

                        // 結果とキャンセルは受け取らない
                        CaptureResult();
                        CaptureException();

                        // finally を実行
                        this.runningException = CanceledException.Shared;
                        InvokeCore(ref topInfo, topIndex); // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
                        ref var info = ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(topIndex);
                        if (info.IsRunning)
                        {
                            info.IsRunning = false;
                            Dev.Assert(this.runningException == null);
                            Dev.Assert(this.runningResult.IsEmpty);

                            return true; // 継続（つまり finally で await したらそれが終わるまで親の解放も保留される）
                        }
                    }

                    // 終了した（開始してなかった）ので解放
                    UnsafeFreeCore(topIndex);
                }
                // 一時停止中（直前に終わった子が例外を吐いていたら止めない）
                else if (this.runningException == null && topInfo.IsPaused)
                {
                    LastAwaitBandNo = SAME_BAND; // 移動先は UnsafeInvokeChain の呼び出し元で決める
                    return true; // 継続
                }
                else
                {
                    // 実行
                    InvokeCore(ref topInfo, topIndex); // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
                    ref var info = ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(topIndex);
                    if (info.IsRunning)
                    {
                        info.IsRunning = false;
                        Dev.Assert(this.runningException == null);
                        Dev.Assert(this.runningResult.IsEmpty);

                        // 実行中にキャンセルされていない
                        if (!info.WillCancel) { return true; } // 継続
                    }
                    else
                    {
                        // 終了したので解放
                        UnsafeFreeCore(topIndex);
                    }
                }

                // 次
                topIndex = GetIndexOnBand(offset);
                if (topIndex == stopIndex) { return false; }
                topInfo = ref pool.UnsafeGet(topIndex);
            }
        }

        // ここから出ると
        // 「(自身以外も含めて)info 配列等のアドレスが変わってる」
        // 「await Story.Task して top ではなくなっている」
        // 可能性がある
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void InvokeCore(ref TaskInfo topInfo, int topIndex)
        {
            Dev.Assert(!topInfo.IsRunning);
            topInfo.IsRunning = true; // InvokeCore の後で見て下ろす
            var parentIndex = this.runningIndex;
            this.runningIndex = topIndex;
            IsCanceled = false;
            topInfo.Run();
            this.runningIndex = parentIndex;
            // topInfo.IsRunning / this.runningException != null
            // true  / true  => ありえない（GetResult が呼ばれなかったということなので、未実行のタスクに例外を処理させようとしたことになる）
            // true  / false => 継続（利用者に例外 or キャンセルを握りつぶされた可能性はある）
            // false / true  => 例外 or キャンセルが発生したが全て実行し終えた
            // false / false => 全て実行し終えた（利用者に例外 or キャンセルを握りつぶされた可能性はある）
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] // IsNotCompleted からしか呼ばれないので
        void UnsafePushChain(int prevRootIndex, int nextTopIndex)
        {
            // 必要な情報取得
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var prevRootInfo2 = ref pool.UnsafeGet2(prevRootIndex);
            ref var nextTopInfo2 = ref pool.UnsafeGet2(nextTopIndex);
            var prevTopIndex = prevRootInfo2.Next;
            var nextRootIndex = nextTopInfo2.Prev;

            // 隣同士をつなぐ
            prevRootInfo2.Next = nextTopIndex;
            nextTopInfo2.Prev = prevRootIndex;

            // リングをつなぐ
            pool.UnsafeGet2(prevTopIndex).Prev = nextRootIndex;
            pool.UnsafeGet2(nextRootIndex).Next = prevTopIndex;

            // band の繋ぎ変え：情報取得
            ref var prevTopInfo = ref pool.UnsafeGet(prevTopIndex);
            ref var nextTopInfo = ref pool.UnsafeGet(nextTopIndex);
            Dev.RuntimeAssert(prevTopInfo.IsTop, string.Format(Messages.Exceptions.DoubleAwait, pool.UnsafeGet(prevRootIndex).GetMethodName(), nextTopInfo.GetMethodName()));
            Dev.RuntimeAssert(nextTopInfo.IsTop, string.Format(Messages.Exceptions.AwaitingWhileAwaited, pool.UnsafeGet(prevRootIndex).GetMethodName(), nextTopInfo.GetMethodName()));
            var prevOffset = prevTopInfo.Offset;
            var nextOffset = nextTopInfo.Offset;

            // band の繋ぎ変え：実行
            SetIndexOnBand(prevOffset, INVALID_INDEX);
            SetIndexOnBand(nextOffset, prevTopIndex);
            prevTopInfo.Offset = nextOffset;
            nextTopInfo.Offset = INVALID_OFFSET;
        }

        [MethodImpl(MethodImplOptions.NoInlining)] // UnsafePop を呼ぶので
        void UnsafeFreeCore(int index)
        {
            UnsafePop(index);
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            pool.UnsafeGet(index).Free();
            pool.UnsafeGet2(index).Free();
            pool.UnsafeFree(index);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] // UnsafeFreeCore からしか呼ばれないので
        void UnsafePop(int index)
        {
            // 必要な情報取得
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var info = ref pool.UnsafeGet(index);
            ref var info2 = ref pool.UnsafeGet2(index);
            var offset = info.Offset;

            // 単体なら band から外すだけ
            if (info2.Next == index)
            {
                SetIndexOnBand(offset, INVALID_INDEX);
                return;
            }

            // リングから外す
            var prevIndex = info2.Prev;
            var nextIndex = info2.Next;
            ref var prevInfo2 = ref pool.UnsafeGet2(prevIndex);
            ref var nextInfo2 = ref pool.UnsafeGet2(nextIndex);
            prevInfo2.Next = nextIndex;
            nextInfo2.Prev = prevIndex;

            // 先頭じゃないならここまで
            if (offset == INVALID_OFFSET) { return; }

            // 次を topArtray に設定する
            SetIndexOnBand(offset, nextIndex);
            ref var nextInfo = ref pool.UnsafeGet(nextIndex);
            nextInfo.Offset = offset;
        }

        internal bool Boot(Story.Task task)
        {
            if (!task.IsValid)
            {
                Dev.LogException(new(string.Format(Messages.Exceptions.CannotOperateInvalidTask)));
                return false;
            }

            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            var rootIndex = task.Id.Index;
            ref var rootInfo = ref pool.UnsafeGet(rootIndex);
            ref var rootInfo2 = ref pool.UnsafeGet2(rootIndex);

            var topIndex = rootInfo2.Next;
            ref var topInfo = ref pool.UnsafeGet(topIndex);

            Dev.ValidateManualTask(ref rootInfo, ref topInfo, Messages.Exceptions.AlreadyBooted);

            // 削除要求されたタスクが起動しようとした
            // if (GetRunningInfo().WillCancel) { return false; } // 終了を返す...なんでコメントアウトしてるんだっけ？

            // オーナーが設定されていなければ自身を起動したタスクと同じオーナーを設定する...ここはユーザに明示させたほうがいい？
            if (rootInfo.Owner is null)
            {
                var owner = GetRunningInfo().Owner;
                if (owner == null) // 偽装nullで判定（キャンセルされたタスクの最後っ屁も弾く）
                {
                    Dev.Assert(false, Messages.Exceptions.OwnerCannotBeNull);
                    return false;
                }
                SyncOwner(task, owner);
            }

            rootInfo.IsPinned = false; // ピン留めを外す

            // 実行
            var offset = topInfo.Offset; // 元の位置を退避
            if (UnsafeInvokeChain(topIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
            {
                // switch する
                var toBandNo = LastAwaitBandNo;
                if (toBandNo == SAME_BAND)
                {
                    toBandNo = GetBandNo(offset); // 現状維持 or 一時停止中なら起動したバンドへ。
                    if (toBandNo < 0) { toBandNo = 0; } // タスク外で起動したら Update 層へ。
                }
                SwitchBand(offset, toBandNo);

                return true;
            }
            else
            {
                // 例外が残っていたら投げる
                TryThrowException();

                return false;
            }
        }

        internal bool MoveNext(Story.Task task)
        {
            if (!task.IsValid) { return false; }

            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            var rootIndex = task.Id.Index;
            ref var rootInfo = ref pool.UnsafeGet(rootIndex);
            ref var rootInfo2 = ref pool.UnsafeGet2(rootIndex);

            var topIndex = rootInfo2.Next;
            ref var topInfo = ref pool.UnsafeGet(topIndex);

            Dev.ValidateManualTask(ref rootInfo, ref topInfo, Messages.Exceptions.CannotMoveNextAutoTask);

            // 削除要求されたタスクが起動しようとした
            if (GetRunningInfo().WillCancel) { return false; } // 終了を返す

            if (IsRunningValid)
            {
                // 呼び出し元を設定（結局復元するならIdの状態で持ってもよさそう...）
                this.manualBand[topInfo.Offset].Caller = new(pool.UnsafeGetId(this.runningIndex));
                rootInfo.IsPinned = false; // ピン留めを外す（タスク外で呼ぶならキープ状態を維持したいのでココ）
            }

            // 実行
            if (UnsafeInvokeChain(topIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
            {
                // 手動タスクは switch しない（他タスクから呼び出されているときはどの道そこで await Yield されているし）。
                // SwitchBand(offset, LastAwaitBandNo);

                return true;
            }
            else
            {
                // 例外が残っていたら投げる
                TryThrowException();

                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)] // UnsafePushChain を呼ぶので
        internal bool IsNotCompleted(Story.Task task)
        {
            Dev.Assert(IsRunningValid);

            Dev.RuntimeAssert(task.IsValid, string.Format(Messages.Exceptions.CannotOperateInvalidTaskFormat, task));

            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            var rootIndex = task.Id.Index;
            ref var rootInfo = ref pool.UnsafeGet(rootIndex);
            ref var rootInfo2 = ref pool.UnsafeGet2(rootIndex);

            var topIndex = rootInfo2.Next;
            ref var topInfo = ref pool.UnsafeGet(topIndex);

            Dev.ValidateManualTask(ref rootInfo, ref topInfo, Messages.Exceptions.CannotAwaitAutoTask);

            // 削除要求されたタスクが起動しようとした
            ref var runningInfo = ref GetRunningInfo();
            if (runningInfo.WillCancel) { return false; } // 終了を返す

            // オーナーが設定されていなければ
            if (rootInfo.Owner is null)
            {
                var owner = runningInfo.Owner;
                if (owner is not null) // 自身を起動したタスクにオーナーが設定されていれば（偽装nullなオーナーであっても）
                {
                    Dev.Assert(!runningInfo.IsPinned, "キャンセルされたタスクから起動する場合はオーナーを設定してください");
                        // 手動タスクからの起動の場合、オーナー設定ありでキープ状態はありえない。
                    SyncOwner(task, owner);
                }
            }

            rootInfo.IsPinned = false; // ピン留めを外す

            // 実行
            if (UnsafeInvokeChain(topIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
            {
                // ここでは switch しない（呼び出し元で switch させる）
                // SwitchBand(offset, LastAwaitBandNo);

                // 前へ積む（無駄になってもいいなら、先に積んで stopIndex で止めてもよい）
                UnsafePushChain(rootIndex, this.runningIndex);

                return true;
            }
            else
            {
                // 握りつぶしちゃダメ！呼び出し元へ伝える
                // CaptureResult();
                // CaptureException();

                return false;
            }
        }

        internal void SetResult()
        {
            Dev.Assert(this.IsRunningValid);
            this.GetRunningInfo().IsRunning = false;
            this.runningResult = default; // 必要？
        }

        internal void SetResult<R>(R result)
        {
            Dev.Assert(this.IsRunningValid);
            this.GetRunningInfo().IsRunning = false;

            // 結果格納
            var handle = Piece.Ref.Handle.Alloc<R>();
            handle.Get<R>() = result;
            this.runningResult = handle;
        }

        internal void SetException(Exception e)
        {
            SetResult();

            // 例外格納
            if (e != CanceledException.Shared)
            {
                CaptureException();
                this.runningException = e;
            }
        }

        internal void GetResult()
        {
            CaptureResult();
            var e = this.runningException;
            if (e != null)
            {
                this.runningException = null;
                // ここで投げた例外は（利用者に握りつぶされなければ）SetException で受け取る
                if (e == CanceledException.Shared)
                {
                    IsCanceled = true;
                    if (TaskCancelMode == Story.CancelMode.Safe) { throw e; }
                }
                else { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e).Throw(); }
            }
        }

        internal R GetResult<R>()
        {
            R result = default;
            HasValidResult = !this.runningResult.IsEmpty; // 厳密な型チェックをしていないので必ず SetResult と1対1で呼ばれる必要がある
            if (HasValidResult)
            {
                result = this.runningResult.Get<R>();
                this.runningResult.Free();
                this.runningResult = default;
            }

            GetResult();

            return result;
        }

        internal void Free(Story.Task task)
        {
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            if (!pool.IsValid(task.Id)) { return; }

            // 先頭までキャンセル指示
            var index = task.Id.Index;
            var stopIndex = INVALID_INDEX;
            ref var info = ref pool.UnsafeGet(index);
Dev.LoopBreak.Init();
            while (true)
            {
Dev.LoopBreak.Check(task.ToString());
                info.WillCancel = true;
                if (info.IsTop) { break; }
                ref var info2 = ref pool.UnsafeGet2(index);
                if (stopIndex == INVALID_INDEX) { stopIndex = info2.Next; }
                index = info2.Prev;
                info = ref pool.UnsafeGet(index);
            }

            if (info.IsRunning) { return; }

            if (stopIndex == index) { stopIndex = INVALID_INDEX; }

            // キャンセル実行（即処理するため。実行中タスクなら終わった後に処理される）
            UnsafeInvokeChain(index, stopIndex); // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。

            // 結果とキャンセルは渡さない
            CaptureResult();
            CaptureException();
        }

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
        internal int BandCountForDebug() => this.bandArray.Length;

        internal int TopCountForDebug() => this.manualBand.Count;
        internal int TopCountForDebug(int bandNo) => this.bandArray[bandNo].Count;

        internal int TopIndexForDebug(int rawOffset) => this.manualBand[rawOffset].Index;
        internal int TopIndexForDebug(int bandNo, int rawOffset) => this.bandArray[bandNo][rawOffset].Index;

        internal Story.Task GetCallerForDebug(int rawOffset) => this.manualBand[rawOffset].Caller;
#endif
    }
}
