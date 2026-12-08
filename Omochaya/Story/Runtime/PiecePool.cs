// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PiecePool.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Implements highly optimized generation-aware object pools, managing unified single-type arrays
//   and cache-efficient split hot/cool structures.
// </summary>
// --------------------------------------------------------------------------------------------------------------------
namespace Omochaya
{
    using System;
    using System.Runtime.CompilerServices;
    using UnityEngine;
    using HiddenStory;

    public static partial class Piece
    {
        /// <summary>Provides global configurations, identifier structures, and capacity calculation utilities for the unified pooling system.</summary>
        public static class Pool
        {
            /// <summary>Expands the specified raw array to the exact capacity, logging a diagnostic warning upon resizing.</summary>
            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            public static void Expand<T>(ref T[] array, int count)
            {
                if (array == null) { array = new T[count]; }
                else
                {
                    Dev.Assert(array.Length < count);
                    Dev.LogWarning(string.Format(Messages.Warnings.ArrayExpanded, array.Length, count, Dev.FormatMemorySize(Unsafe.SizeOf<T>() * count), typeof(T).Name));
                    System.Array.Resize(ref array, count);
                }
            }

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            class CleanUpForMonitor
            {
                public static CleanUpForMonitor Shared;
                static CleanUpForMonitor()
                {
                    Init();
                    Utils.DomainReloadResetter.Register(Init);
                }
                static void Init() => Shared = new();

                Action action;
                internal void SetCleanUpForFinishInternal(Action action) => this.action = action;
                internal void DumpInternal(bool forLeak = false, string format = null)
                {
                    var sb = new System.Text.StringBuilder();
                    format ??= "Active: {0}, Worst: {1}, Capacity: {2}, Memory: {3}, Name: {4}";
                    format += "\n";
                    foreach (var monitor in IPieceMonitorForDebug.Monitors)
                    {
                        if (forLeak && monitor.ActiveCount == 0) { continue; }
                        sb.AppendFormat(format
                        , monitor.ActiveCount
                        , monitor.WorstCount
                        , monitor.CapacityCount
                        , monitor.TotalBytes == 0 ? "(ref)" : DevForEditor.FormatMemorySize(monitor.TotalBytes)
                        , monitor.PieceName);
                    }
                    if (!forLeak) { Dev.Log(sb); }
                    else if (0 < sb.Length) { Dev.LogWarning($"Leaked !!!\n{sb}"); }
                    else { Dev.Log("No Leaked."); }
                }
                internal void DumpOnFinishInternal()
                {
                    if (this.action == null) { return; }
                    this.action();
                    this.action = null;
                    Dump(true);
                }
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void SetCleanUpForFinish(Action action)
                => CleanUpForMonitor.Shared.SetCleanUpForFinishInternal(action);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static void Dump(bool forLeak = false, string format = null)
                => CleanUpForMonitor.Shared.DumpInternal(forLeak, format);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal static void DumpOnFinish()
                => CleanUpForMonitor.Shared.DumpOnFinishInternal();
#else
            [System.Diagnostics.Conditional("DUMMY")] public static void SetCleanUpForFinish(Action action) {}
            [System.Diagnostics.Conditional("DUMMY")] public static void Dump(bool forLeak = false, string format = null) {}
            [System.Diagnostics.Conditional("DUMMY")] internal static void DumpOnFinish() {}

#endif
        }

        // 構造体配列によるプールの実装。index管理のためABA問題は使用する側で解決すること。
        /// <summary>A standard single-type instance pool managed through static shared access.</summary>
        public static class UnsafePool<T>
        {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static UnsafePool()
            {
                Init();
                Utils.DomainReloadResetter.Register(Init);
            }
            static void Init() => core = new();

            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static readonly Core Shared = new();
#endif
            public sealed class Core : UnsafePoolBase<UnsafePoolMeta, T>
            {
                internal Core() {} // 外部では new させない

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => Dev.UnsafePool<T>.Name;
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int TotalBytes => ItemSize * Length;
#endif
            }
        }

        // 構造体配列によるプールの実装。ID管理のためABA問題は起きない。
        /// <summary>A standard single-type instance pool managed through static shared access.</summary>
        public static class Pool<T>
        {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static Pool()
            {
                Init();
                Utils.DomainReloadResetter.Register(Init);
            }
            static void Init() => core = new();

            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static readonly Core Shared = new();
#endif
            public sealed class Core : PoolBase<PoolMeta, T>
            {
                internal Core() {} // 外部では new させない

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => Dev.Pool<T>.Name;
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int TotalBytes => ItemSize * Length;
#endif
            }
        }

