// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryMessages.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Centralizes all system messages, warnings, and UI text to facilitate future localization.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜

namespace Omochaya.HiddenStory
{
    internal static class Messages
    {
#if true
        // ------------------------------------------------------------------------
        // エラー・アサート・例外メッセージ (Exceptions & Assertions)
        // ------------------------------------------------------------------------
        internal static class Exceptions
        {
            internal const string NotSupportedBandUpdate = "Manual と Auto は Story.Update で処理されます。 BandUpdate は対応していません：{0}";
            internal const string NotSupportedAwait = "Story.Task 内で外部のタスク({0})を await することはサポートされていません。";
            internal const string InfiniteLoop = "無限ループ:{0}(RunningTask.Name:{1})";
            internal const string AlreadyAwaited = "{0}:他のタスクに await されている";
            internal const string InvalidExtraOperation = "不正なタスクの Extra を操作しようとした";
            internal const string OwnerCannotBeNull = "owner を null にすることはできません。タスク外で Start するときは owner を指定してください";
            internal const string OwnerNotSet = "オーナーが設定されていません。有効なオーナーを設定してください";
            internal const string CannotChangeOwnerWhileAwaiting = "await中にオーナーの変更はできません";
            internal const string CannotOperateInvalidTaskArgument = "無効なタスクは指定できません";
            internal const string CannotUseOutsideManualTask = "手動タスク以外では使用できません";
            internal const string CannotPinWhenCancelReserved = "キャンセル予約があるのでピン留めできない";
            internal const string CannotKeepTaskWithOwner = "オーナー設定済みのタスクはキープできない";
            internal const string CannotKeepStartedTask = "起動済みのタスクはキープできない";
            internal const string NoCancellationScheduled = "キャンセル予定がありません";
            internal const string AlreadyBooted = "{0}:既に起動されているので Start できない";
            internal const string CannotMoveNextAutoTask = "{0}:自動タスクなので MoveNext できない";
            internal const string CannotAwaitAutoTask = "{0}:自動タスクは await できません。 while (task.IsValid) {{ await Story.Yield; }} してください";
            internal const string DoubleAwait = "await されているのに await された：[{0}] - [{1}]";
            internal const string AwaitingWhileAwaited = "await しているのに await した：[{0}] - [{1}]";
            internal const string TaskCanceled = "タスクがキャンセルされました。";
            internal const string CannotOperateInvalidTask = "無効な（あるいは終了した）タスクは操作できません";
            internal const string CannotOperateInvalidTaskFormat = "無効な（あるいは終了した）タスクは操作できません：{0}";
            internal const string InvalidBandCount = "bandCountは1〜7を指定してください。標準は3です：{0}";
            internal const string CannotSetDefaultCancelModeAfterStart = "使用を開始した後は DefaultCancelMode の指定はできません";
            internal const string CannotSetDontThrowAsDefault = "DefaultCancelMode に DontThrow は指定できません";
            internal const string CannotSetTaskCancelModeOutsideTask = "タスク外で TaskCancelMode の指定はできません";
            internal const string CannotWarmupAllocatedPool = "using(WarmupMode()){{}} 内では割り当て済みのプールを Warmup() できません : {0}";
            internal const string MustWarmupInBlock = "using(WarmupMode()){{}} 内で作成したタスクはブロック内で Warmup() してください";
            internal const string MustWarmupImmediately = "using(WarmupMode()){{}} 内で作成したタスクは Warmup() 以外の目的で使用することはできません。即座に Warmup() してください : {0}";
            internal const string MustSpecifyTaskInWarmupMode = "Warmupモード中に作成したタスクを指定してください";
            internal const string MustDisposeInnerWarmupperFirst = "先に削除すべき StoryWarmupper があります";
            internal const string TimeCacheInjectionFailed = "[TimeCache] プレイヤーループへの挿入に失敗しました。";
            internal const string CompStockNotPrepared = "先に Story.CompStock.Prepare() を呼び出してください";
            internal const string CompStockNotInitialized = "先に Story.CompStock.Init() を呼び出してください";
        }

