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
    static class Messages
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
            internal const string InvalidArguments = "引数が不正です。";
            internal const string CannotNormalizeEase = "始点と終点が近すぎるため正規化できません。";
            internal const string CannotStitchEase = "傾きが相反するイージング関数同士は縫い合わせる（Stitch）ことができません。";
            internal const string TimeCacheInjectionFailed = "[TimeCache] プレイヤーループへの挿入に失敗しました。";
        }

        // ------------------------------------------------------------------------
        // 警告ログ (Warnings)
        // ------------------------------------------------------------------------
        internal static class Warnings
        {
            internal const string ExpandOnly = "プールは拡張のみ可能です({0} -> {1})";
            internal const string ArrayExpanded = "配列が拡張されました: {0} -> {1}({2}) [{3}]";
            internal const string CannotCustomizeAfterStart = "使用を開始した後はカスタムできません";
            internal const string UnhandledResult = "結果が受け取られませんでした：{0}";
            internal const string ResizingAllocatedPool = "割り当て済みのプールをリサイズします。初期容量を指定したい場合は using(WarmupMode()){{}} 内で Warmup() してください : {0}";
            internal const string IgnoredWarmupForAllocatedPool = "割り当て済みのプールを Warmup() しようとしたため無視します : {0}";
            internal const string PoolCapacityInitFailed = "{0} のプール容量の初期化に失敗しました。";
            internal const string TimeRewoundDelayedStart = "巻き戻ってるので実行しない(SetStart で遅延起動)：{0}";
            internal const string TimeRewoundA = "巻き戻ってるので実行しない(A)：{0}";
            internal const string TimeRewoundB = "巻き戻ってるので実行しない(B)：{0}";
            internal const string SkippedUnexecutedFrames = "実行してないフレームがあったので飛ばす：{0}";
            internal const string AdjustedUnexecutedFrames = "1フレーム以上過去の開始時刻が指定されたので補正する：{0}";
            internal const string MovementDurationChanged = "移動期間が変化しました。";
        }

        // ------------------------------------------------------------------------
        // エディタUI・メニュー (Editor UI)
        // ------------------------------------------------------------------------
        internal static class EditorUI
        {
            // Task Monitor 関連
            internal const string TaskMonitor_PlayModeOnly = "Playモードに入ると、実行中のタスクのリアルタイム状況が表示されます。";
            internal const string TaskMonitor_MenuPingOwner = "オーナーを検索";
            internal const string TaskMonitor_MenuForceFree = "強制終了";
            internal const string TaskMonitor_Refresh = "Refresh";
            internal const string TaskMonitor_AutoRefresh = "Auto Refresh";
            internal const string TaskMonitor_StatAuto = "Auto: {0}";
            internal const string TaskMonitor_StatManual = "Manual: {0}";
            internal const string TaskMonitor_StatLate = "Late: {0}";
            internal const string TaskMonitor_StatFixed = "Fixed: {0}";
            internal const string TaskMonitor_StatWait = "Wait: {0}";
            internal const string TaskMonitor_StatTotal = "Total: {0}";

            // Pool Monitor 関連
            internal const string PieceMonitor_PlayModeOnly = "Playモードに入ると、生成されたプールのリアルタイム状況が表示されます。";
            internal const string PieceMonitor_ColActive = "Active";
            internal const string PieceMonitor_ColWorst = "Worst";
            internal const string PieceMonitor_ColCapacity = "Capacity";
            internal const string PieceMonitor_ColMemory = "Total Memory";
            internal const string PieceMonitor_ColName = "Pool Name";
            internal const string PieceMonitor_StatCount = "Pool Count: {0}";
            internal const string PieceMonitor_StatUsage = "Memory Usage: {0:P}";
            internal const string PieceMonitor_StatMemory = "Total Memory: {0}";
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
            internal const string TypeUnknown = "Unknown";
        }