        /// <summary>A split-data instance pool managing hot and cool data structures for enhanced cache efficiency.</summary>
        public static class Pool<HOT, COOL>
        {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static Pool()
            {
                Init();
                Utils.DomainReloadResetter.Register(Init);
            }
            static void Init() => core = new();

            /// <summary>The globally shared singleton instance of this split hot/cool data pool.</summary>
            public static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static readonly Core Shared = new();
#endif
            public sealed class Core : PoolBase<PoolMeta, HOT, COOL>
            {
                internal Core() {} // 外部では new させない

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => Dev.Pool<HOT, COOL>.Name;
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int TotalBytes => ItemSize * Length;
#endif
            }
        }

        // 型によっては使わないジェネリッククラスのメソッドを拡張メソッドとすることでコードブロートを抑制

        /// <summary>Gets a direct reference to the metadata at the raw index without identifier validation.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref M UnsafeGetMeta<M, V>(this UnsafePoolBase<M, V> self, int index)
            where M : struct, IUnsafePoolMeta
            => ref self.UnsafeGetSlot(index).Meta;

        /// <summary>Gets a reference to the metadata associated with the specified valid identifier.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref M GetMeta<M, V>(this PoolBase<M, V> self, Id id)
            where M : struct, IPoolMeta
        {
            Dev.RuntimeAssert(self.IsValid(id));
            return ref self.UnsafeGetMeta(id.Index);
        }

        /// <summary>Forcibly advances the generation age of the metadata at the raw index without validation.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void UnsafeReborn<M, V>(this PoolBase<M, V> self, int index)
            where M : struct, IPoolMeta
        {
            ref var meta = ref self.UnsafeGetMeta(index);
            var age = meta.Age;
            if (++age == 0) { age = 1; }
            meta.Age = age;
        }

        /// <summary>Advances the generation age of the metadata associated with the specified identifier.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Reborn<M, V>(this PoolBase<M, V> self, Id id)
            where M : struct, IPoolMeta
        {
            if (self.IsValid(id)) { self.UnsafeReborn(id.Index); }
        }

        /// <summary>Retrieves the current identifier for the raw index using its active generation age.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Id UnsafeGetId<M, V>(this PoolBase<M, V> self, int index)
            where M : struct, IPoolMeta
            => new(index, self.UnsafeGetMeta(index).Age);

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜

        /// <summary>Don't touch! Only for system.（継承しないでください）</summary>
        public interface IUnsafePoolMeta { }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public struct UnsafePoolMeta : IUnsafePoolMeta { }

        /// <summary>Don't touch! Only for system.（継承しないでください）</summary>
        public interface IPoolMeta : IUnsafePoolMeta { int Age { get; set; } }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public struct PoolMeta : IPoolMeta
        {
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public int Age { readonly get; set; }
        }

        /// <summary>Don't touch! Only for system.（継承しないでください）</summary>
        public abstract class PoolCore
#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            : IPieceMonitorForDebug
#endif
        {
            // fields
            int[] nextFree;
            int count = 1;
            int freeHead;

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            int useCount;
            int worstCount;

            // properties

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public int ActiveCount => this.useCount;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public int WorstCount => this.worstCount;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public int CapacityCount => Length;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public abstract string PieceName { get; }
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public abstract int TotalBytes { get; }
#endif

            /// <summary>Gets a value indicating whether the internal pool structures have been initialized and are valid.</summary>
            public bool IsValid
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.nextFree != null;
            }

            /// <summary>Gets the current total allocated capacity of the underlying pool array.</summary>
            public int Length
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.count;
            }

            protected int ItemSize
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => Unsafe.SizeOf<int>();
            }

            // constructors
#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            protected PoolCore() => Dev.PieceMonitorRegister(this);
#endif

            // methods

            protected virtual int InitCount => 4;

            protected abstract void ExpandArray(int count);