        // ------------------------------------------------------------------------
        // 警告ログ (Warnings)
        // ------------------------------------------------------------------------
        internal static class Warnings
        {
            internal const string CannotCustomizeAfterStart = "使用を開始した後はカスタムできません";
            internal const string UnhandledResult = "結果が受け取られませんでした：{0}";
            internal const string ResizingAllocatedPool = "割り当て済みのプールをリサイズします。初期容量を指定したい場合は using(WarmupMode()){{}} 内で Warmup() してください : {0}";
            internal const string IgnoredWarmupForAllocatedPool = "割り当て済みのプールを Warmup() しようとしたため無視します : {0}";
            internal const string SkipMoveNextDueToCancel = "キャンセルが予定されているので他のタスクを MoveNext しません：{0} -> {1}";
            internal const string AbortMoveNextDueToCancel = "キャンセルが予定されたので MoveNext を中断します：{0} -> {1}";
            internal const string SkipAwaitDueToCancel = "キャンセルが予定されているので他のタスクを await しません：{0} -> {1}";
            internal const string AbortAwaitDueToCancel = "キャンセルが予定されたので await を中断します：{0} -> {1}";
            internal const string CompStockInstantiateAsyncDelayed = "{0} ({1}) のInstantiateAsyncが間に合わなかった";
            internal const string CompStockComponentAdded = "{0} に {1} が含まれないので追加";
            internal const string CompStockCanceledDuringInstantiate = "({0}) で生成中に終了したのでキャンセル";
            internal const string CompStockDestroyedOnCompletion = "({0}) で生成と同時に終了したので削除";
            internal const string CompStockInvalidStockItem = "[{0}] 在庫の {1} が無効";
            internal const string GenericDepthExceeded =
                "ジェネリックのネスト階層({0})が IL2CPP のデフォルト特殊化上限({1})を超えています。汎用共有コードへのフォールバックによりパフォーマンスが低下する可能性があるため、型引数や構造体のネスト（特に Tween の Ease 加工や Stitch の重ね掛けなど）を浅くするか、await によるタスク分割を検討してください : {2}";
        }

        // ------------------------------------------------------------------------
        // エディタUI・メニュー (Editor UI)
        // ------------------------------------------------------------------------
        internal static class EditorUI
        {
            internal const string TaskMonitor_PlayModeOnly = "Playモードに入ると、実行中のタスクのリアルタイム状況が表示されます。";
            internal const string TaskMonitor_MenuPingOwner = "オーナーを検索";
            internal const string TaskMonitor_MenuForceFree = "強制終了";
            internal const string TaskMonitor_Refresh = "Refresh";
            internal const string TaskMonitor_AutoRefresh = "Auto Refresh";
            internal const string TaskMonitor_EnableTracking = "Enable Tracking";
            internal const string TaskMonitor_TraceNotRecorded = "Creation trace is not recorded. Please enable 'Enable Tracking' in the toolbar.";
            internal const string TaskMonitor_StatAuto = "Auto: {0}";
            internal const string TaskMonitor_StatManual = "Manual: {0}";
            internal const string TaskMonitor_StatLate = "Late: {0}";
            internal const string TaskMonitor_StatFixed = "Fixed: {0}";
            internal const string TaskMonitor_StatWait = "Wait: {0}";
            internal const string TaskMonitor_StatTotal = "Total: {0}";
        }

