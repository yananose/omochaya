// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PieceDebug.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Defines internal diagnostic tools, validation utilities, and custom assertion systems
//   to monitor and debug the execution runtime of the Omochaya Story framework.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// #define OMOCHAYA_NO_DEBUG
// ↑ここのコメントアウトを外すと簡易的にエディタ上でも Story をある程度製品版のロジックで動作させることができます
// が、Story を完全に製品版ロジックで動作させるには Scripting Define Symbols に OMOCHAYA_NO_DEBUG を追加してください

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

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

    internal class Dev : UnityEngine.Debug
    {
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
    }

#else // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG == false

    internal class Dev
    {

        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert(bool condition, string message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Assert(bool condition) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void Log(object message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogWarning(object message) {}
        [System.Diagnostics.Conditional("DUMMY")] internal static void LogError(object message) {}

#if OMOCHAYA_FULL_TUNE || OMOCHAYA_NO_DEBUG // 製品版でパフォーマンスを重視したい時（あるいはテスト時等にデバッグを無効にしたい時）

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

#endif // OMOCHAYA_FULL_TUNE || OMOCHAYA_NO_DEBUG

        internal static string FormatMemorySize(int bytes) => string.Empty;

    }


#endif // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG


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