            /// <summary>Expands the pool capacity to the specified count if it exceeds the current capacity.</summary>
            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            public void Expand(int newCount = 0)
            {
                var oldCount = Length;
                if (newCount == 0)
                {
                    if (oldCount == 1) { newCount = InitCount; } // 初期値:4(派生クラスでなら指定可)
                    else { newCount = oldCount * 2; } // 倍
                }
                else if (newCount <= oldCount)
                {
                    Dev.LogWarning(string.Format(Messages.Warnings.ExpandOnly, oldCount, newCount));
                    return;
                }
                if (this.nextFree == null)
                {
                    if (this.freeHead == 0) // 同時に2個以上使用したことがなく、現在は1つも使用していない状態
                    {
                        this.freeHead = -1;
                        oldCount = 0;
                    }
                }
                ExpandArray(newCount);
                Pool.Expand(ref this.nextFree, newCount);
                this.count = newCount;
                for (var i = oldCount; i < newCount-1; ++i) { this.nextFree[i] = i + 1; }
                this.nextFree[newCount - 1] = this.freeHead;
                this.freeHead = oldCount;
            }

            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            internal int Alloc()
            {
                if (this.freeHead == -1) { Expand(); }

                var index = this.freeHead;
                this.freeHead = this.nextFree == null ? -1 : this.nextFree[index];

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
                this.useCount++;
                this.worstCount = Mathf.Max(this.worstCount, this.useCount);
#endif

                return index;
            }

            /// <summary>Releases the slot at the raw index back to the pool without identifier validation.</summary>
            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            public virtual void UnsafeFreeOnly(int index)
            {
                if (this.nextFree == null) { Dev.Assert(index == 0); }
                else { this.nextFree[index] = this.freeHead; }
                this.freeHead = index;

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
                this.useCount--;
#endif
            }
        }

