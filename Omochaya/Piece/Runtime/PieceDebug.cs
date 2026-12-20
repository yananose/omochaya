// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PieceDebug.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Defines internal diagnostic tools, validation utilities, and custom assertion systems
//   to monitor and debug the execution runtime of the Omochaya framework.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// #define OMOCHAYA_NO_DEBUG
// ↑ここのコメントアウトを外すと簡易的にエディタ上でも Omochaya をある程度製品版のロジックで動作させることができます
// が、Omochaya を完全に製品版ロジックで動作させるには Scripting Define Symbols に OMOCHAYA_NO_DEBUG を追加してください

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenPiece
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using System.Text;

// --------------------------------------------------------------------------------------------------------------------
// エディタ向け機能
#if (OMOCHAYA_DEBUG && !OMOCHAYA_NO_DEBUG) || UNITY_EDITOR // no debug でもエディタ実行なら残す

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

#endif // (OMOCHAYA_DEBUG && !OMOCHAYA_NO_DEBUG) || UNITY_EDITOR

// --------------------------------------------------------------------------------------------------------------------
// 開発向け機能

    internal class Dev
    {
        internal class AssertException : Exception
        {
            internal AssertException() : base() {}
            internal AssertException(string message) : base(message) {}
        }

        internal readonly struct FormatMemorySizeValue
        {
            static readonly string[] Units = { "B", "KB", "MB", "GB", "TB" };
            readonly long bytes;

            public FormatMemorySizeValue(long bytes) => this.bytes = bytes;

            public override string ToString()
            {
                var i = 0;
                float ret = bytes;
                while (ret >= 1024f && i < Units.Length - 1)
                {
                    ret /= 1024f;
                    i++;
                }
                return $"{ret:F2} {Units[i]}";
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static FormatMemorySizeValue FormatMemorySize(long bytes) => new(bytes);

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

        // for debug only

        internal static class Type<T>
        {
            internal static readonly Type Inner = typeof(T).IsValueType ? null : GetInnerType<T>();
            internal static readonly string Name = Inner == null ? GetTypeName(typeof(T)) : $"{GetTypeName(typeof(T))}:{GetTypeName(Inner)}";
            internal static readonly int Size = typeof(T).IsValueType ? Unsafe.SizeOf<T>() : GetOriginSize<T>();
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
                    var start = name.LastIndexOf('<', seek1);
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

                    var start = name.LastIndexOf('<', seek1);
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

#endif // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG


#if OMOCHAYA_FULL_TUNE

        // 製品版（完全無効化）

        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert(bool condition) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert(bool condition, string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert<T0>(bool condition, string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert<T0, T1>(bool condition, string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert<T0, T1, T2>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert<T0, T1, T2, T3>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void Log(string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning(string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError(string message) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void Log<T0>(string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Log<T0, T1>(string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Log<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Log<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning<T0>(string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning<T0, T1>(string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError<T0>(string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError<T0, T1>(string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void RuntimeAssert(bool condition) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void RuntimeAssert(bool condition, string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void RuntimeAssert<T0>(bool condition, string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void RuntimeAssert<T0, T1>(bool condition, string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void RuntimeAssert<T0, T1, T2>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void RuntimeAssert<T0, T1, T2, T3>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void LogException(System.Exception exception) {}

#elif (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

        // 開発環境

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Assert(bool condition) => RuntimeAssert(condition);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Assert(bool condition, string message) => RuntimeAssert(condition, message);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Assert<T0>(bool condition, string format, in T0 arg0) => RuntimeAssert(condition, format, arg0);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Assert<T0, T1>(bool condition, string format, in T0 arg0, in T1 arg1) => RuntimeAssert(condition, format, arg0, arg1);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Assert<T0, T1, T2>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2) => RuntimeAssert(condition, format, arg0, arg1, arg2);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Assert<T0, T1, T2, T3>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) => RuntimeAssert(condition, format, arg0, arg1, arg2, arg3);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Log(string message) => UnityEngine.Debug.Log(message);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void LogWarning(string message) => UnityEngine.Debug.LogWarning(message);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void LogError(string message) => UnityEngine.Debug.LogError(message);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        static bool IsAllowed(UnityEngine.LogType type) => UnityEngine.Debug.unityLogger.IsLogTypeAllowed(type);

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Log<T0>(string format, in T0 arg0)
        {
            if (IsAllowed(UnityEngine.LogType.Log)) { UnityEngine.Debug.Log(string.Format(format, arg0)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Log<T0, T1>(string format, in T0 arg0, in T1 arg1)
        {
            if (IsAllowed(UnityEngine.LogType.Log)) { UnityEngine.Debug.Log(string.Format(format, arg0, arg1)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Log<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2)
        {
            if (IsAllowed(UnityEngine.LogType.Log)) { UnityEngine.Debug.Log(string.Format(format, arg0, arg1, arg2)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Log<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3)
        {
            if (IsAllowed(UnityEngine.LogType.Log)) { UnityEngine.Debug.Log(string.Format(format, arg0, arg1, arg2, arg3)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void LogWarning<T0>(string format, in T0 arg0)
        {
            if (IsAllowed(UnityEngine.LogType.Warning)) { UnityEngine.Debug.LogWarning(string.Format(format, arg0)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void LogWarning<T0, T1>(string format, in T0 arg0, in T1 arg1)
        {
            if (IsAllowed(UnityEngine.LogType.Warning)) { UnityEngine.Debug.LogWarning(string.Format(format, arg0, arg1)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void LogWarning<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2)
        {
            if (IsAllowed(UnityEngine.LogType.Warning)) { UnityEngine.Debug.LogWarning(string.Format(format, arg0, arg1, arg2)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void LogWarning<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3)
        {
            if (IsAllowed(UnityEngine.LogType.Warning)) { UnityEngine.Debug.LogWarning(string.Format(format, arg0, arg1, arg2, arg3)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void LogError<T0>(string format, in T0 arg0)
        {
            if (IsAllowed(UnityEngine.LogType.Error)) { UnityEngine.Debug.LogError(string.Format(format, arg0)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void LogError<T0, T1>(string format, in T0 arg0, in T1 arg1)
        {
            if (IsAllowed(UnityEngine.LogType.Error)) { UnityEngine.Debug.LogError(string.Format(format, arg0, arg1)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void LogError<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2)
        {
            if (IsAllowed(UnityEngine.LogType.Error)) { UnityEngine.Debug.LogError(string.Format(format, arg0, arg1, arg2)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        internal static void LogError<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3)
        {
            if (IsAllowed(UnityEngine.LogType.Error)) { UnityEngine.Debug.LogError(string.Format(format, arg0, arg1, arg2, arg3)); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert(bool condition)
        {
            if (!condition) { AssertCore(); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert(bool condition, string message)
        {
            if (!condition) { AssertCore(message); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert<T0>(bool condition, string format, in T0 arg0)
        {
            if (!condition) { AssertCore(format, arg0); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert<T0, T1>(bool condition, string format, in T0 arg0, in T1 arg1)
        {
            if (!condition) { AssertCore(format, arg0, arg1); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert<T0, T1, T2>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2)
        {
            if (!condition) { AssertCore(format, arg0, arg1, arg2); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert<T0, T1, T2, T3>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3)
        {
            if (!condition) { AssertCore(format, arg0, arg1, arg2, arg3); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        static void AssertCore<T0>(string format, in T0 arg0) => AssertCore(string.Format(format, arg0));

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        static void AssertCore<T0, T1>(string format, in T0 arg0, in T1 arg1) => AssertCore(string.Format(format, arg0, arg1));

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        static void AssertCore<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2) => AssertCore(string.Format(format, arg0, arg1, arg2));

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        static void AssertCore<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) => AssertCore(string.Format(format, arg0, arg1, arg2, arg3));

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        static void AssertCore()
        {
            UnityEngine.Debug.Assert(false);
            throw new AssertException();
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        static void AssertCore(string message)
        {
            UnityEngine.Debug.Assert(false, message);
            throw new AssertException(message);
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void LogException(System.Exception exception) => UnityEngine.Debug.LogException(exception);

#else

        // 製品版

        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert(bool condition) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert(bool condition, string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert<T0>(bool condition, string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert<T0, T1>(bool condition, string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert<T0, T1, T2>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert<T0, T1, T2, T3>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void Log(string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning(string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError(string message) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void Log<T0>(string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Log<T0, T1>(string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Log<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Log<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning<T0>(string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning<T0, T1>(string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError<T0>(string format, in T0 arg0) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError<T0, T1>(string format, in T0 arg0, in T1 arg1) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError<T0, T1, T2>(string format, in T0 arg0, in T1 arg1, in T2 arg2) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError<T0, T1, T2, T3>(string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3) {}

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert(bool condition)
        {
            if (!condition) { AssertCore(); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert(bool condition, string message)
        {
            if (!condition) { AssertCore(); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert<T0>(bool condition, string format, in T0 arg0)
        {
            if (!condition) { AssertCore(); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert<T0, T1>(bool condition, string format, in T0 arg0, in T1 arg1)
        {
            if (!condition) { AssertCore(); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert<T0, T1, T2>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2)
        {
            if (!condition) { AssertCore(); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void RuntimeAssert<T0, T1, T2, T3>(bool condition, string format, in T0 arg0, in T1 arg1, in T2 arg2, in T3 arg3)
        {
            if (!condition) { AssertCore(); }
        }

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.NoInlining)]
        static void AssertCore() => throw new AssertException();

        [UnityEngine.HideInCallstack, MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void LogException(System.Exception exception) => UnityEngine.Debug.LogException(exception);

#endif

    }

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

    internal class PieceDev
    {
        internal static void PieceMonitorRegister(IPieceMonitorForDebug monitor)
            => IPieceMonitorForDebug.Register(monitor);

        internal static class UnsafePool<T> { internal static readonly string Name = string.Format("[UsPool] {0}", Dev.Type<T>.Name); }
        internal static class Pool<T> { internal static readonly string Name = string.Format("[Pool] {0}", Dev.Type<T>.Name); }
        internal static class Pool<HOT, COOL> { internal static readonly string Name = string.Format("[Pool2] {0} / {1}", Dev.Type<HOT>.Name, Dev.Type<COOL>.Name); }
        internal static class Stock<T> { internal static readonly string Name = string.Format("[Stock] {0}", Dev.Type<T>.Name); }
        internal static class BodyPool<T> { internal static readonly string Name = string.Format("[Pool(Inst)] {0}", Dev.Type<T>.Name); }
        internal static class UnsafeBodyPool<T> { internal static readonly string Name = string.Format("[UsPool(Inst)] {0}", Dev.Type<T>.Name); }
    }

#else // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG == false

    internal class PieceDev
    {
        [System.Diagnostics.Conditional("DUMMY")] internal static void PieceMonitorRegister(object monitor) {}

#if OMOCHAYA_DEBUG || UNITY_EDITOR

        internal static class UnsafePool<T> { internal static readonly string Name = default; }
        internal static class Pool<T> { internal static readonly string Name = default; }
        internal static class Pool<HOT, COOL> { internal static readonly string Name = default; }
        internal static class Stock<T> { internal static readonly string Name = default; }
        internal static class BodyPool<T> { internal static readonly string Name = default; }
        internal static class UnsafeBodyPool<T> { internal static readonly string Name = default; }

#endif // OMOCHAYA_DEBUG || UNITY_EDITOR

    }

#endif // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

}