        // ------------------------------------------------------------------------
        // デバッグテキスト・ToStringフォーマット (Debug Info)
        // ------------------------------------------------------------------------
        internal static class DebugInfo
        {
            internal const string InvalidTask = "[INVALID Task ({0}:{1})]";
            internal const string StatePinned = "[PINNED]";
            internal const string StateDead = "[DEAD]";
            internal const string OwnerNull = "[null]";
            internal const string SelfStoppedLog = "自身か親タスク、あるいは自身を MoveNext() しているタスクを Free() しました。すぐに await Story.Yield してください";
            internal const string WarmupSkippedForRefStateMachine = "ステートマシンに参照が含まれるためStockで管理します。事前確保は行いません";
        }
#else
        // ------------------------------------------------------------------------
        // Exceptions & Assertions
        // ------------------------------------------------------------------------
        internal static class Exceptions
        {
            internal const string NotSupportedBandUpdate = "Manual and Auto are processed by Story.Update. BandUpdate is not supported: {0}";
            internal const string NotSupportedAwait = "Awaiting external tasks ({0}) inside Story.Task is not supported.";
            internal const string InfiniteLoop = "Infinite loop detected: {0} (RunningTask.Name: {1})";
            internal const string AlreadyAwaited = "{0}: Already being awaited by another task.";
            internal const string InvalidExtraOperation = "Attempted to manipulate Extra on an invalid task.";
            internal const string OwnerCannotBeNull = "Owner cannot be null. When starting outside a task, an owner must be specified.";
            internal const string OwnerNotSet = "Owner is not set. Please specify a valid owner.";
            internal const string CannotChangeOwnerWhileAwaiting = "Cannot change owner while awaiting.";
            internal const string CannotOperateInvalidTaskArgument = "Cannot specify an invalid task.";
            internal const string CannotUseOutsideManualTask = "Cannot be used outside of a manual task.";
            internal const string CannotPinWhenCancelReserved = "Cannot pin a task that is scheduled for cancellation.";
            internal const string CannotKeepTaskWithOwner = "Cannot keep a task that already has an owner assigned.";
            internal const string CannotKeepStartedTask = "Cannot keep a task that has already started.";
            internal const string NoCancellationScheduled = "No cancellation is scheduled.";
            internal const string AlreadyBooted = "{0}: Cannot Start because it is already running.";
            internal const string CannotMoveNextAutoTask = "{0}: Cannot call MoveNext on an auto-task.";
            internal const string CannotAwaitAutoTask = "{0}: Auto-tasks cannot be awaited. Please use 'while (task.IsValid) {{ await Story.Yield; }}'.";
            internal const string DoubleAwait = "Awaited while already being awaited: [{0}] - [{1}]";
            internal const string AwaitingWhileAwaited = "Attempted to await while currently awaiting: [{0}] - [{1}]";
            internal const string TaskCanceled = "Task was canceled.";
            internal const string CannotOperateInvalidTask = "Cannot operate on an invalid or already finished task.";
            internal const string CannotOperateInvalidTaskFormat = "Cannot operate on an invalid or already finished task: {0}";
            internal const string InvalidBandCount = "bandCount must be between 1 and 7. The default is 3: {0}";
            internal const string CannotSetDefaultCancelModeAfterStart = "DefaultCancelMode cannot be specified after execution has started.";
            internal const string CannotSetDontThrowAsDefault = "DontThrow cannot be specified for DefaultCancelMode.";
            internal const string CannotSetTaskCancelModeOutsideTask = "TaskCancelMode cannot be specified outside of a task.";
            internal const string CannotWarmupAllocatedPool = "Cannot call Warmup() on an already allocated pool inside using(WarmupMode()){{}} : {0}";
            internal const string MustWarmupInBlock = "Tasks created inside using(WarmupMode()){{}} must be warmed up within the block.";
            internal const string MustWarmupImmediately = "Tasks created inside using(WarmupMode()){{}} cannot be used for any purpose other than Warmup(). Please call Warmup() immediately : {0}";
            internal const string MustSpecifyTaskInWarmupMode = "Please specify a task created during Warmup mode.";
            internal const string MustDisposeInnerWarmupperFirst = "There is an inner StoryWarmupper that must be disposed first.";
            internal const string TimeCacheInjectionFailed = "[TimeCache] Failed to inject into the PlayerLoop.";
            internal const string CompStockNotPrepared = "Please call Story.CompStock.Prepare() first.";
            internal const string CompStockNotInitialized = "Please call Story.CompStock.Init() first.";
        }

