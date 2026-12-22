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

// #define OMOCHAYA_NO_DEBUG
// ↑ここのコメントアウトを外すと簡易的にエディタ上でも Omochaya をある程度製品版のロジックで動作させることができます
// が、Omochaya を完全に製品版ロジックで動作させるには Scripting Define Symbols に OMOCHAYA_NO_DEBUG を追加してください

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStory
{
    using System;
    using System.Runtime.CompilerServices;
    using System.Text;
    using HiddenPiece;

    // --------------------------------------------------------------------------------------------------------------------
    // 開発向け機能

    internal class StoryDev
    {

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

        internal static bool EnableTaskTracking = false;

        internal static void ValidateAwaiter<T>()
        {
            Dev.Assert(AwaiterValidator<T>.IsValid, Messages.Exceptions.NotSupportedAwait, HiddenPiece.Dev.Type<T>.Name);
        }

        internal struct LoopBreak
        {
            int count;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal static LoopBreak Create() => default;

            [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal void Check<T>(in T arg)
            {
                if (++this.count > 255) { Fail(in arg); }
            }

            [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
            static void Fail<T>(in T arg)
                => Dev.Assert(false, Messages.Exceptions.InfiniteLoop, arg, StoryManager.Shared.GetRunningInfo());
        }

        internal static class StateMachinePool<S> { internal static readonly string Name = string.Format("[SM:Pool] {0}", Dev.Type<S>.Name); }
        internal static class StateMachineStock<S> { internal static readonly string Name = string.Format("[SM:Stock] {0}", Dev.Type<S>.Name); }
        internal static class CompStock<T> { internal static readonly string Name = string.Format("[CompStock] {0}", Dev.Type<T>.Name); }

        internal static void ValidateManualTask(ref TaskInfo rootInfo, ref TaskInfo topInfo, string message)
        {
            Dev.Assert(topInfo.IsTop, Messages.Exceptions.AlreadyAwaited, rootInfo);
            Dev.Assert(StoryManager.Shared.IsManualBand(topInfo.Offset), message, topInfo);
        }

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

        internal static string ToString(Story.Task self)
        {
            if (!self.IsValid) { return $"_ | _ | {self.Id.Index} [{self.Id.Age}] | _ : _ | {string.Format(Messages.DebugInfo.InvalidTask, self.Id.Index, self.Id.Age)} | @_"; }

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
            if (0 <= offset && (offset & StoryManager.BAND_TYPE_MASK) == 0) // manual の先頭
            {
                var rawOffset = offset & ~StoryManager.BAND_TYPE_MASK;
                var caller = StoryManager.Shared.GetCallerForDebug(rawOffset);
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
var loopBreak = LoopBreak.Create();
                while (offset < 0)
                {
loopBreak.Check("bad");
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
            var band = (offset & StoryManager.BAND_TYPE_MASK) >> StoryManager.BAND_TYPE_SHIFT;
            if (band < 0) { sb.Append("_ | "); }
            else { sb.Append(bandLabels[band]); }
            if (!info.IsTop) { sb.Append("("); }
            sb.Append(offset & ~StoryManager.BAND_TYPE_MASK);
            if (!info.IsTop) { sb.Append(")"); }
            return sb;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static StringBuilder ToDebugString(StringBuilder sb, int num) => num < 0 ? sb.Append("_") : sb.Append(num);

        internal static class GenericDepthValidator
        {
            // IL2CPP のデフォルト特殊化上限 (--maximum-recursive-generic-depth=7)
            internal const int MaxIl2CppGenericDepth = 7;

            internal static int GetGenericDepth(System.Type type)
            {
                if (type.IsArray)
                {
                    return 1 + GetGenericDepth(type.GetElementType());
                }
                if (type.IsByRef || type.IsPointer)
                {
                    return GetGenericDepth(type.GetElementType());
                }
                if (!type.IsGenericType)
                {
                    return 0;
                }

                var maxArgDepth = 0;
                var args = type.GetGenericArguments();
                for (var i = 0; i < args.Length; ++i)
                {
                    var d = GetGenericDepth(args[i]);
                    if (maxArgDepth < d) { maxArgDepth = d; }
                }
                return 1 + maxArgDepth;
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            internal static void Validate<TContainer, TStateMachine>()
            {
                var depth = GetGenericDepth(typeof(TContainer));
                if (depth <= MaxIl2CppGenericDepth) { return; }

                Dev.LogWarning(
                    Messages.Warnings.GenericDepthExceeded,
                    depth,
                    MaxIl2CppGenericDepth,
                    Dev.Type<TStateMachine>.Name);
            }
        }

#else // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

        internal static bool EnableTaskTracking { get => false; set {} }

        [System.Diagnostics.Conditional("DUMMY")] internal static void ValidateAwaiter<T>() {}

        internal struct LoopBreak
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static LoopBreak Create() => default;
            [System.Diagnostics.Conditional("DUMMY")] internal void Check<T>(in T arg) {}
        }

        [System.Diagnostics.Conditional("DUMMY")] internal static void ValidateManualTask(ref TaskInfo rootInfo, ref TaskInfo topInfo, string message) {}

#if OMOCHAYA_DEBUG || UNITY_EDITOR

        internal static class StateMachinePool<S> { internal static readonly string Name = default; }
        internal static class StateMachineStock<S> { internal static readonly string Name = default; }
        internal static class CompStock<T> { internal static readonly string Name = default; }

#endif // OMOCHAYA_DEBUG || UNITY_EDITOR

#endif // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

    }
}
