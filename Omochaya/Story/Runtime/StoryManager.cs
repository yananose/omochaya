// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryManager.cs" company="Omochaya">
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
    using HiddenPiece;

/*

タスク解放・キャンセル時の挙動（設計仕様メモ）
1. キャンセル予約（Free()）の基本動作
    ・Free(task) が呼ばれると、対象タスクおよびその子方向（Prev 方向）に連なる全タスクに WillCancel = true を立てる。
    ・対象チェインが現在実行中（IsRunning == true）の場合
        ・WillCancel フラグを立てるだけで即時リターンする。
        ・現在実行中の MoveNext() を抜けた直後の同一フレーム内で CancelMode.Drop ならそのまま解放する。
            CancelMode.Safe なら次に実行した時にキャンセル例外が投げられる。
            CancelMode.DontThrow は何もしないので利用者側で IsCanceled を見てタスクを終了させること。
    ・対象チェインが現在実行中でない（IsRunning == false）場合
        ・そのチェインの先頭（IsTop）から UnsafeInvokeChain() を即座に実行し、対象タスク（task）まで処理を進める。
2. UnsafeInvokeChain() におけるキャンセル実行ルール
ShouldCancel(=IsCanceled) が成立しているタスクに到達した際の挙動は、TaskCancelMode によって分岐する。
    ・CancelMode.Drop の場合
        ・タスクを再開（InvokeCore）せず、そのまま解放（UnsafeFreeCore）して即削除する。
    ・CancelMode.Safe の場合
        ・まだ一度も実行されていない（!IsStarted）場合は、再開せず即解放する。
        ・すでに開始済み（IsStarted）の場合は、再開直後の GetResult() でキャンセル例外を投げる。ShouldCancel は解除されないので、await したい場合は Uncancel() すること。task.MoveNext() の場合は Uncancel() しておかないと再びキャンセル例外が投げられるので注意。
    ・CancelMode.DontThrow の場合
        ・まだ一度も実行されていない（!IsStarted）場合は、再開せず即解放する。
        ・すでに開始済み（IsStarted）の場合は、そのまま再開するので、利用者側で IsCanceled を見てタスクを終了させること。
3. 再開後（GetResult()）と例外・結果の伝播ルール
    ・再開時の GetResult()
        ・CancelMode.Safe かつ ShouldCancel の場合、GetResult() 内で CanceledException をスローする。
        ・CancelMode.DontThrow の場合は例外を投げず、そのままタスクの処理を再開する（ただし IsCanceled は立ったまま）。
    ・タスク実行中の状態操作・キャンセル制御
        ・実行中のタスク内から自身のキャンセル状態（IsCanceled）を参照できる。
        ・実行中のタスク内から Uncancel()（キャンセルを取り消して続行する）ことができる。
        ・呼び出し元（実行中タスク）に IsCanceled が立っている状態では、新規の task.MoveNext()・await task は即座に失敗（false）する。
            ・task.MoveNext() は即時終了時に呼び出し元の GetResult() を通すため、
                呼び出し元が Safe モードならその場で CanceledException がスローされる（await task は GetResult() での再開時に同様にスローされる）。
    ・完了・例外捕捉時の終了処理
        ・キャンセル例外を catch して続行した場合：Uncancel() して完遂すれば SetResult() で HasValidResult = true となり、
            Uncancel()せずに終了すれば HasValidResult = false となる。
        ・catch しなかった（または別例外が発生した）場合：ステートマシンから SetException(e) に入り、HasValidResult = false でタスクを終了・解放する。
            ・e が CanceledException の場合は破棄（握りつぶし）する。
            ・それ以外の通常例外は runningException に保持し、親タスクの GetResult() で再スロー（親がいなければ後述の DropResult() でログ出力）する。
        ・親タスクは再開直後の HasValidResult() を見て、子タスクが完遂したか中断されたかを判定する。
4. 結果・例外の最終クリーンアップ（DropResult()）
    ・自動タスクの更新（BandInvoke）、手動タスクのクリーンアップ（manualBand.Compact）、Free() からの UnsafeInvokeChain() において、
        チェイン上のタスクがすべて終了してバンド移動（SwitchBand）を行わなかった場合は、
        必ず DropResult() を呼んでマネージャが保持している未回収の結果（runningResult の解放）および未処理の例外を破棄（runningException のログ出力・クリア）する。

*/



    class StoryManager
    {
        // statics

#if UNITY_EDITOR
        static StoryManager shared;
        static StoryManager()
        {
            Init();
            Piece.DomainReloadResetter.Register(Init);
        }
        static void Init() => shared = new();
        internal static StoryManager Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => shared; }
