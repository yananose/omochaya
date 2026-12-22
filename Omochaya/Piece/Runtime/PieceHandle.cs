// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PieceHandle.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Provides generation-aware identifiers, unified value/reference handles, instance cleaners,
//   and domain-reload reset utilities for the Omochaya Piece pooling system.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.piece.Editor")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.piece.Tests")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.story")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.story.Editor")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.story.Tests")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.story.tween")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.story.tween.Tests")]

namespace Omochaya
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using System.Text;
    using HiddenPiece;

    /// <summary>Provides high-performance, zero-allocation object pooling and intrusive stock utilities.</summary>
    public static partial class Piece
    {
        /// <summary>Manages static state reset callbacks when Domain Reload is disabled in Play Mode.</summary>
        public static class DomainReloadResetter
        {
#if UNITY_EDITOR
            static readonly List<Action> resetActions = new();

            /// <summary>Registers a callback action to be invoked upon domain reload or Play Mode entry.</summary>
            public static void Register(Action resetAction) => resetActions.Add(resetAction);

            /// <summary>Invokes all registered reset actions and clears debug monitors.</summary>
#if OMOCHAYA_NO_RUNTIME_INIT
#else
            [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
#endif
            public static void ResetAll()
            {
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                IPieceMonitorForDebug.Monitors.Clear();
#endif
                var count = resetActions.Count; // action中に追加されてもいいように
                for (var i=0; i<count; ++i) { resetActions[i](); }
            }
#else
            /// <summary>Registers a callback action to be invoked upon domain reload or Play Mode entry.</summary>
            [System.Diagnostics.Conditional("DUMMY")] public static void Register(Action _) { }

            /// <summary>Invokes all registered reset actions and clears debug monitors.</summary>
            [System.Diagnostics.Conditional("DUMMY")] public static void ResetAll() { }
#endif
        }


#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
        class CleanUpForMonitor
        {
            public static CleanUpForMonitor Shared;
            static CleanUpForMonitor()
            {
                Init();
                DomainReloadResetter.Register(Init);
            }
            static void Init() => Shared = new();

            Action action;
            internal void SetCleanUpForFinishInternal(Action action) => this.action = action;
            internal void DumpInternal(bool forLeak = false, string format = null)
            {
                StringBuilder sb = null;
                foreach (var monitor in IPieceMonitorForDebug.Monitors)
                {
                    if (forLeak && monitor.ActiveCount == 0) { continue; }
                    if (sb == null)
                    {
                        sb = new();
                        format ??= "Active: {0}, Worst: {1}, Capacity: {2}, Memory: {3}, Name: {4}";
                        format += "\n";
                    }
                    sb.AppendFormat(format
                    , monitor.ActiveCount
                    , monitor.WorstCount
                    , monitor.CapacityCount
                    , monitor.TotalBytes == 0 && monitor.CapacityCount != 0 ? "(ref)" : Dev.FormatMemorySize(monitor.TotalBytes)
                    , monitor.PieceName);
                }
                if (sb == null) { Dev.Log(Messages.DebugInfo.NoLeaked); }
                else if (!forLeak) { Dev.Log("{0}", sb); }
                else { Dev.LogWarning(Messages.Warnings.LeakedDetected, sb); }
            }
            internal void DumpOnFinishInternal()
            {
                if (this.action == null) { return; }
                this.action();
                this.action = null;
                Dump(true);
            }
        }

        /// <summary>Registers a cleanup callback executed when exiting Play Mode before leak detection runs.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void SetCleanUpForFinish(Action action)
            => CleanUpForMonitor.Shared.SetCleanUpForFinishInternal(action);

        /// <summary>Logs current usage statistics or active memory leaks for all registered pools and stocks.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Dump(bool forLeak = false, string format = null)
            => CleanUpForMonitor.Shared.DumpInternal(forLeak, format);

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void DumpOnFinish()
            => CleanUpForMonitor.Shared.DumpOnFinishInternal();
#else
        /// <summary>Registers a cleanup callback executed when exiting Play Mode before leak detection runs.</summary>
        [System.Diagnostics.Conditional("DUMMY")] public static void SetCleanUpForFinish(Action action) {}

        /// <summary>Logs current usage statistics or active memory leaks for all registered pools and stocks.</summary>
        [System.Diagnostics.Conditional("DUMMY")] public static void Dump(bool forLeak = false, string format = null) {}

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [System.Diagnostics.Conditional("DUMMY")] internal static void DumpOnFinish() {}
#endif

        /// <summary>Defines a pool or stock node capable of releasing an element by raw index.</summary>
        public interface IUnsafeNode { void UnsafeFree(int index); }

        /// <summary>Defines a pool or stock node capable of validating and releasing an element by generation-aware identifier.</summary>
        public interface INode : IUnsafeNode { bool IsValid(Id id); }

        /// <summary>Combines all lifecycle interfaces (<see cref="IStockable{T}"/>, <see cref="IExistable"/>, <see cref="INode"/>, and <see cref="IResettable"/>) for zero-overhead direct stocking across both typed and type-erased handles.</summary>
        public interface IFullHandleable<T> : IStockable<T>, IExistable, INode, IResettable where T : class { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static bool IsRefStruct<T>() => RuntimeHelpers.IsReferenceOrContainsReferences<T>() && typeof(T).IsValueType;

        /// <summary>Represents a generation-aware slot identifier used to prevent ABA access bugs.</summary>
        public readonly struct Id : IEquatable<Id>
        {
            // fields

            /// <summary>The internal array index and validation generation age of this identifier.</summary>
            public readonly int Index, Age;

            // constructors

            /// <summary>Initializes a new instance of the <see cref="Id"/> struct with a slot index and generation age.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            public Id(int index, int age) { this.Index = index; this.Age = age; }

            // properties

            /// <summary>Gets a value indicating whether this identifier is valid and assigned.</summary>
            public readonly bool IsValid
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
                get => 0 < this.Age;
            }

            // methods

            /// <summary>Determines whether this identifier matches the specified identifier.</summary>
            public readonly bool Matches(Id a) => this.Index == a.Index && this.Age == a.Age;

            // for collection（ユーザによる呼び出し禁止）

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public bool Equals(Id other) => Matches(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override bool Equals(object obj) => obj is Id other && Equals(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override int GetHashCode() => HashCode.Combine(Index, Age);
        }

        //--------------------------------------------------------------------------------------------
        // スロットとして扱う
        //--------------------------------------------------------------------------------------------

        /// <summary>Provides disposable, zero-allocation handles for value types and structs (including reference-containing structs).</summary>
        public static class Ref
        {

// ↓↓↓↓↓↓ ここからジェネリクスによるコードブロート対象 ↓↓↓↓↓↓

            sealed class MonoNode<T> : IStockable<MonoNode<T>>, IExistable, INode
            {
                // fields
                public T Value;

                // for IHandleable
                MonoNode<T> IStockable<MonoNode<T>>.Next { get; set; }

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void UnsafeFree(int _)
                {
                    this.Value = default;
                    this.UnsafeFree();
                }
                public int Age { get; set; }

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public bool IsValid(Id id) => id.IsValid && id.Age == this.Age;

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                [UnityEngine.Scripting.Preserve] public static Type GetOriginType() => typeof(T);
                [UnityEngine.Scripting.Preserve] public static int GetOriginSize() =>
                    Unsafe.SizeOf<T>() +
                    Unsafe.SizeOf<MonoNode<T>>() + // Next のサイズ
                    Unsafe.SizeOf<int>(); // Age のサイズ（パディングぶんは取れないけど...）
#endif
            }

            //--------------------------------------------------------------------------------------------
            // Handle<T>（型付き・世代管理あり）
            //--------------------------------------------------------------------------------------------

            /// <summary>Represents a typed, generation-aware handle for storing a struct or value of type <typeparamref name="T"/>.</summary>
            public readonly struct Handle<T> : IDisposable, IEquatable<Handle<T>>
            {
                // fields (16 Bytes)
                readonly MonoNode<T> mono;
                readonly Id id;

                // properties

                /// <summary>Gets a value indicating whether this handle is unassigned or empty.</summary>
                public bool IsEmpty
                {
                    [MethodImpl(MethodImplOptions.AggressiveInlining)]
                    get
                    {
                        // 参照を含む構造体（Stock<MonoNode<T>>）
                        if (IsRefStruct<T>()) { return this.mono == null; }

                        // その他（プール）
                        return !this.id.IsValid;
                    }
                }

                /// <summary>Gets a value indicating whether this handle points to a valid, active slot.</summary>
                public bool IsValid
                {
                    [MethodImpl(MethodImplOptions.AggressiveInlining)]
                    get
                    {
                        // 参照を含む構造体（Stock<MonoNode<T>>）
                        if (IsRefStruct<T>()) { return this.mono != null && this.mono.IsValid(this.id); }

                        // その他（プール）
                        return this.id.IsValid && Pool<T>.Shared.IsValid(this.id);
                    }
                }

                // constructors
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                Handle(MonoNode<T> mono, Id id)
                {
                    this.mono = mono;
                    this.id = id;
                }

                // methods

                /// <summary>Allocates a new slot from the shared pool or stock and returns its handle.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public static Handle<T> Alloc()
                {
                    // 参照を含む構造体（Stock<MonoNode<T>>）
                    if (IsRefStruct<T>())
                    {
                        var mono = Stock<MonoNode<T>>.Rent(out var age);
                        return new(mono, new(-1, age));
                    }

                    // その他（Pool） 
                    // 純粋な構造体やクラス。Stokableであっても。非同期タスクの戻り値などにそういったクラスを扱う場面を想定。
                    return new(null, Pool<T>.Shared.Alloc());
                }

                /// <summary>Gets a direct reference to the stored value.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public ref T Get()
                {
                    // 参照を含む構造体（Stock<MonoNode<T>>）
                    if (IsRefStruct<T>())
                    {
                        Dev.RuntimeAssert(this.mono != null && this.mono.IsValid(this.id));
                        return ref this.mono.Value;
                    }

                    // その他（Pool）
                    else { return ref Pool<T>.Shared.Get(this.id); }
                }

                /// <summary>Releases the underlying slot back to the pool or stock.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void Free()
                {
                    // 参照を含む構造体（Stock<MonoNode<T>>）
                    if (IsRefStruct<T>())
                    {
                        if (this.mono == null || !this.mono.IsValid(this.id)) { return; }
                        this.mono.UnsafeFree(-1);
                    }

                    // その他（Pool）
                    else { Pool<T>.Shared.Free(this.id); } // 参照を保持する心配がない場合でも使い勝手が良くないので default で初期化
                }

#region Boilerplate

                /// <summary>Releases the underlying slot when exiting a <c>using</c> scope.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void Dispose() => Free();

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public bool Equals(Handle<T> other) =>
                    ReferenceEquals(this.mono, other.mono) &&
                    this.id.Equals(other.id);

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override bool Equals(object obj) => obj is Handle<T> other && Equals(other);

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int GetHashCode() => HashCode.Combine(this.mono, this.id);

#endregion

            }

// ↑↑↑↑↑↑ ここまでジェネリクスによるコードブロート対象 ↑↑↑↑↑↑

            //--------------------------------------------------------------------------------------------
            // Handle（型消去版・世代管理あり）
            //--------------------------------------------------------------------------------------------

            /// <summary>Represents a type-erased, generation-aware handle for storing any struct or value.</summary>
            public readonly struct Handle : IDisposable, IEquatable<Handle>
            {
                // fields (16 Bytes)
                readonly INode node;
                readonly Id id;

                // properties

                /// <summary>Gets a value indicating whether this handle is unassigned or empty.</summary>
                public bool IsEmpty
                {
                    [MethodImpl(MethodImplOptions.AggressiveInlining)]
                    get => this.node == null;
                }

                /// <summary>Gets a value indicating whether this handle points to a valid, active slot.</summary>
                public bool IsValid
                {
                    [MethodImpl(MethodImplOptions.AggressiveInlining)]
                    get => this.node != null && this.node.IsValid(this.id);
                }

                // constructors
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                Handle(INode node, Id id)
                {
                    this.node = node;
                    this.id = id;
                }

                // methods

// ↓↓↓↓↓↓ ここからジェネリクスによるコードブロート対象 ↓↓↓↓↓↓

                /// <summary>Allocates a new slot for type <typeparamref name="T"/> and returns a type-erased handle.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public static Handle Alloc<T>()
                {
                    // 参照を含む構造体（Stock<MonoNode<T>>）
                    if (IsRefStruct<T>())
                    {
                        var mono = Stock<MonoNode<T>>.Rent(out var age);
                        return new(mono, new(-1, age));
                    }

                    // その他（Pool）
                    var pool = Pool<T>.Shared;
                    return new(pool, pool.Alloc());
                }

                /// <summary>Gets a direct reference to the stored value cast as type <typeparamref name="T"/>.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public ref T Get<T>()
                {
                    // 参照を含む構造体（Stock<MonoNode<T>>）
                    if (IsRefStruct<T>())
                    {
                        Dev.RuntimeAssert(this.node is MonoNode<T> && this.node.IsValid(this.id));
                        return ref Unsafe.As<MonoNode<T>>(this.node).Value;
                    }

                    // その他（Pool）
                    Dev.RuntimeAssert(this.node == Pool<T>.Shared);
                    return ref Pool<T>.Shared.Get(this.id);
                }

// ↑↑↑↑↑↑ ここまでジェネリクスによるコードブロート対象 ↑↑↑↑↑↑

                /// <summary>Releases the underlying slot back to the pool or stock.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void Free()
                {
                    if (!IsValid) { return; }
                    this.node.UnsafeFree(this.id.Index);
                }

#region Boilerplate

                /// <summary>Releases the underlying slot when exiting a <c>using</c> scope.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void Dispose() => Free();

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public bool Equals(Handle other) =>
                    ReferenceEquals(this.node, other.node) &&
                    this.id.Equals(other.id);

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override bool Equals(object obj) => obj is Handle other && Equals(other);

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int GetHashCode() => HashCode.Combine(this.node, this.id);

#endregion

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                public override string ToString() => $"{base.ToString()} [{(this.node is IPieceMonitorForDebug m ? m.PieceName : this.node?.ToString())}]";
#endif
            }

            //--------------------------------------------------------------------------------------------
            // UnsafeHandle<T>（型付き・世代検証なし）
            //--------------------------------------------------------------------------------------------

// ↓↓↓↓↓↓ ここからジェネリクスによるコードブロート対象 ↓↓↓↓↓↓

            sealed class UnsafeMonoNode<T> : IStockable<UnsafeMonoNode<T>>, IUnsafeNode
            {
                // fields
                public T Value;

                // for IStockable
                UnsafeMonoNode<T> IStockable<UnsafeMonoNode<T>>.Next { get; set; }

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void UnsafeFree(int _)
                {
                    this.Value = default;
                    this.UnsafeFree();
                }

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                [UnityEngine.Scripting.Preserve] public static Type GetOriginType() => typeof(T);
                [UnityEngine.Scripting.Preserve] public static int GetOriginSize() =>
                    Unsafe.SizeOf<T>() +
                    Unsafe.SizeOf<UnsafeMonoNode<T>>(); // Next のサイズ
#endif
            }

            /// <summary>Represents a typed, lightweight handle without generation validation for maximum performance.</summary>
            public readonly struct UnsafeHandle<T> : IDisposable, IEquatable<UnsafeHandle<T>>
            {
                // fields (16 Bytes)
                readonly UnsafeMonoNode<T> mono;
                readonly int index;
                readonly bool inUse; // index をずらす方法だと頻度の高い Get でオフセット演算が追加になって重くなるのでこっち。

                // properties

                /// <summary>Gets a value indicating whether this handle is unassigned or empty.</summary>
                public bool IsEmpty
                {
                    [MethodImpl(MethodImplOptions.AggressiveInlining)]
                    get => !this.inUse;
                }

                // constructors
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                UnsafeHandle(UnsafeMonoNode<T> mono, int index)
                {
                    this.mono = mono;
                    this.index = index;
                    this.inUse = true;
                }

                // methods

                /// <summary>Allocates a new slot without generation tracking and returns its unsafe handle.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public static UnsafeHandle<T> Alloc()
                {
                    // 参照を含む構造体（Stock<UnsafeMonoNode<T>>）
                    if (IsRefStruct<T>())
                    {
                        var mono = Stock<UnsafeMonoNode<T>>.Rent();
                        return new(mono, -1);
                    }

                    // その他（Pool）
                    return new(null, UnsafePool<T>.Shared.Alloc());
                }

                /// <summary>Gets a direct reference to the stored value without generation validation.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public ref T Get()
                {
                    Dev.RuntimeAssert(!IsEmpty);

                    // 参照を含む構造体（Stock<UnsafeMonoNode<T>>）
                    if (IsRefStruct<T>()) { return ref this.mono.Value; }

                    // その他（Pool）
                    else { return ref UnsafePool<T>.Shared.UnsafeGet(this.index); }
                }

                /// <summary>Releases the underlying slot back to the pool or stock without validation.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void Free()
                {
                    if (IsEmpty) { return; }

                    // 参照を含む構造体（Stock<UnsafeMonoNode<T>>）
                    if (IsRefStruct<T>()) { this.mono.UnsafeFree(-1); }

                    // その他（Pool）
                    else { UnsafePool<T>.Shared.UnsafeFree(this.index); } // 参照を保持する心配がない場合でも使い勝手が良くないので default で初期化
                }

#region Boilerplate

                /// <summary>Releases the underlying slot when exiting a <c>using</c> scope.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void Dispose() => Free();

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public bool Equals(UnsafeHandle<T> other) =>
                    ReferenceEquals(this.mono, other.mono) &&
                    this.index == other.index &&
                    this.inUse == other.inUse;

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override bool Equals(object obj) => obj is UnsafeHandle<T> other && Equals(other);

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int GetHashCode() => HashCode.Combine(this.mono, this.index, this.inUse);

#endregion

            }

// ↑↑↑↑↑↑ ここまでジェネリクスによるコードブロート対象 ↑↑↑↑↑↑

            //--------------------------------------------------------------------------------------------
            // UnsafeHandle（型消去版・世代検証なし）
            //--------------------------------------------------------------------------------------------

            /// <summary>Represents a type-erased, lightweight handle without generation validation.</summary>
            public readonly struct UnsafeHandle : IDisposable, IEquatable<UnsafeHandle>
            {
                // fields (16 Bytes)
                readonly IUnsafeNode node;
                readonly int index;

                // properties

                /// <summary>Gets a value indicating whether this handle is unassigned or empty.</summary>
                public bool IsEmpty
                {
                    [MethodImpl(MethodImplOptions.AggressiveInlining)]
                    get => this.node == null;
                }

                // constructors

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                UnsafeHandle(IUnsafeNode node, int index)
                {
                    this.node = node;
                    this.index = index;
                }

                // methods

// ↓↓↓↓↓↓ ここからジェネリクスによるコードブロート対象 ↓↓↓↓↓↓

                /// <summary>Allocates a new slot for type <typeparamref name="T"/> without generation tracking.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public static UnsafeHandle Alloc<T>()
                {
                    // 参照を含む構造体（Stock<UnsafeMonoNode<T>>）
                    if (IsRefStruct<T>())
                    {
                        var mono = Stock<UnsafeMonoNode<T>>.Rent();
                        return new(mono, -1);
                    }

                    // その他（Pool）
                    var pool = UnsafePool<T>.Shared;
                    return new(pool, pool.Alloc());
                }

                /// <summary>Gets a direct reference to the stored value cast as type <typeparamref name="T"/> without validation.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public ref T Get<T>()
                {
                    // 参照を含む構造体（Stock<UnsafeMonoNode<T>>）
                    if (IsRefStruct<T>())
                    {
                        Dev.RuntimeAssert(this.node is UnsafeMonoNode<T>);
                        return ref Unsafe.As<UnsafeMonoNode<T>>(this.node).Value;
                    }

                    // その他（Pool）
                    Dev.RuntimeAssert(this.node == UnsafePool<T>.Shared);
                    return ref UnsafePool<T>.Shared.UnsafeGet(this.index);
                }

// ↑↑↑↑↑↑ ここまでジェネリクスによるコードブロート対象 ↑↑↑↑↑↑

                /// <summary>Releases the underlying slot back to the pool or stock without validation.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void Free()
                {
                    if (IsEmpty) { return; }
                    this.node.UnsafeFree(this.index);
                }

#region Boilerplate

                /// <summary>Releases the underlying slot when exiting a <c>using</c> scope.</summary>
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public void Dispose() => Free();

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public bool Equals(UnsafeHandle other) =>
                    ReferenceEquals(this.node, other.node) &&
                    this.index == other.index;

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override bool Equals(object obj) => obj is UnsafeHandle other && Equals(other);

                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int GetHashCode() => HashCode.Combine(this.node, this.index);

#endregion

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                public override string ToString() => $"{base.ToString()} [{(this.node is IPieceMonitorForDebug m ? m.PieceName : this.node?.ToString())}]";
#endif
            }
        }

        //--------------------------------------------------------------------------------------------
        // クラスのインスタンスを扱う
        //--------------------------------------------------------------------------------------------

        /// <summary>Manages custom reset callbacks for non-stockable class instances recycled via <see cref="Handle{T}"/> or <see cref="UnsafeHandle{T}"/>.</summary>
        public class Cleaner<T> where T : class, new()
        {
            readonly static Cleaner<T> Shared = new();

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            bool hasWarned;
            static Cleaner()
            {
                DomainReloadResetter.Register(static () => Shared.hasWarned = false);
            }
#endif

            static readonly bool IsStringBuilder = typeof(T) == typeof(StringBuilder);
            static readonly bool IsResettable = typeof(IResettable).IsAssignableFrom(typeof(T));
            Action<T> action;
            Cleaner()
            {
                if (typeof(IList).IsAssignableFrom(typeof(T)))
                {
                    this.action = static item => Unsafe.As<IList>(item).Clear();
                }
                else if (typeof(IDictionary).IsAssignableFrom(typeof(T)))
                {
                    this.action = static item => Unsafe.As<IDictionary>(item).Clear();
                }
            }

            /// <summary>Registers a cleanup action to reset instances of <typeparamref name="T"/> upon release.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void Register(Action<T> action) => Shared.RegisterInternal(action);

            /// <summary>Executes the registered cleanup logic on the specified instance.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void Clean(T item) => Shared.CleanInternal(item);

            void RegisterInternal(Action<T> action)
            {
                Dev.Assert(!IsStringBuilder && !IsResettable);
                this.action = action;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            void CleanInternal(T item)
            {
                if (IsStringBuilder) { Unsafe.As<StringBuilder>(item).Clear(); }
                else if (IsResettable) { Unsafe.As<IResettable>(item).Reset(); } // インライン展開されて他の分岐が消えるなら全部この形式にしたい気分...
                else if (this.action != null) { this.action(item); }
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                else if (!this.hasWarned)
                {
                    this.hasWarned = true;
                    Dev.LogWarning(Messages.Warnings.CleanerNotRegistered, typeof(T));
                }
#endif
            }
        }

        static class BodyPool<T>
            where T : class, new()
        {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static BodyPool()
            {
                Init();
                DomainReloadResetter.Register(Init);
            }
            static void Init() => core = new();
            internal static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            internal static readonly Core Shared = new();
#endif
            internal sealed class Core : PoolBase<PoolMeta, T>
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public Id AllocAndEnsure()
                {
                    var id = Alloc();
                    ref var item = ref UnsafeGetInternal(id.Index);
                    if (item is null) { item = new(); } // Unity Object は扱えないはずだけど一応偽装nullは見ないように。
                    return id;
                }

                // BodyPoolの解放時の挙動を Age無効化 -> cleanあり -> defaultクリアなし に統一
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                internal override void UnsafeFreeInternal(int index)
                {
                    ref var slot = ref this.UnsafeGetSlot(index);
                    slot.Meta.Age = -slot.Meta.Age;
                    var item = slot.Value;
                    Cleaner<T>.Clean(item);
                    UnsafeFreeOnly(index);
                }

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => PieceDev.BodyPool<T>.Name;
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int TotalBytes => 0; // インスタンスのサイズが取れないので。
#endif
            }
        }

        static class UnsafeBodyPool<T>
            where T : class, new()
        {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static UnsafeBodyPool()
            {
                Init();
                DomainReloadResetter.Register(Init);
            }
            static void Init() => core = new();
            internal static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            internal static readonly Core Shared = new();
#endif
            internal sealed class Core : UnsafePoolBase<UnsafePoolMeta, T>
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public int AllocAndEnsure()
                {
                    var index = Alloc();
                    ref var item = ref UnsafeGet(index);
                    if (item is null) { item = new(); } // Unity Object は扱えないはずだけど一応偽装nullは見ないように。
                    return index;
                }

                // BodyPoolの解放時の挙動を cleanあり、defaultクリアなし に統一
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                internal override void UnsafeFreeInternal(int index)
                {
                    var item = this.UnsafeGetSlot(index).Value;
                    Cleaner<T>.Clean(item);
                    UnsafeFreeOnly(index);
                }


#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => PieceDev.UnsafeBodyPool<T>.Name;
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int TotalBytes => 0; // インスタンスのサイズが取れないので。
#endif
            }
        }

        //--------------------------------------------------------------------------------------------
        // Handle<T>（型付き・世代管理あり）
        //--------------------------------------------------------------------------------------------

        /// <summary>Represents a typed, generation-aware handle for recycling class instances of type <typeparamref name="T"/>.</summary>
        public readonly struct Handle<T> : IDisposable, IEquatable<Handle<T>>
            where T : class, new()
        {
            // statics
            internal static readonly bool IsDirect =
                typeof(IStockable<T>).IsAssignableFrom(typeof(T)) &&
                typeof(IExistable).IsAssignableFrom(typeof(T));

            // fields (16 Bytes)
            readonly T item;
            readonly Id id;

            // properties

            /// <summary>Gets a value indicating whether this handle is unassigned or empty.</summary>
            public bool IsEmpty
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get
                {
                    // 直接扱えるクラス（Stock<T>）
                    if (IsDirect) { return this.item == null; }

                    // その他のクラス（クラス配列）
                    else { return !this.id.IsValid; }
                }
            }

            /// <summary>Gets a value indicating whether this handle points to a valid, active slot.</summary>
            public bool IsValid
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get
                {
                    // 直接扱えるクラス（Stock<T>）
                    if (IsDirect) { return this.item != null && this.id.Age == Unsafe.As<IExistable>(this.item).Age; }

                    // その他のクラス（クラス配列）
                    else { return this.id.IsValid && BodyPool<T>.Shared.IsValid(this.id); }
                }
            }

            // constructors
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            Handle(T node, Id id)
            {
                this.item = node;
                this.id = id;
            }

            // methods

            /// <summary>Rents a recycled instance from the shared stock or pool and returns its handle.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static Handle<T> Rent()
            {
                // 直接扱えるクラス（Stock<T>）
                if (IsDirect) { return new(Stock<T>.Rent(out var age), new(-1, age)); }

                // その他のクラス（クラス配列）
                else { return new(null, BodyPool<T>.Shared.AllocAndEnsure()); }
            }

            /// <summary>Gets the underlying recycled class instance.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public T Get()
            {
                // 直接扱えるクラス（Stock<T>）
                if (IsDirect)
                {
                    Dev.RuntimeAssert(this.item != null && this.id.Age == Unsafe.As<IExistable>(this.item).Age);
                    return this.item;
                }

                // その他のクラス（クラス配列）
                else { return BodyPool<T>.Shared.Get(this.id); }
            }

            /// <summary>Returns the underlying instance back to the shared stock or pool.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Return()
            {
                // 直接扱えるクラス（Stock<T>）
                if (IsDirect)
                {
                    if (this.item == null || this.id.Age != Unsafe.As<IExistable>(this.item).Age) { return; }
                    Stock<T>.Return(this.item);
                }

                // その他のクラス（クラス配列）
                else { BodyPool<T>.Shared.Free(this.id); }
            }

#region Boilerplate

            /// <summary>Returns the underlying instance when exiting a <c>using</c> scope.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose() => Return();

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public bool Equals(Handle<T> other) =>
                ReferenceEquals(this.item, other.item) &&
                this.id.Equals(other.id);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override bool Equals(object obj) => obj is Handle<T> other && Equals(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override int GetHashCode() => HashCode.Combine(this.item, this.id);

#endregion

        }

        //--------------------------------------------------------------------------------------------
        // Handle（型消去版・世代管理あり）
        //--------------------------------------------------------------------------------------------

        /// <summary>Represents a type-erased, generation-aware handle for recycling class instances.</summary>
        public readonly struct Handle : IDisposable, IEquatable<Handle>
        {
            // nested types
            static class Types<T> where T : class, new()
            {
                internal static readonly bool IsDirect =
                    typeof(IStockable<T>).IsAssignableFrom(typeof(T)) &&
                    typeof(IExistable).IsAssignableFrom(typeof(T)) &&
                    typeof(INode).IsAssignableFrom(typeof(T));
            }

            // fields (16 Bytes)
            readonly INode node;
            readonly Id id;

            // properties

            /// <summary>Gets a value indicating whether this handle is unassigned or empty.</summary>
            public bool IsEmpty
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.node == null;
            }

            /// <summary>Gets a value indicating whether this handle points to a valid, active slot.</summary>
            public bool IsValid
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.node != null && this.node.IsValid(this.id);
            }

            // constructors
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            Handle(INode node, Id id)
            {
                this.node = node;
                this.id = id;
            }

            // methods

            /// <summary>Rents a recycled instance of type <typeparamref name="T"/> and returns a type-erased handle.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static Handle Rent<T>() where T : class, new()
            {
                // 直接扱えるクラス（Stock<T>）
                if (Types<T>.IsDirect)
                {
                    var item = Stock<T>.Rent(out var age);
                    return new(Unsafe.As<INode>(item), new(-1, age));
                }

                // その他のクラス（クラス配列）
                var pool = BodyPool<T>.Shared;
                return new(pool, pool.AllocAndEnsure());
            }

            /// <summary>Gets the underlying recycled class instance cast as type <typeparamref name="T"/>.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public T Get<T>() where T : class, new()
            {
                // 直接扱えるクラス（Stock<T>）
                if (Types<T>.IsDirect)
                {
                    Dev.RuntimeAssert(this.node is T && this.node.IsValid(this.id));
                    return Unsafe.As<T>(this.node);
                }

                // その他のクラス（クラス配列）
                Dev.RuntimeAssert(this.node == BodyPool<T>.Shared);
                return BodyPool<T>.Shared.Get(this.id);
            }

            /// <summary>Returns the underlying instance back to the shared stock or pool.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Return()
            {
                if (!IsValid) { return; }
                this.node.UnsafeFree(this.id.Index);
            }

#region Boilerplate

            /// <summary>Returns the underlying instance when exiting a <c>using</c> scope.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose() => Return();

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public bool Equals(Handle other) =>
                ReferenceEquals(this.node, other.node) &&
                this.id.Equals(other.id);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override bool Equals(object obj) => obj is Handle other && Equals(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override int GetHashCode() => HashCode.Combine(this.node, this.id);

#endregion

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            public override string ToString() => $"{base.ToString()} [{(this.node is IPieceMonitorForDebug m ? m.PieceName : this.node?.ToString())}]";
#endif
        }

        //--------------------------------------------------------------------------------------------
        // UnsafeHandle<T>（型付き・世代検証なし）
        //--------------------------------------------------------------------------------------------

        /// <summary>Represents a typed, lightweight handle without generation validation for recycling class instances of type <typeparamref name="T"/>.</summary>
        public readonly struct UnsafeHandle<T> : IDisposable, IEquatable<UnsafeHandle<T>>
            where T : class, new()
        {
            // statics
            internal static readonly bool IsDirect =
                typeof(IStockable<T>).IsAssignableFrom(typeof(T));

            // fields (16 Bytes)
            readonly T item;
            readonly int index;
            readonly bool inUse;

            // properties

            /// <summary>Gets a value indicating whether this handle is unassigned or empty.</summary>
            public bool IsEmpty
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => !this.inUse;
            }

            // constructors
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            UnsafeHandle(T node, int index)
            {
                this.item = node;
                this.index = index;
                this.inUse = true;
            }

            // methods

            /// <summary>Rents a recycled instance from the shared stock or pool and returns its handle.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static UnsafeHandle<T> Rent()
            {
                // 直接扱えるクラス（Stock<T>）
                if (IsDirect) { return new(Stock<T>.Rent(), -1); }

                // その他のクラス（クラス配列）
                else { return new(null, UnsafeBodyPool<T>.Shared.AllocAndEnsure()); }
            }

            /// <summary>Gets the underlying recycled class instance without generation validation.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public T Get()
            {
                Dev.RuntimeAssert(!IsEmpty);

                // 直接扱えるクラス（Stock<T>）
                if (IsDirect) { return this.item; }

                // その他のクラス（クラス配列）
                else { return UnsafeBodyPool<T>.Shared.UnsafeGet(this.index); }
            }

            /// <summary>Returns the underlying instance back to the shared stock or pool.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Return()
            {
                if (IsEmpty) { return; }

                // 直接扱えるクラス（Stock<T>）
                if (IsDirect) { Stock<T>.Return(this.item); }

                // その他のクラス（クラス配列）
                else { UnsafeBodyPool<T>.Shared.UnsafeFree(this.index); }
            }

#region Boilerplate

            /// <summary>Returns the underlying instance when exiting a <c>using</c> scope.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose() => Return();

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public bool Equals(UnsafeHandle<T> other) =>
                ReferenceEquals(this.item, other.item) &&
                this.index == other.index &&
                this.inUse == other.inUse;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override bool Equals(object obj) => obj is UnsafeHandle<T> other && Equals(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override int GetHashCode() => HashCode.Combine(this.item, this.index, this.inUse);

#endregion

        }

        //--------------------------------------------------------------------------------------------
        // UnsafeHandle（型消去版・世代検証なし）
        //--------------------------------------------------------------------------------------------

        /// <summary>Represents a type-erased, lightweight handle without generation validation for recycling class instances.</summary>
        public readonly struct UnsafeHandle : IDisposable, IEquatable<UnsafeHandle>
        {
            // nested types
            static class Types<T> where T : class, new()
            {
                internal static readonly bool IsDirect =
                    typeof(IStockable<T>).IsAssignableFrom(typeof(T)) &&
                    typeof(IUnsafeNode).IsAssignableFrom(typeof(T));
            }

            // fields (16 Bytes)
            readonly IUnsafeNode node;
            readonly int index;

            // properties

            /// <summary>Gets a value indicating whether this handle is unassigned or empty.</summary>
            public bool IsEmpty
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.node == null;
            }

            // constructors
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            UnsafeHandle(IUnsafeNode node, int index)
            {
                this.node = node;
                this.index = index;
            }

            // methods

            /// <summary>Rents a recycled instance of type <typeparamref name="T"/> and returns a type-erased handle.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static UnsafeHandle Rent<T>() where T : class, new()
            {
                // 直接扱えるクラス（Stock<T>）
                if (Types<T>.IsDirect)
                {
                    var item = Stock<T>.Rent();
                    return new(Unsafe.As<IUnsafeNode>(item), -1);
                }

                // その他のクラス（クラス配列）
                var pool = UnsafeBodyPool<T>.Shared;
                return new(pool, pool.AllocAndEnsure());
            }

            /// <summary>Gets the underlying recycled class instance cast as type <typeparamref name="T"/> without validation.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public T Get<T>() where T : class, new()
            {
                // 直接扱えるクラス（Stock<T>）
                if (Types<T>.IsDirect)
                {
                    Dev.RuntimeAssert(this.node is T);
                    return Unsafe.As<T>(this.node);
                }

                // その他のクラス（クラス配列）
                Dev.RuntimeAssert(this.node == UnsafeBodyPool<T>.Shared);
                return UnsafeBodyPool<T>.Shared.UnsafeGet(this.index);
            }

            /// <summary>Returns the underlying instance back to the shared stock or pool.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Return()
            {
                if (IsEmpty) { return; }
                this.node.UnsafeFree(this.index);
            }

#region Boilerplate

            /// <summary>Returns the underlying instance when exiting a <c>using</c> scope.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose() => Return();

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public bool Equals(UnsafeHandle other) =>
                ReferenceEquals(this.node, other.node) &&
                this.index == other.index;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override bool Equals(object obj) => obj is UnsafeHandle other && Equals(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override int GetHashCode() => HashCode.Combine(this.node, this.index);

#endregion

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            public override string ToString() => $"{base.ToString()} [{(this.node is IPieceMonitorForDebug m ? m.PieceName : this.node?.ToString())}]";
#endif
        }
    }
}
