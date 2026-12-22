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
    using HiddenPiece;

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
                    Dev.LogWarning(Messages.Warnings.ArrayExpanded, array.Length, count, Dev.FormatMemorySize((long)Unsafe.SizeOf<T>() * count), typeof(T));
                    System.Array.Resize(ref array, count);
                }
            }
        }

        /// <summary>A high-speed, single-type instance pool indexed directly without generation validation.</summary>
        // 構造体配列によるプールの実装。index管理のためABA問題は使用する側で解決すること。
        public static class UnsafePool<T>
        {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static UnsafePool()
            {
                Init();
                DomainReloadResetter.Register(Init);
            }
            static void Init() => core = new();

            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static readonly Core Shared = new();
#endif

            /// <summary>The underlying core implementation of the unsafe single-type pool.</summary>
            public sealed class Core : UnsafePoolBase<UnsafePoolMeta, T>
            {
                internal Core() {} // 外部では new させない

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => PieceDev.UnsafePool<T>.Name;
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int TotalBytes => ItemSize * Length;
#endif
            }
        }

        // 構造体配列によるプールの実装。ID管理のためABA問題は起きない。
        /// <summary>A generation-aware, single-type instance pool managed through static shared access.</summary>
        public static class Pool<T>
        {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static Pool()
            {
                Init();
                DomainReloadResetter.Register(Init);
            }
            static void Init() => core = new();

            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            /// <summary>The globally shared singleton instance of this single-type pool.</summary>
            public static readonly Core Shared = new();
#endif
            /// <summary>The underlying core implementation of the generation-aware single-type pool.</summary>
            public sealed class Core : PoolBase<PoolMeta, T>
            {
                internal Core() {} // 外部では new させない

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => PieceDev.Pool<T>.Name;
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
                DomainReloadResetter.Register(Init);
            }
            static void Init() => core = new();

            /// <summary>The globally shared singleton instance of this split hot/cool data pool.</summary>
            public static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            /// <summary>The globally shared singleton instance of this split hot/cool data pool.</summary>
            public static readonly Core Shared = new();
#endif
            /// <summary>The underlying core implementation of the split hot/cool data pool.</summary>
            public sealed class Core : PoolBase<PoolMeta, HOT, COOL>
            {
                internal Core() {} // 外部では new させない

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => PieceDev.Pool<HOT, COOL>.Name;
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
        public static Id UnsafeReborn<M, V>(this PoolBase<M, V> self, int index)
            where M : struct, IPoolMeta
        {
            ref var meta = ref self.UnsafeGetMeta(index);
            var age = meta.Age;
            Dev.Assert(0 < age);
            if (unchecked(++age) <= 0) { age = 1; }
            meta.Age = age;
            return new(index, age);
        }

        /// <summary>Advances the generation age of the metadata associated with the specified identifier.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Id Reborn<M, V>(this PoolBase<M, V> self, Id id)
            where M : struct, IPoolMeta
        {
            if (!self.IsValid(id)) { return default; }
            ref var meta = ref self.UnsafeGetMeta(id.Index);
            var age = meta.Age;
            if (unchecked(++age) <= 0) { age = 1; }
            meta.Age = age;
            return new(id.Index, age);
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
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            : IPieceMonitorForDebug
#endif
        {
            // fields
            int[] nextFree;
            int count = 1;
            int freeHead;

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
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
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            protected PoolCore() => PieceDev.PieceMonitorRegister(this);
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
                    Dev.LogWarning(Messages.Warnings.ExpandOnly, oldCount, newCount);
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

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                this.useCount++;
                this.worstCount = Mathf.Max(this.worstCount, this.useCount);
#endif

                return index;
            }

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            protected void UnsafeFreeOnly(int index)
            {
                if (this.nextFree == null) { Dev.Assert(index == 0); }
                else { this.nextFree[index] = this.freeHead; }
                this.freeHead = index;

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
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
            public virtual void UnsafeFree(int index) => UnsafeFreeInternal(index);

            internal virtual void UnsafeFreeInternal(int index)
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
                Dev.Assert(meta.Age <= 0);
                var age = unchecked(1 - meta.Age);
                if (age <= 0) { age = 1; }
                meta.Age = age;
                return new(index, age);
            }

            /// <summary>Safely releases the slot associated with the specified identifier back to the pool.</summary>
            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            public void Free(Id id)
            {
                if (IsValid(id)) { UnsafeFreeInternal(id.Index); }
            }

            /// <summary>Releases the slot at the raw index back to the pool without identifier validation.</summary>
            public override void UnsafeFree(int index)
            {
                Dev.Assert(0 < UnsafeGetSlot(index).Meta.Age);
                UnsafeFreeInternal(index);
            }

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            internal override void UnsafeFreeInternal(int index)
            {
                ref var slot = ref this.UnsafeGetSlot(index);
                slot.Meta.Age = -slot.Meta.Age;
                slot.Value = default;
                UnsafeFreeOnly(index);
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
                return ref UnsafeGetInternal(id.Index);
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
            public new ref V UnsafeGet(int index)
            {
                Dev.Assert(0 < UnsafeGetSlot(index).Meta.Age);
                return ref UnsafeGetInternal(index);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            internal ref V UnsafeGetInternal(int index)
                => ref base.UnsafeGet(index);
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

            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            internal override void UnsafeFreeInternal(int index)
            {
                base.UnsafeFreeInternal(index);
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
                return ref UnsafeGetInternal(id.Index);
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
                Dev.Assert(0 < UnsafeGetSlot(index).Meta.Age);
                return ref UnsafeGetInternal(index);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            internal new ref HOT UnsafeGetInternal(int index)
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

            [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
            internal ref COOL UnsafeGet2Internal(int index)
                => ref base.UnsafeGetInternal(index);

// ↑↑↑↑↑↑ ここまでジェネリクスによるコードブロート対象 ↑↑↑↑↑↑

        }
    }
}