#else
        internal static readonly StoryManager Shared = new();
#endif

        class CanceledException : Exception
        {
            internal static readonly CanceledException Shared = new CanceledException();
            CanceledException() : base(Messages.Exceptions.TaskCanceled) { }
        }

        // const

        internal const int BAND_TYPE_SHIFT = 32 - 4; // なので rawOffset の有効範囲は 1 << 28 まで。

        internal const int BAND_TYPE_MASK = -1 << BAND_TYPE_SHIFT;

        internal const int BAND_TYPE_MANUAL = 0 << BAND_TYPE_SHIFT; // 手動更新 & 初期位置

        const int INVALID_INDEX = -1;
        internal const int INVALID_OFFSET = -1;
        const int PENDING_OFFSET = -2;
        internal const int MANUAL_BAND_NO = -1;
        internal const int SAME_BAND = -2;
        const int INVALID_BAND_NO = -3;

        // fields
        StoryBand<ManualTop> manualBand;
        StoryBand<AutoTop>[] bandArray;
        int frameCount;
        int updateOffset;
        int runningIndex = INVALID_INDEX;
        int runningBandNo = INVALID_BAND_NO;
        Exception runningException = null;
        Piece.Ref.Handle runningResult;
        internal int LastAwaitBandNo; // 一番最後に設定された type。タスクが終了したときは参照しない。つまりゴミを気にする必要はない。
        internal bool HasValidResult; // 正常終了フラグとして見る
        Story.CancelMode defaultCancelMode;

        // properties

        internal bool IsPrepared
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this.manualBand.IsValid;
        }

        internal bool IsRunningValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this.runningIndex != INVALID_INDEX;
        }

        ref StoryBand<AutoTop> AutoBand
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