// ↓↓↓↓↓↓ ここからジェネリクスによるコードブロート対象 ↓↓↓↓↓↓

        /// <summary>Don't touch! Only for system.（継承しないでください）</summary>
        public abstract class UnsafePoolBase<M, V> : PoolCore, IUnsafeNode
            where M : struct, IUnsafePoolMeta
        {
            // inner classes
            internal struct PoolSlot
            {
                internal M Meta;
                internal V Value;
            }

            // fields
            PoolSlot[] array;
            PoolSlot origin;

            // properties

            protected new int ItemSize
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => base.ItemSize + Unsafe.SizeOf<PoolSlot>();
            }

            // methods

            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            protected override void ExpandArray(int count)
            {
                var copy = this.array == null;
                Pool.Expand(ref this.array, count);
                if (copy) { this.array[0] = this.origin; this.origin = default; }
            }

            /// <summary>Releases the slot at the raw index back to the pool without identifier validation.</summary>
            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            public virtual void UnsafeFree(int index)
            {
                UnsafeFreeOnly(index);
                if (this.array == null) { this.origin.Value = default; }
                else { this.array[index].Value = default; }
            }

            /// <summary>Gets a direct reference to the element at the raw index without identifier validation.</summary>
            /// <remarks>
            /// <b>WARNING: Reference Invalidation Risk</b><br/>
            /// Do not hold the returned <c>ref T</c> in a local variable across calls to <c>Alloc()</c> on the same pool.<br/>
            /// If the pool expands (resizes) its internal array, the held reference will point to invalid memory, leading to critical bugs or data loss.<br/>
            /// <br/>
            /// <i>Note: <c>UnsafeGet()</c> is highly optimized and lightweight. Always re-fetch the reference after any operation that might allocate.</i>
            /// </remarks>
            /// <example>
            /// <code>
            /// // ❌ BAD:
            /// ref var item = ref pool.UnsafeGet(index);
            /// pool.Alloc(); // Expansion might invalidate 'item'!
            /// item.Value = 10;
            /// 
            /// // ⭕ GOOD:
            /// pool.UnsafeGet(index).Value = 10;
            /// pool.Alloc();
            /// pool.UnsafeGet(index).Value = 20;
            /// </code>
            /// </example>
            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            public ref V UnsafeGet(int index) => ref UnsafeGetSlot(index).Value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            internal ref PoolSlot UnsafeGetSlot(int index)
            {
                if (this.array == null) { return ref this.origin; }
                else { return ref this.array[index]; }
            }
        }

        /// <summary>Don't touch! Only for system.（継承しないでください）</summary>
        public abstract class PoolBase<M, V> : UnsafePoolBase<M, V>, INode
            where M : struct, IPoolMeta
        {
            /// <summary>Allocates an empty slot from the pool and returns its unique identifier.</summary>
            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            public new Id Alloc()
            {
                var index = base.Alloc();
                ref var meta = ref this.UnsafeGetSlot(index).Meta;
                if (meta.Age == 0) { meta.Age = 1; }
                return new(index, meta.Age);
            }

            // /// <summary>Safely releases the slot associated with the specified identifier back to the pool.</summary>
            // // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            // public void Free(Id id)
            // {
            //     if (IsValid(id)) { UnsafeFree(id.Index); }
            // }

            /// <summary></summary>
            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            public override void UnsafeFreeOnly(int index)
            {
                base.UnsafeFreeOnly(index);
                ref var meta = ref this.UnsafeGetSlot(index).Meta;
                var age = meta.Age;
                if (++age == 0) { age = 1; }
                meta.Age = age;
            }

            /// <summary>Determines whether the specified identifier is valid within the underlying slot array.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            public new bool IsValid(Id id)
                => id.IsValid && (uint)id.Index < this.Length && this.UnsafeGetSlot(id.Index).Meta.Age == id.Age;

            /// <summary>Gets a reference to the element associated with the valid identifier.</summary>
            /// <remarks>
            /// <b>WARNING: Reference Invalidation Risk</b><br/>
            /// Do not hold the returned <c>ref T</c> in a local variable across calls to <c>Alloc()</c> on the same pool.<br/>
            /// If the pool expands (resizes) its internal array, the held reference will point to invalid memory, leading to critical bugs or data loss.<br/>
            /// <br/>
            /// <i>Note: <c>Get()</c> is highly optimized and lightweight. Always re-fetch the reference after any operation that might allocate.</i>
            /// </remarks>
            /// <example>
            /// <code>
            /// // ❌ BAD:
            /// ref var item = ref pool.Get(id);
            /// pool.Alloc(); // Expansion might invalidate 'item'!
            /// item.Value = 10;
            /// 
            /// // ⭕ GOOD:
            /// pool.Get(id).Value = 10;
            /// pool.Alloc();
            /// pool.Get(id).Value = 20;
            /// </code>
            /// </example>
            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            public ref V Get(Id id)
            {
                Dev.RuntimeAssert(IsValid(id));
                return ref UnsafeGet(id.Index);
            }

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            [Obsolete("このメソッドは廃止されました。代わりに Get(Alloc()) = value を使用してください。", true)]
            public Id Alloc(in V value)
                => throw new NotSupportedException();
#endif
        }

        /// <summary>Don't touch! Only for system.（継承しないでください）</summary>
        // 2つの型を管理するプールの基底クラス。PoolBase<T>を継承し、追加のデータ配列を管理する。
        // hot なデータを分離することでキャッシュ効率の向上を狙う。
        public abstract class PoolBase<M, HOT, COOL> : PoolBase<M, COOL>
            where M : struct, IPoolMeta
        {
            // fields
            HOT[] array;
            HOT origin;

            // properties
            protected new int ItemSize
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => base.ItemSize + Unsafe.SizeOf<HOT>();
            }

            // methods

            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            protected override void ExpandArray(int count)
            {
                base.ExpandArray(count);
                var copy = this.array == null;
                Pool.Expand(ref this.array, count);
                if (copy) { this.array[0] = this.origin; this.origin = default; }
            }

            /// <summary>Releases the slot at the raw index without validation, resetting its hot and cool data.</summary>
            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            public override void UnsafeFree(int index)
            {
                base.UnsafeFree(index);
                if (this.array == null) { this.origin = default; }
                else { this.array[index] = default; }
            }

            /// <summary>Gets a reference to the hot data associated with the specified identifier.</summary>
            /// <remarks>
            /// <b>WARNING: Reference Invalidation Risk</b><br/>
            /// Do not hold the returned <c>ref T</c> in a local variable across calls to <c>Alloc()</c> on the same pool.<br/>
            /// If the pool expands (resizes) its internal array, the held reference will point to invalid memory, leading to critical bugs or data loss.<br/>
            /// <br/>
            /// <i>Note: <c>Get()</c> is highly optimized and lightweight. Always re-fetch the reference after any operation that might allocate.</i>
            /// </remarks>
            /// <example>
            /// <code>
            /// // ❌ BAD:
            /// ref var item = ref pool.Get(id);
            /// pool.Alloc(); // Expansion might invalidate 'item'!
            /// item.Value = 10;
            /// 
            /// // ⭕ GOOD:
            /// pool.Get(id).Value = 10;
            /// pool.Alloc();
            /// pool.Get(id).Value = 20;
            /// </code>
            /// </example>
            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            public new ref HOT Get(Id id)
            {
                Dev.RuntimeAssert(IsValid(id));
                return ref UnsafeGet(id.Index);
            }

            /// <summary>Gets a direct reference to the hot data associated at the raw index without identifier validation.</summary>
            /// <remarks>
            /// <b>WARNING: Reference Invalidation Risk</b><br/>
            /// Do not hold the returned <c>ref T</c> in a local variable across calls to <c>Alloc()</c> on the same pool.<br/>
            /// If the pool expands (resizes) its internal array, the held reference will point to invalid memory, leading to critical bugs or data loss.<br/>
            /// <br/>
            /// <i>Note: <c>Get()</c> is highly optimized and lightweight. Always re-fetch the reference after any operation that might allocate.</i>
            /// </remarks>
            /// <example>
            /// <code>
            /// // ❌ BAD:
            /// ref var item = ref pool.UnsafeGet(index);
            /// pool.Alloc(); // Expansion might invalidate 'item'!
            /// item.Value = 10;
            /// 
            /// // ⭕ GOOD:
            /// pool.UnsafeGet(index).Value = 10;
            /// pool.Alloc();
            /// pool.UnsafeGet(index).Value = 20;
            /// </code>
            /// </example>
            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            public new ref HOT UnsafeGet(int index)
            {
                if (this.array == null) { return ref this.origin; }
                else { return ref this.array[index]; }
            }

            /// <summary>Gets a reference to the cool data associated with the specified identifier.</summary>
            /// <remarks>
            /// <b>WARNING: Reference Invalidation Risk</b><br/>
            /// Do not hold the returned <c>ref T</c> in a local variable across calls to <c>Alloc()</c> on the same pool.<br/>
            /// If the pool expands (resizes) its internal array, the held reference will point to invalid memory, leading to critical bugs or data loss.<br/>
            /// <br/>
            /// <i>Note: <c>Get2()</c> is highly optimized and lightweight. Always re-fetch the reference after any operation that might allocate.</i>
            /// </remarks>
            /// <example>
            /// <code>
            /// // ❌ BAD:
            /// ref var item = ref pool.Get2(id);
            /// pool.Alloc(); // Expansion might invalidate 'item'!
            /// item.Value = 10;
            /// 
            /// // ⭕ GOOD:
            /// pool.Get2(id).Value = 10;
            /// pool.Alloc();
            /// pool.Get2(id).Value = 20;
            /// </code>
            /// </example>
            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            public ref COOL Get2(Id id) => ref base.Get(id);

            /// <summary>Gets a direct reference to the cool data associated at the raw index without identifier validation.</summary>
            /// <remarks>
            /// <b>WARNING: Reference Invalidation Risk</b><br/>
            /// Do not hold the returned <c>ref T</c> in a local variable across calls to <c>Alloc()</c> on the same pool.<br/>
            /// If the pool expands (resizes) its internal array, the held reference will point to invalid memory, leading to critical bugs or data loss.<br/>
            /// <br/>
            /// <i>Note: <c>UnsafeGet2()</c> is highly optimized and lightweight. Always re-fetch the reference after any operation that might allocate.</i>
            /// </remarks>
            /// <example>
            /// <code>
            /// // ❌ BAD:
            /// ref var item = ref pool.UnsafeGet2(index);
            /// pool.Alloc(); // Expansion might invalidate 'item'!
            /// item.Value = 10;
            /// 
            /// // ⭕ GOOD:
            /// pool.UnsafeGet2(index).Value = 10;
            /// pool.Alloc();
            /// pool.UnsafeGet2(index).Value = 20;
            /// </code>
            /// </example>
            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            public ref COOL UnsafeGet2(int index) => ref base.UnsafeGet(index);

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            [Obsolete("このメソッドは廃止されました。代わりに var id = Alloc(); Get(id) = hot; Get2(id) = cool; を使用してください。", true)]
            public Id Alloc(in HOT hot, in COOL cool)
                => throw new NotSupportedException();
#endif

// ↑↑↑↑↑↑ ここまでジェネリクスによるコードブロート対象 ↑↑↑↑↑↑

        }
    }
}
