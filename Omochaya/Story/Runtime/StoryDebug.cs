// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryDebug.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Defines internal diagnostic tools, validation utilities, and custom assertion systems
//   to monitor and debug the execution runtime of the Omochaya Story framework.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// #define STORY_NO_DEBUG
// ↑ここのコメントアウトを外すと簡易的にエディタ上でも Story をある程度製品版のロジックで動作させることができます
// が、Story を完全に製品版ロジックで動作させるには Scripting Define Symbols に STORY_NO_DEBUG を追加してください

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStory
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using System.Text;
    using UnityEngine;

// --------------------------------------------------------------------------------------------------------------------
// エディタ向け機能
#if (STORY_DEBUG && !STORY_NO_DEBUG) || UNITY_EDITOR // no debug でもエディタ実行なら残す

    public interface IPieceMonitorForDebug
    {
        string PieceName { get; }

        int ActiveCount { get; }

        int WorstCount { get; }

        int CapacityCount { get; }

        int TotalBytes { get; }

        internal static readonly List<IPieceMonitorForDebug> Monitors = new();

        internal static void Register(IPieceMonitorForDebug monitor)
        {
            Monitors.Add(monitor);
            // Debug.Log($"[PieceMonitor] registerd: {monitor.PieceName}");
        }
    }

#if STORY_NO_DEBUG

    internal static class DevForEditor
    {
        internal static string FormatMemorySize(int bytes) => Dev.FormatMemorySize(bytes);

        internal static class TaskMonitorAPI
        {
            [System.Diagnostics.Conditional("DUMMY")] internal static void FetchAutoCount(ref int count) {}

            [System.Diagnostics.Conditional("DUMMY")] internal static void FetchManualCount(ref int count) {}

            [System.Diagnostics.Conditional("DUMMY")] internal static void FetchLateCount(ref int count) {}

            [System.Diagnostics.Conditional("DUMMY")] internal static void FetchFixedCount(ref int count) {}

            [System.Diagnostics.Conditional("DUMMY")] internal static void ExtractOwner(ref Component owner, Story.Task task) {}

            [System.Diagnostics.Conditional("DUMMY")] internal static void GetOrder(ref long offset, Story.Task task) {}

            [System.Diagnostics.Conditional("DUMMY")] internal static void ExtractCreationTrace(ref string trace, Story.Task task) {}

            [System.Diagnostics.Conditional("DUMMY")] internal static void GetTaskList(List<Story.Task> outTasks) {}
        }
    }

#else // (STORY_NO_DEBUG) == false

    internal static class DevForEditor
    {
        internal static string FormatMemorySize(int bytes) => Dev.FormatMemorySize(bytes);

        internal static class TaskMonitorAPI
        {
            internal static void FetchAutoCount(ref int count) => count = TaskManager.Shared.TopCountForDebug(0);

            internal static void FetchManualCount(ref int count) => count = TaskManager.Shared.TopCountForDebug();

            internal static void FetchLateCount(ref int count) => count = TaskManager.Shared.TopCountForDebug(1);

            internal static void FetchFixedCount(ref int count) => count = TaskManager.Shared.TopCountForDebug(2);

            internal static void ExtractOwner(ref Component owner, Story.Task task) => owner = task.Info().Owner;

            internal static void GetOrder(ref long offset, Story.Task task) => offset = task.Info2().SortKeyForDebug;

            internal static void ExtractCreationTrace(ref string trace, Story.Task task) => trace = task.Info2().CreationTraceForDebug;

            internal static void GetTaskList(List<Story.Task> outTasks)
            {
                var self = TaskManager.Shared;
                outTasks.Clear();
                for (var i=0; i<self.TopCountForDebug(); ++i)
                {
                    var index = self.TopIndexForDebug(i);
                    TaskListAdd(outTasks, index);
                }
                var bandCount = self.BandCountForDebug();
                for (var j=0; j<bandCount; ++j)
                {
                    var topCount = self.TopCountForDebug(j);
                    for (var i=0; i<topCount; ++i)
                    {
                        var index = self.TopIndexForDebug(j, i);
                        TaskListAdd(outTasks, index);
                    }
                }
            }
            static void TaskListAdd(List<Story.Task> outTasks, int index)
            {
                if (index < 0) { return; }
                var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
                ref var info = ref pool.UnsafeGet(index);
                var sortKey = ((long)info.Offset + 1) << 32;
Dev.LoopBreak.Init();
                do
                {
Dev.LoopBreak.Check(index.ToString());
                    ref var info2 = ref pool.UnsafeGet2(index);
                    info2.SortKeyForDebug = sortKey--;
                    outTasks.Add(Story.Task.UnsafeCreate(index));
                    index = info2.Next;
                    info = ref pool.UnsafeGet(index);
                } while (!info.IsTop);
            }
        }
    }