#else
        // ------------------------------------------------------------------------
        // Exceptions & Assertions
        // ------------------------------------------------------------------------
        internal static class Exceptions
        {
            internal const string NotSupportedBandUpdate = "：{0}";
            internal const string NotSupportedAwait = "Awaiting external tasks ({0}) inside Story.Task is not supported.";
            internal const string InfiniteLoop = "Infinite loop detected: {0} (RunningTask.Name: {1})";
            internal const string AlreadyAwaited = "{0}: Already being awaited by another task.";
            internal const string InvalidExtraOperation = "Attempted to manipulate Extra on an invalid task.";
            internal const string OwnerCannotBeNull = "Owner cannot be null. When starting outside a task, a owner must be specified.";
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
            internal const string InvalidArguments = "Invalid arguments.";
            internal const string CannotNormalizeEase = "Cannot normalize because the start and end points are too close.";
            internal const string CannotStitchEase = "Cannot stitch easing functions with opposing slopes.";;
            internal const string TimeCacheInjectionFailed = "[TimeCache] Failed to inject into the PlayerLoop.";
        }

        // ------------------------------------------------------------------------
        // Warnings
        // ------------------------------------------------------------------------
        internal static class Warnings
        {
            internal const string ExpandOnly = "Expands can only expand the pool. ({0} -> {1})";
            internal const string ArrayExpanded = "Array is expanded: {0} -> {1}({2}) [{3}]";
            internal const string CannotCustomizeAfterStart = "Cannot customize after execution has started.";
            internal const string UnhandledResult = "Result was not received (unhandled): {0}";
            internal const string ResizingAllocatedPool = "Resizing an already allocated pool. If you want to specify the initial capacity, please call Warmup() inside using(WarmupMode()){{}} : {0}";
            internal const string IgnoredWarmupForAllocatedPool = "Ignored an attempt to call Warmup() on an already allocated pool : {0}";
            internal const string PoolCapacityInitFailed = "Pool capacity initialization failed for {0}";
            internal const string TimeRewoundDelayedStart = "Time has rewound, execution skipped (Delayed start via SetStart): {0}";
            internal const string TimeRewoundA = "Time has rewound, execution skipped (A): {0}";
            internal const string TimeRewoundB = "Time has rewound, execution skipped (B): {0}";
            internal const string SkippedUnexecutedFrames = "Skipping unexecuted frames: {0}";
            internal const string AdjustedUnexecutedFrames = ": {0}";
            internal const string MovementDurationChanged = "Movement duration has changed.";
        }

        // ------------------------------------------------------------------------
        // Editor UI
        // ------------------------------------------------------------------------
        internal static class EditorUI
        {
            // Task Monitor
            internal const string TaskMonitor_PlayModeOnly = "Tasks are only displayed during Play Mode.";
            internal const string TaskMonitor_MenuPingOwner = "Ping Owner";
            internal const string TaskMonitor_MenuForceFree = "Force Free Task";
            internal const string TaskMonitor_Refresh = "Refresh";
            internal const string TaskMonitor_AutoRefresh = "Auto Refresh";
            internal const string TaskMonitor_StatAuto = "Auto: {0}";
            internal const string TaskMonitor_StatManual = "Manual: {0}";
            internal const string TaskMonitor_StatLate = "Late: {0}";
            internal const string TaskMonitor_StatFixed = "Fixed: {0}";
            internal const string TaskMonitor_StatWait = "Wait: {0}";
            internal const string TaskMonitor_StatTotal = "Total: {0}";

            // Pool Monitor
            internal const string PieceMonitor_PlayModeOnly = "Real-time pool status will be displayed when entering Play Mode.";
            internal const string PieceMonitor_ColActive = "Active";
            internal const string PieceMonitor_ColWorst = "Worst";
            internal const string PieceMonitor_ColCapacity = "Capacity";
            internal const string PieceMonitor_ColMemory = "Total Memory";
            internal const string PieceMonitor_ColName = "Pool Name";
            internal const string PieceMonitor_StatCount = "Pool Count: {0}";
            internal const string PieceMonitor_StatUsage = "Memory Usage: {0:P}";
            internal const string PieceMonitor_StatMemory = "Total Memory: {0}";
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
            internal const string TypeUnknown = "Unknown";
        }
#endif
    }
}