        // ------------------------------------------------------------------------
        // Warnings
        // ------------------------------------------------------------------------
        internal static class Warnings
        {
            internal const string CannotCustomizeAfterStart = "Cannot customize after execution has started.";
            internal const string UnhandledResult = "Result was not received (unhandled): {0}";
            internal const string ResizingAllocatedPool = "Resizing an already allocated pool. If you want to specify the initial capacity, please call Warmup() inside using(WarmupMode()){{}} : {0}";
            internal const string IgnoredWarmupForAllocatedPool = "Ignored an attempt to call Warmup() on an already allocated pool : {0}";
            internal const string SkipMoveNextDueToCancel = "Skipping MoveNext on other task because cancellation is scheduled: {0} -> {1}";
            internal const string AbortMoveNextDueToCancel = "Aborting MoveNext because cancellation was scheduled: {0} -> {1}";
            internal const string SkipAwaitDueToCancel = "Skipping await on other task because cancellation is scheduled: {0} -> {1}";
            internal const string AbortAwaitDueToCancel = "Aborting await because cancellation was scheduled: {0} -> {1}";
            internal const string CompStockInstantiateAsyncDelayed = "InstantiateAsync for {0} ({1}) did not complete in time.";
            internal const string CompStockComponentAdded = "{1} was not found on {0}, so it was added.";
            internal const string CompStockCanceledDuringInstantiate = "Canceled instantiation for ({0}) because the task terminated.";
            internal const string CompStockDestroyedOnCompletion = "Destroyed instantiated objects for ({0}) because the task terminated upon completion.";
            internal const string CompStockInvalidStockItem = "[{0}] Stocked item {1} is invalid.";
            internal const string GenericDepthExceeded =
                "Generic nesting depth ({0}) exceeds IL2CPP's default specialization limit ({1}), which may cause fallback to generic sharing and degrade performance. Consider reducing type-argument or struct nesting (especially chaining Tween Ease modifiers or Stitch) or splitting the task with await : {2}";        }

        // ------------------------------------------------------------------------
        // Editor UI
        // ------------------------------------------------------------------------
        internal static class EditorUI
        {
            internal const string TaskMonitor_PlayModeOnly = "Tasks are only displayed during Play Mode.";
            internal const string TaskMonitor_MenuPingOwner = "Ping Owner";
            internal const string TaskMonitor_MenuForceFree = "Force Free Task";
            internal const string TaskMonitor_Refresh = "Refresh";
            internal const string TaskMonitor_AutoRefresh = "Auto Refresh";
            internal const string TaskMonitor_EnableTracking = "Enable Tracking";
            internal const string TaskMonitor_TraceNotRecorded = "Creation trace is not recorded. Please enable 'Enable Tracking' in the toolbar.";
            internal const string TaskMonitor_StatAuto = "Auto: {0}";
            internal const string TaskMonitor_StatManual = "Manual: {0}";
            internal const string TaskMonitor_StatLate = "Late: {0}";
            internal const string TaskMonitor_StatFixed = "Fixed: {0}";
            internal const string TaskMonitor_StatWait = "Wait: {0}";
            internal const string TaskMonitor_StatTotal = "Total: {0}";
        }

        // ------------------------------------------------------------------------
        // Debug Info
        // ------------------------------------------------------------------------
        internal static class DebugInfo
        {
            internal const string InvalidTask = "[INVALID Task ({0}:{1})]";
            internal const string StatePinned = "[Pinned]";
            internal const string StateDead = "[Dead]";
            internal const string OwnerNull = "null";
            internal const string SelfStoppedLog = "Free() was called on self, a parent task, or a task calling MoveNext(). Please await Story.Yield immediately.";
            internal const string WarmupSkippedForRefStateMachine = "State machine contains references and will be managed by Stock. Pre-allocation is skipped.";
        }
#endif
    }
}