#if (OMOCHAYA_DEBUG && !OMOCHAYA_NO_DEBUG) || UNITY_EDITOR // テストで使用するので OMOCHAYA_NO_DEBUG でも UNITY_EDITOR なら有効。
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
        StoryManager()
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
        internal void TryCustom() => Custom(Story.DEFAULT_BAND_COUNT, Story.DEFAULT_CAPACITY, false);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Custom(int bandCount, int capacity , bool warning = true)
        {
            if (IsPrepared)
            {
                if (warning) { Dev.LogWarning(Messages.Warnings.CannotCustomizeAfterStart); }
                return;
            }

            Dev.Assert(1 <= bandCount && bandCount <= 7, Messages.Exceptions.InvalidBandCount, bandCount);

            // band
            this.manualBand.Expand(capacity);
            this.bandArray = new StoryBand<AutoTop>[bandCount];
            for (int i=0; i<bandCount; ++i)
            {
                this.bandArray[i] = new (GetBandType(i));
                this.bandArray[i].Expand(capacity);
            }

            // info
            Piece.Pool<TaskInfo, TaskInfo2>.Shared.Expand(capacity);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool IsManualBand(int offset) => (offset & BAND_TYPE_MASK) == BAND_TYPE_MANUAL;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ref TaskInfo GetRunningInfo()
        {
            if (this.runningIndex == INVALID_INDEX) { return ref TaskInfo.Invalid; }
            else { return ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(this.runningIndex); }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ref TaskInfo2 GetRunningInfo2()
        {
            if (this.runningIndex == INVALID_INDEX) { return ref TaskInfo2.Invalid; }
            else { return ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet2(this.runningIndex); }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void WarmupRunning(int count)
        {
            Dev.Assert(this.runningIndex != INVALID_INDEX);
            Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(this.runningIndex).Warmup(count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void UnsafeBy(int index, Story.Task caller)
        {
            Dev.Assert(caller.IsValid, Messages.Exceptions.CannotOperateInvalidTaskArgument);
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var info = ref pool.UnsafeGet(index);
            var offset = info.Offset;
            // if (offset == INVALID_OFFSET) { return; }
            // if ((offset & BAND_TYPE_MASK) != BAND_TYPE_MANUAL) { return; }
            if (this.manualBand.Count <= (uint)offset) { return; } // まとめて判定
            this.manualBand[offset].Caller = caller;
            info.IsPinned = false; // ピン留めは外す！
        }

        internal void UnsafeSyncOwner(int index, Component owner)
        {
            Dev.Assert(owner is not null, Messages.Exceptions.OwnerCannotBeNull);

            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var info = ref pool.UnsafeGet(index);
            if (!info.IsTop && info.Owner is not null)
            {
                Dev.LogException(Messages.Exceptions.CannotChangeOwnerWhileAwaiting);
                return;
            }

            // 自身から子方向へオーナー未設定の連続したタスクに同じオーナーを設定する（自身がtopならオーナー変更も受け付ける）
var loopBreak = StoryDev.LoopBreak.Create();
            while (true)
            {
loopBreak.Check(info);
                info.SetOwner(owner);
                if (info.IsTop) { return; }
                index = pool.UnsafeGet2(index).Prev;
                Dev.Assert(index != INVALID_INDEX);
                info = ref pool.UnsafeGet(index);
                if (info.Owner is not null) { return; }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RunningTaskSyncOwner(Component owner)
        {
            Dev.Assert(owner != null);
            if (IsRunningValid)
            {
                UnsafeSyncOwner(this.runningIndex, owner);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void UnsafeAt(int index, Component owner)
        {
            Dev.Assert(owner is not null, Messages.Exceptions.OwnerCannotBeNull);
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var info = ref pool.UnsafeGet(index);
            var offset = info.Offset;
            Dev.Assert((uint)offset < this.manualBand.Count, Messages.Exceptions.CannotUseOutsideManualTask);
            this.manualBand[offset].Caller = default; // 起動タスク解除
            UnsafeSyncOwner(index, owner);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void UnsafeKeep(int index)
        {
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var info = ref pool.UnsafeGet(index);
            var offset = info.Offset;
            Dev.Assert((uint)offset < this.manualBand.Count, Messages.Exceptions.CannotUseOutsideManualTask);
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
            if (!IsPrepared) { return; }
            FrameCheckDisable();

            BandInvoke(0, this.updateOffset);
            this.updateOffset = INVALID_OFFSET;

            AutoBand.Compact();

            this.manualBand.Compact();

            // 次が遠いのでここで放す
            DropResult();

            FrameCheckEnable();
        }

        internal void BandUpdate(int bandNo)
        {
            Dev.Assert(0 < bandNo, Messages.Exceptions.NotSupportedBandUpdate, bandNo);
            if (!IsPrepared) { return; }
            Dev.Assert((uint)bandNo < (uint)this.bandArray.Length, Messages.Exceptions.InvalidBandCount, bandNo);

            FrameCheckDisable();

            BandInvoke(bandNo, this.bandArray[bandNo].Count);
            this.bandArray[bandNo].Compact();

            // 次が遠いのでここで放す
            DropResult();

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
            this.runningBandNo = bandNo;
            ref var band = ref this.bandArray[bandNo];
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            while (0 < rawOffset)
            {
                var topIndex = band[--rawOffset].Index; // タスクの実行順を後着優先にしたいので逆順
                if (topIndex == INVALID_INDEX) { continue; } // ほぼ false
                HasValidResult = false; // クリア（子が外部でFree()されていた時に必要になる）
                if (UnsafeInvokeChain(topIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
                {
                    // switch する（ SwitchToLastAwaitBand と同じだが最速で回すためにベタ書き）
                    var toBandNo = LastAwaitBandNo;
                    if (toBandNo == bandNo) { continue; }
                    if (toBandNo == SAME_BAND) { continue; } // 一時停止中なら更新しない
                    topIndex = band[rawOffset].Index; // 同じとは限らない
                    band[rawOffset].Index = INVALID_INDEX;
                    AddTopOnBand(ref pool.UnsafeGet(topIndex), topIndex, toBandNo);
                }
                else { DropResult(); }
            }
            this.runningBandNo = INVALID_BAND_NO;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void UnsafeCancelManualChain(int topIndex)
        {
            // チェインをたどりながら全てキャンセル要求
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var topInfo = ref pool.UnsafeGet(topIndex);
var loopBreak = StoryDev.LoopBreak.Create();
            while (true)
            {
loopBreak.Check(topInfo);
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
                SwitchToLastAwaitBand(offset);
            }
            else { DropResult(); }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void SwitchToLastAwaitBand(int offset)
        {
            Dev.Assert(offset != INVALID_OFFSET); // 明確な無効しか弾けないが...

            var toBandNo = LastAwaitBandNo;
            if (toBandNo == SAME_BAND)
            {
                toBandNo = GetBandNo(offset);
                // 手動タスクなら自身を起動したタスクと同じ層へ。タスク外で起動したら Update 層へ。（タスク削除時は同じ削除を実行したタスクと同じバンドに移動する点に注意）
                if (toBandNo == MANUAL_BAND_NO) { toBandNo = this.runningBandNo != INVALID_BAND_NO ? this.runningBandNo : 0; }
            }

            SwitchBand(offset, toBandNo);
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
        void AddTopOnBand(ref TaskInfo topInfo, int topIndex, int toBandNo)
        {
            Dev.Assert((uint)toBandNo < (uint)this.bandArray.Length, Messages.Exceptions.InvalidBandCount, toBandNo);
            topInfo.Offset = this.bandArray[toBandNo].Add(topIndex);
        }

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
                Dev.LogWarning(Messages.Warnings.UnhandledResult, this.runningResult);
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
                var runningException = this.runningException;
                this.runningException = null;
                Dev.LogException(runningException);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool IsCanceledException(Exception e)  => e == CanceledException.Shared;

        // ここから出ると
        // 「(自身以外も含めて)info 配列等のアドレスが変わってる」
        // 可能性がある。また、解放されてなくても topIndex が指すタスクは
        // 「await Story.Task して top ではなくなっている」
        // 可能性がある
        // MoveNext() で再帰する
        bool UnsafeInvokeChain(int topIndex, int stopIndex = INVALID_INDEX)
        {
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var topInfo = ref pool.UnsafeGet(topIndex);

            if (topInfo.IsRunning) { return true; } // 実行中ならスキップ（Freeから呼ばれた時にあり得る）

            var offset = topInfo.Offset;
            Dev.Assert(0 <= offset);

var loopBreak = StoryDev.LoopBreak.Create();
            while (true)
            {
loopBreak.Check(topInfo);

                Dev.Assert(!topInfo.IsRunning);


                var shouldCancel = topInfo.ShouldCancel;

                // 一時停止中
                if (!shouldCancel &&
                    topInfo.UnsafeIsPaused) // shouldCancel == false なので IsDestroyed の再チェックは不要
                {
                    LastAwaitBandNo = SAME_BAND; // await Story.YieldSame と同じ扱い。移動先は UnsafeInvokeChain の呼び出し元で決める
                    return true; // 継続
                }

                // 重ーいので無駄を省きたーい
                if (!UnsafeCancelIfNeed(ref topInfo, topIndex, shouldCancel) &&
                    InvokeCore(ref topInfo, topIndex) && // これ以降は全infoおよび先頭は変わってる可能性があるので取得し直すこと。
                    !UnsafeCancelIfNeed(GetIndexOnBand(offset))) // InvokeCore 内で Free() された。
                        // GetResult() を通る保証がないので Safe でのキャンセルは保証できない...ここでキャンセルできなかったものは次回実行時に行うという使用にするしかないか...
                {
                    return true; // 継続
                }

                // 次
                topIndex = GetIndexOnBand(offset);
                if (topIndex == stopIndex) { return false; }
                topInfo = ref pool.UnsafeGet(topIndex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool UnsafeCancelIfNeed(int topIndex)
        {
            ref var topInfo = ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(topIndex);
            return UnsafeCancelIfNeed(ref topInfo, topIndex, topInfo.ShouldCancel);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool UnsafeCancelIfNeed(ref TaskInfo topInfo, int topIndex, bool shouldCancel)
        {
            if (shouldCancel &&
                (!topInfo.IsStarted || topInfo.TaskCancelMode == Story.CancelMode.Drop))
            {
                DropResult(); // GetResult をスキップするので SetResult の内容をクリア

                UnsafeFreeCore(topIndex);
                return true;
            }

            return false;
        }

        // ここから出ると
        // 「(自身以外も含めて)info 配列等のアドレスが変わってる」
        // 「await Story.Task して top ではなくなっている」
        // 可能性がある
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool InvokeCore(ref TaskInfo topInfo, int topIndex)
        {
            Dev.Assert(!topInfo.IsRunning);
            topInfo.IsRunning = true; // InvokeCore の後で見て下ろす
            var parentIndex = this.runningIndex;
            this.runningIndex = topIndex;
            topInfo.Run(); // これ以降は全infoおよび先頭は変わってる可能性があるので取得し直すこと。
            this.runningIndex = parentIndex;

            ref var info = ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(topIndex);
            if (info.IsRunning)
            {
                info.IsRunning = false;
                Dev.Assert(this.runningException == null);
                Dev.Assert(this.runningResult.IsEmpty);
                return true; // 継続
            }

            UnsafeFreeCore(topIndex);
            return false;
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
            Dev.RuntimeAssert(prevTopInfo.IsTop, Messages.Exceptions.DoubleAwait, pool.UnsafeGet(prevRootIndex), nextTopInfo);
            Dev.RuntimeAssert(nextTopInfo.IsTop, Messages.Exceptions.AwaitingWhileAwaited, pool.UnsafeGet(prevRootIndex), nextTopInfo);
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
            HasValidResult = false; // クリア（このタスクの結果を見る時のゴミをなくす。なのでタスク内で Start した場合は必ずここまで通す必要がある！）
            if (!task.IsValid)
            {
                Dev.LogException(Messages.Exceptions.CannotOperateInvalidTask);
                return false;
            }

            // 必要な情報をローカル変数へ退避
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            var rootIndex = task.Id.Index;
            ref var rootInfo = ref pool.UnsafeGet(rootIndex);
            ref var rootInfo2 = ref pool.UnsafeGet2(rootIndex);
            var topIndex = rootInfo2.Next;
            ref var topInfo = ref pool.UnsafeGet(topIndex);
            ref var runningInfo = ref GetRunningInfo();
            StoryDev.ValidateManualTask(ref rootInfo, ref topInfo, Messages.Exceptions.AlreadyBooted);

            // オーナーが設定されていなければ自身を起動したタスクと同じオーナーを設定する...ここはユーザに明示させたほうがいい？
            if (rootInfo.Owner is null)
            {
                Dev.Assert(runningInfo.Owner != null, Messages.Exceptions.OwnerNotSet);
                UnsafeSyncOwner(rootIndex, runningInfo.Owner);
            }

            // ピン留めを外す
            rootInfo.IsPinned = false;

            // 実行
            var offset = topInfo.Offset; // 元の位置を退避
            if (UnsafeInvokeChain(topIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
            {
                // switch する（元が手動タスクなので必ず他所へ行く）
                SwitchToLastAwaitBand(offset);

                return true; // 継続
            }

            // 結果は捨てる
            DropResult();

            return false;
        }

        internal bool MoveNext(Story.Task task)
        {
            HasValidResult = false; // クリア（このタスクの結果を見る時のゴミをなくす。なのでタスク内で MoveNext した場合は必ずここまで通す必要がある！毎回叩くので最重要！！！）
            if (!task.IsValid) { return false; }

            // 必要な情報をローカル変数へ退避
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            var rootIndex = task.Id.Index;
            ref var rootInfo = ref pool.UnsafeGet(rootIndex);
            ref var rootInfo2 = ref pool.UnsafeGet2(rootIndex);
            var topIndex = rootInfo2.Next;
            ref var topInfo = ref pool.UnsafeGet(topIndex);
            ref var runningInfo = ref GetRunningInfo();
            StoryDev.ValidateManualTask(ref rootInfo, ref topInfo, Messages.Exceptions.CannotMoveNextAutoTask);

            if (runningInfo.ShouldCancel)
            {
                Dev.LogWarning(Messages.Warnings.SkipMoveNextDueToCancel, runningInfo, task.Info());
                // return true; // 直後に await Yield していることが多いが絶対ではないので...
            }
            else
            {
                // 呼び出し元を設定
                if (IsRunningValid)
                {
                    this.manualBand[topInfo.Offset].Caller = new(pool.UnsafeGetId(this.runningIndex)); // 結局復元するならIdの状態で持ってもよさそう...

                    // ピン留めを外す（タスク外で呼ぶならキープ状態を維持したいのでココ）
                    rootInfo.IsPinned = false;
                }

                // 実行
                if (UnsafeInvokeChain(topIndex))// これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
                {
                    if (GetRunningInfo().ShouldCancel)
                    {
                        Dev.LogWarning(Messages.Warnings.AbortMoveNextDueToCancel, GetRunningInfo(), task.Info());
                        // return true; // 直後に await Yield していることが多いが絶対ではないので...
                    }
                    else
                    {
                        return true; // 継続
                    }
                }
            }

            // SetResultの内容を受け取る。戻り値は受け取れない（としているけどハンドル返してもいいかもね）
            GetResult();

            return false;
        }

        internal bool IsNotCompleted(Story.Task task)
        {
            HasValidResult = false; // クリア（このタスクの結果を見る時のゴミをなくす。なのでタスク内で await した場合は必ずここまで通す必要がある！）
            Dev.Assert(IsRunningValid);

            Dev.RuntimeAssert(task.IsValid, Messages.Exceptions.CannotOperateInvalidTaskFormat, task);

            // 必要な情報をローカル変数へ退避
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            var rootIndex = task.Id.Index;
            ref var rootInfo = ref pool.UnsafeGet(rootIndex);
            ref var rootInfo2 = ref pool.UnsafeGet2(rootIndex);
            var topIndex = rootInfo2.Next;
            ref var topInfo = ref pool.UnsafeGet(topIndex);
            ref var runningInfo = ref GetRunningInfo();
            StoryDev.ValidateManualTask(ref rootInfo, ref topInfo, Messages.Exceptions.CannotAwaitAutoTask);

            if (runningInfo.ShouldCancel)
            {
                Dev.LogWarning(Messages.Warnings.SkipAwaitDueToCancel, runningInfo, task.Info());

                LastAwaitBandNo = SAME_BAND;
                return true; // マネージャに処理を返して解放処理を行う
            }
            else
            {
                // オーナーが設定されておらず自身を起動したタスクにオーナーが設定されていれば（偽装nullなオーナーであっても）そのオーナーを設定
                if (rootInfo.Owner is null)
                {
                    var owner = runningInfo.Owner;
                    if (owner is not null) { UnsafeSyncOwner(rootIndex, owner); }
                }

                // ピン留めを外す
                rootInfo.IsPinned = false;

                // 実行
                if (UnsafeInvokeChain(topIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
                {
                    if (GetRunningInfo().ShouldCancel)
                    {
                        Dev.LogWarning(Messages.Warnings.AbortAwaitDueToCancel, GetRunningInfo(), task.Info());

                        LastAwaitBandNo = SAME_BAND;
                        return true; // マネージャに処理を返して解放処理を行う
                    }
                    else
                    {
                        // 前へ積む
                        UnsafePushChain(rootIndex, this.runningIndex);

                        return true; // 継続
                    }
                }
            }

            // GetResult(); // 呼び出し元でやる

            return false;
        }

        // 自身の結果を親に伝える（info を manager に移す）
        internal void SetResult()
        {
            Dev.Assert(this.IsRunningValid);
            ref var runningInfo = ref GetRunningInfo(); // child
            runningInfo.IsRunning = false;
            HasValidResult = !runningInfo.ShouldCancel;
            CaptureResult();
        }
        internal void SetResult<R>(R result)
        {
            SetResult();

            // 結果格納
            var handle = Piece.Ref.Handle.Alloc<R>();
            handle.Get<R>() = result;
            this.runningResult = handle;
        }

        // 自身の例外(GetResultで仲介した子の例外を含む)を親に伝える（info と e を managerに移す）
        internal void SetException(Exception e)
        {
            SetResult();
            HasValidResult = false; // 不正終了

            // キャンセル例外以外の例外を伝える（キャンセル例外は HasValidResult = false の時点で役目を終えている）
            if (e != CanceledException.Shared)
            {
                CaptureException();
                this.runningException = e;
            }
        }

        // 子の結果を受け取る（manager を参照する）
        internal void GetResult()
        {
            CaptureResult();

            // 子から受け取った例外（リレーする（利用者に握りつぶされなければ））
            var e = this.runningException;
            if (e != null)
            {
                this.runningException = null;
                Dev.Assert(e != CanceledException.Shared);
                // ここで投げた例外は（利用者に握りつぶされなければ）親のSetException で受け取る
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e).Throw();
            }

            // 自身がキャンセルが予定されているなら必要に応じてキャンセル例外を投げたりする
            ref var runningInfo = ref GetRunningInfo(); // parent
            if (runningInfo.ShouldCancel)
            {
                // Dev.Log("キャンセル予定に従いオーナー依存を解除したので利用者が責任を持って終了させること"); // やらない。全部利用者に任せるので、finally で await とかしたいときは Uncancel してください
                // runningInfo.Uncancel();

                // ここで投げた例外は（利用者に握りつぶされなければ）親のSetException で受け取る
                if (runningInfo.TaskCancelMode == Story.CancelMode.Safe) { throw CanceledException.Shared; }
            }
        }

        // 子の結果を捨てる
        void DropResult()
        {
            HasValidResult = false; // UnsafeCancelIfNeed 等で必要
            CaptureResult();
            CaptureException();
        }

        internal R GetResult<R>()
        {
            R result = default;
            if (!this.runningResult.IsEmpty) // 厳密な型チェックをしていないので必ず SetResult と1対1で呼ばれる必要がある
            {
                if (HasValidResult) { result = this.runningResult.Get<R>(); }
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
var loopBreak = StoryDev.LoopBreak.Create();
            while (true)
            {
loopBreak.Check(task);
                ref var info = ref pool.UnsafeGet(index);
                info.WillCancel = true;
                if (info.IsTop)
                {
                    if (info.IsRunning)
                    {
                        Dev.Log(Messages.DebugInfo.SelfStoppedLog);
                        return; // 実行中タスクなら終わった後にキャンセル実行
                    }
                    break;
                }
                index = pool.UnsafeGet2(index).Prev;
            }

            // キャンセルをどこで止めるか
            var stopIndex = pool.UnsafeGet2(task.Id.Index).Next;
            if (stopIndex == index) { stopIndex = INVALID_INDEX; } // 直後が先頭なので全体をキャンセル

            // キャンセル実行（即処理するため。実行中タスクなら終わった後に処理される）
            var offset = pool.UnsafeGet(index).Offset;
            if (UnsafeInvokeChain(index, stopIndex)) // これ以前の全infoおよび先頭は変わってる可能性があるので取得し直すこと。
            {
                // 残ったら switch する
                SwitchToLastAwaitBand(offset);
            }
            else { DropResult(); }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool CancelByAwait()
        {
            Dev.Assert(this.runningIndex != INVALID_INDEX);
            ref var info = ref GetRunningInfo();
            info.WillCancel = true;
            return info.TaskCancelMode != Story.CancelMode.Drop;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool BreakByAwait()
        {
            Dev.Assert(this.runningIndex != INVALID_INDEX);
            ref var info = ref GetRunningInfo();
            info.WillCancel = true;
            info.TaskCancelMode = Story.CancelMode.Drop;
            return false;
        }

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
        internal int BandCountForDebug() => this.bandArray != null ? this.bandArray.Length : 0;

        internal int TopCountForDebug() => this.manualBand.Count;
        internal int TopCountForDebug(int bandNo)
            => this.bandArray != null && (uint)bandNo < (uint)this.bandArray.Length ? this.bandArray[bandNo].Count : 0;

        internal int TopIndexForDebug(int rawOffset) => this.manualBand[rawOffset].Index;
        internal int TopIndexForDebug(int bandNo, int rawOffset) => this.bandArray[bandNo][rawOffset].Index;

        internal Story.Task GetCallerForDebug(int rawOffset) => this.manualBand[rawOffset].Caller;

        internal int ActiveTopCountForDebug()
        {
            var active = 0;
            for (var i = 0; i < this.manualBand.Count; ++i)
            {
                if (0 <= this.manualBand[i].Index) { active++; }
            }
            return active;
        }

        internal int ActiveTopCountForDebug(int bandNo)
        {
            if (this.bandArray == null || (uint)this.bandArray.Length <= (uint)bandNo) { return 0; }
            ref readonly var band = ref this.bandArray[bandNo];
            var active = 0;
            for (var i = 0; i < band.Count; ++i)
            {
                if (0 <= band[i].Index) { active++; }
            }
            return active;
        }

#endif
    }
}