#endif // STORY_NO_DEBUG

#endif // (STORY_DEBUG && !STORY_NO_DEBUG) || UNITY_EDITOR

// --------------------------------------------------------------------------------------------------------------------
// 開発向け機能

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG

    internal class Dev : UnityEngine.Debug
    {
        internal static bool IsFullTune = false;

        internal static bool EnableTaskTracking = false;

        internal static void PieceMonitorRegister(IPieceMonitorForDebug monitor)
            => IPieceMonitorForDebug.Register(monitor);

        internal static void ValidateAwaiter<T>()
        {
            if (!AwaiterValidator<T>.IsValid) { throw new NotSupportedException(string.Format(Messages.Exceptions.NotSupportedAwait, Type<T>.Name)); }
        }

        internal static class LoopBreak
        {
            static int count;

            internal static void Init() => count = 0;

            internal static void Check(string str = "")
            {
                if (255 < ++count) { throw new(string.Format(Messages.Exceptions.InfiniteLoop, str, TaskManager.Shared.GetRunningInfo().GetMethodName())); }
            }
        }

        internal static string ToString(Story.Task self)
        {
            ref var info = ref self.Info();
            ref var info2 = ref self.Info2();

            var prevIndex = info.IsTop ? -1 : info2.Prev;
            var nextIndex = info2.Next;
            if (0 <= nextIndex &&
                Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(nextIndex).IsTop) { nextIndex = -1; }

            var sb = new StringBuilder(256);
            GetBandAndOffset(sb, ref info, ref info2);
            sb.Append(" | ");
            ToDebugString(sb, self.Id.Index);
            sb.Append(" [");
            sb.Append(self.Id.Age);
            sb.Append("] | ");

            var offset = info.Offset;
            if (0 <= offset && (offset & TaskManager.BAND_TYPE_MASK) == 0) // manual の先頭
            {
                var rawOffset = offset & ~TaskManager.BAND_TYPE_MASK;
                var caller = TaskManager.Shared.GetCallerForDebug(rawOffset);
                sb.AppendFormat("({0})", caller.Id.Index);
            }
            else { ToDebugString(sb, prevIndex); }

            sb.Append(" : ");
            ToDebugString(sb, nextIndex);
            sb.Append(" | ");
            if (info.IsValid) { info.GetMethodName(sb); }
            else { sb.AppendFormat(Messages.DebugInfo.InvalidTask, self.Id.Index, self.Id.Age); }
            sb.Append(" | @");
            sb.Append(GetOwnerName(ref info));
            return sb.ToString();
        }
        internal static class Type<T>
        {
            internal static readonly Type Inner = typeof(T).IsValueType ? null : GetInnerType<T>();
            internal static readonly string Name = Inner == null ? GetTypeName(typeof(T)) : $"{GetTypeName(typeof(T))}:{GetTypeName(Inner)}";
            internal static readonly int Size = typeof(T).IsValueType ? Unsafe.SizeOf<T>() : GetOriginSize<T>();
        }
        internal static class UnsafePool<T> { internal static readonly string Name = string.Format("[UsPool] {0}", Type<T>.Name); }
        internal static class Pool<T> { internal static readonly string Name = string.Format("[Pool] {0}", Type<T>.Name); }
        internal static class Pool<HOT, COOL> { internal static readonly string Name = string.Format("[Pool2] {0} / {1}", Type<HOT>.Name, Type<COOL>.Name); }
        internal static class Stock<T> { internal static readonly string Name = string.Format("[Stock] {0}", Type<T>.Name); }
        internal static class BodyPool<T> { internal static readonly string Name = string.Format("[Pool(Inst)] {0}", Type<T>.Name); }
        internal static class UnsafeBodyPool<T> { internal static readonly string Name = string.Format("[UsPool(Inst)] {0}", Type<T>.Name); }
        internal static class StateMachinePool<S> { internal static readonly string Name = string.Format("[SM:Pool] {0}", Type<S>.Name); }
        internal static class StateMachineStock<S> { internal static readonly string Name = string.Format("[SM:Stock] {0}", Type<S>.Name); }

        internal static string FormatMemorySize(int bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            var i = 0;
            float ret = bytes;
            while (ret >= 1024 && i < units.Length - 1)
            {
                ret /= 1024f;
                i++;
            }
            return $"{ret:F2} {units[i]}";
        }

        internal static void ValidateManualTask(ref TaskInfo rootInfo, ref TaskInfo topInfo, string message)
        {
            Assert(topInfo.IsTop, string.Format(Messages.Exceptions.AlreadyAwaited, rootInfo.GetMethodName()));
            Assert(TaskManager.Shared.IsManualBand(topInfo.Offset), string.Format(message, topInfo.GetMethodName()));
        }

        internal class AssertException : Exception
        {
            internal AssertException() : base() {}
            internal AssertException(string message) : base(message) {}
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static new void Assert(bool condition, string message)
        {
            if (!condition)
            {
                UnityEngine.Debug.Assert(false, message);
                throw new AssertException(message); // catch されるとログが重複するが無限ループを回避
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static new void Assert(bool condition)
        {
            if (!condition)
            {
                UnityEngine.Debug.Assert(false);
                throw new AssertException(); // catch されるとログが重複するが無限ループを回避
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert(bool condition, string message) => Assert(condition, message);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert(bool condition) => Assert(condition);

        // for debug only

        static class AwaiterValidator<T>
        {
            internal static readonly bool IsValid;
            static AwaiterValidator()
            {
                var type = typeof(T);
                IsValid =
                    type == typeof(Awaiter) ||
                    type == typeof(AwaitYield) ||
                    type == typeof(AwaitWarmup) ||
                    type == typeof(AwaitCancel) ||
                    type == typeof(AwaitBreak) ||
                    type == typeof(AwaitVoid) ||
                    (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Awaiter<>));
            }
        }
        static string GetTypeName(Type type)
        {
            if (type == null) { return Messages.DebugInfo.TypeUnknown; }

            var sb = new StringBuilder(256);

            // 親クラス名（DeclaringType）があれば先に書き込む
            var declaringType = type.DeclaringType;
            if (declaringType != null) { sb.Append(declaringType.Name).Append('.'); }

            // ジェネリックの型引数カウント (`1 など) を除去した有効な長さを計算
            var name = type.Name;
            var len = name.Length;
            var backtickIndex = name.IndexOf('`');
            if (0 < backtickIndex) { len = backtickIndex; }

            // コンパイラ生成クラス（ステートマシン）のパース
            var offset = 0;
            while (true)
            {
                var seek0 = name.IndexOf("<", offset);
                if (seek0 < 0 || len <= seek0) { break; }
                var seek1 = name.IndexOf(">", seek0);
                if (seek1 < 0 || len <= seek1) { break; } // 無いはず

                // 通常の非同期メソッドの場合: <MethodName>d__0
                if (seek1 == name.IndexOf(">d__", seek0))
                {
                    if (1 < seek0) { sb.Append(" > "); }

                    var start = seek0 + 1;
                    var end = seek1;
                    sb.Append(name, start, end - start);
                    offset = end;
                    continue;
                }

                // ローカル関数の場合: <<Caller>g__LocalFunction|0_0>d
                if (seek1 == name.IndexOf(">g__", seek0))
                {
                    if (1 < seek0) { sb.Append(" > "); }

                    // <Caller>
                    var start = seek0;
                    var end = seek1 + 1;
                    sb.Append(name, start, end - start);
                    offset = end;

                    // LocalFunction
                    start = seek1 + 4;
                    end = name.IndexOf("|", start);
                    if (0 < end && end < len)
                    {
                        sb.Append(name, start, end - start);
                        offset = end;
                    }
                    continue;
                }

                // それ以外：<〜>
                {
                    if (1 < seek0) { sb.Append(" > "); }

                    var start = seek0;
                    var end = seek1 + 1;
                    sb.Append(name, start, end - start);
                    offset = end;
                }
            }

            // 通常の型名、またはパース条件から外れた場合はそのまま追加
            if (offset == 0) { sb.Append(name, 0, len); }

            return sb.ToString();
        }
        static Type GetInnerType<T>()
        {
            var method = typeof(T).GetMethod(
                name: "GetOriginType",
                bindingAttr: System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null
            );
            if (method == null || method.ReturnType != typeof(Type)) { return null; }
            return method.Invoke(null, null) as Type;
        }
        static int GetOriginSize<T>()
        {
            var method = typeof(T).GetMethod(
                name: "GetOriginSize",
                bindingAttr: System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null
            );
            if (method == null || method.ReturnType != typeof(int)) { return typeof(T).IsValueType ? Unsafe.SizeOf<T>() : 0; }
            return (int)method.Invoke(null, null);
        }
        static string GetOwnerName(ref TaskInfo info)
        {
            if (info.IsPinned) { return Messages.DebugInfo.StatePinned; }
            if (info.Owner is null) { return Messages.DebugInfo.OwnerNull; }
            if (info.ShouldCancel) { return Messages.DebugInfo.StateDead; }
            if (info.IsPaused) { return info.Owner.name + " [paused]"; }
            return info.Owner.name;
        }
        static readonly string[] bandLabels = {"Manual | ", "Auto | ", "Late | ", "Fixed | ", "(3) | ", "(4) | ", "(5) | ", "(6) | "};
        static StringBuilder GetBandAndOffset(StringBuilder sb, ref TaskInfo info, ref TaskInfo2 info2)
        {
            var offset = info.Offset;
            if (offset < 0)
            {
                var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
Dev.LoopBreak.Init();
                while (offset < 0)
                {
Dev.LoopBreak.Check("bad");
                    var index = info2.Prev;
                    if (index < 0)
                    {
                        sb.Append("_ | (_)");
                        return sb;
                    }
                    info2 = ref pool.UnsafeGet2(index);
                    offset = pool.UnsafeGet(index).Offset;
                }
            }
            var band = (offset & TaskManager.BAND_TYPE_MASK) >> TaskManager.BAND_TYPE_SHIFT;
            if (band < 0) { sb.Append("_ | "); }
            else { sb.Append(bandLabels[band]); }
            if (!info.IsTop) { sb.Append("("); }
            sb.Append(offset & ~TaskManager.BAND_TYPE_MASK);
            if (!info.IsTop) { sb.Append(")"); }
            return sb;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static StringBuilder ToDebugString(StringBuilder sb, int num) => num < 0 ? sb.Append("_") : sb.Append(num);
    }

#else // (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG == false

    internal class Dev : Debug
    {
        internal static bool EnableTaskTracking { get => false; set {} }
        [System.Diagnostics.Conditional("DUMMY")] internal static void PieceMonitorRegister(object monitor) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void ValidateAwaiter<T>() {}

        internal static class LoopBreak
        {
            [System.Diagnostics.Conditional("DUMMY")] internal static void Init() {}
            [System.Diagnostics.Conditional("DUMMY")] internal static void Check(string str) {}
        }

#if STORY_DEBUG || UNITY_EDITOR

        internal static class Type<T>
        {
            internal static readonly Type Inner = default;
            internal static readonly string Name = default;
            internal static readonly int Size = default;
        }
        internal static class UnsafePool<T> { internal static readonly string Name = default; }
        internal static class Pool<T> { internal static readonly string Name = default; }
        internal static class Pool<HOT, COOL> { internal static readonly string Name = default; }
        internal static class Stock<T> { internal static readonly string Name = default; }
        internal static class BodyPool<T> { internal static readonly string Name = default; }
        internal static class UnsafeBodyPool<T> { internal static readonly string Name = default; }
        internal static class StateMachinePool<S> { internal static readonly string Name = default; }
        internal static class StateMachineStock<S> { internal static readonly string Name = default; }

#endif // STORY_DEBUG || UNITY_EDITOR

        internal static string FormatMemorySize(int bytes) => string.Empty;

        [System.Diagnostics.Conditional("DUMMY")] internal static void ValidateManualTask(ref TaskInfo rootInfo, ref TaskInfo topInfo, string message) {}

        internal static class TaskMonitorAPI
        {
            [System.Diagnostics.Conditional("DUMMY")] internal static void FetchAutoCount(ref int count) {}
            [System.Diagnostics.Conditional("DUMMY")] internal static void FetchManualCount(ref int count) {}
            [System.Diagnostics.Conditional("DUMMY")] internal static void FetchLateCount(ref int count) {}
            [System.Diagnostics.Conditional("DUMMY")] internal static void FetchFixedCount(ref int count) {}
            [System.Diagnostics.Conditional("DUMMY")] internal static void ExtractOwner(ref Component owner, Story.Task task) {}
            [System.Diagnostics.Conditional("DUMMY")] internal static void GetOrder(ref long offset, Story.Task task) {}
            [System.Diagnostics.Conditional("DUMMY")] internal static void GetTaskList(List<Story.Task> outTasks) {}
        }
    }

    internal class Debug
    {
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert(bool condition, string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert(bool condition) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Log(object message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning(object message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError(object message) {}

#if STORY_FULL_TUNE || STORY_NO_DEBUG // 製品版でパフォーマンスを重視したい時（あるいはテスト時等にデバッグを無効にしたい時）

        [System.Diagnostics.Conditional("DUMMY")] internal static void LogException(System.Exception exception) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void RuntimeAssert(bool condition, string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void RuntimeAssert(bool condition) {}

#else // 製品版でリスクヘッジしたいとき

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void LogException(System.Exception exception) => UnityEngine.Debug.LogException(exception);
        internal class AssertException : Exception
        {
            internal AssertException() : base() {}
            internal AssertException(string message) : base(message) {}
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert(bool condition, string message) { if (!condition) { throw new AssertException(message); } }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert(bool condition) { if (!condition) { throw new AssertException(); } }

#endif // STORY_FULL_TUNE || STORY_NO_DEBUG

    }

#endif // (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG

}
