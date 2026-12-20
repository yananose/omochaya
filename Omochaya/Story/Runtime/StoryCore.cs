// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryCore.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Provides the custom async method builders and low-level execution context wiring 
//   necessary to enable zero-allocation async/await operations within the framework.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStory
{
    using System;
    using System.Runtime.CompilerServices;
    using HiddenPiece;

    // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
    // builder

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public struct StoryMethodBuilder
    {
        // fields
        Story.Task task;

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public static StoryMethodBuilder Create() => default;

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public void Start<S>(ref S s)
            where S : struct, IAsyncStateMachine
        {
            if (StoryWarmupper.IsValid) { StoryWarmupper.Shared.Setup<S>(); }
            else { this.task = StoryManager.Shared.Entry(StateMachine.Alloc(in s)); } // 遅延起動のため常にプールする
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly Story.Task Task => this.task;

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly void SetResult() => StoryManager.Shared.SetResult();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly void SetException(Exception e) => StoryManager.Shared.SetException(e);

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)] // 消してほしいので
        public readonly void AwaitOnCompleted<A, S>(ref A a, ref S s)
            where A : INotifyCompletion
            where S : IAsyncStateMachine
            => StoryDev.ValidateAwaiter<A>();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)] // 消してほしいので
        public readonly void AwaitUnsafeOnCompleted<A, S>(ref A a, ref S s)
            where A : ICriticalNotifyCompletion
            where S : IAsyncStateMachine
            => StoryDev.ValidateAwaiter<A>();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly void SetStateMachine(IAsyncStateMachine s) { }
    }

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public struct StoryMethodBuilder<R>
    {
        // fields
        Story.Task<R> task;

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public static StoryMethodBuilder<R> Create() => default;

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public void Start<S>(ref S s)
            where S : struct, IAsyncStateMachine
        {
            if (StoryWarmupper.IsValid) { StoryWarmupper.Shared.Setup<S>(); }
            else { this.task = StoryManager.Shared.Entry<R>(StateMachine.Alloc(in s)); } // 遅延起動のため常にプールする
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly Story.Task<R> Task => this.task;

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly void SetResult(R result) => StoryManager.Shared.SetResult(result);

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly void SetException(Exception e) => StoryManager.Shared.SetException(e);

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)] // 消してほしいので
        public readonly void AwaitOnCompleted<A, S>(ref A a, ref S s)
            where A : INotifyCompletion
            where S : IAsyncStateMachine
            => StoryDev.ValidateAwaiter<A>();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)] // 消してほしいので
        public readonly void AwaitUnsafeOnCompleted<A, S>(ref A a, ref S s)
            where A : ICriticalNotifyCompletion
            where S : IAsyncStateMachine
            => StoryDev.ValidateAwaiter<A>();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly void SetStateMachine(IAsyncStateMachine s) { }
    }

    // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
    // ステートマシン
    // UnsafePool相当。コードブロートを軽減するための独自定義。

    readonly struct StateMachine
    {
        // inner classes
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
        internal
#endif
        interface INode
        {
            void UnsafeFree(int index);
            void MoveNext(int index);
            void Warmup(int count);
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            string Name { get; }
#endif
        }

        // fields
        readonly INode node;
        readonly int index;

        // constructors
        [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
        StateMachine(INode node, int index)
        {
            this.node = node;
            this.index = index;
        }

        // methods

        [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
        internal void Warmup(int count) => this.node.Warmup(count);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
        internal void Free() => this.node.UnsafeFree(this.index);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] // サイズが小さい
        internal void MoveNext() => this.node.MoveNext(this.index);
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
        internal string Name => this.node?.Name;
#endif

// ↓↓↓↓↓↓ ここからステートマシンのジェネリクスによるコードブロート対象 ↓↓↓↓↓↓

        // creators

        // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
        internal static StateMachine Alloc<S>(in S value) where S : struct, IAsyncStateMachine
        {
            if (RuntimeHelpers.IsReferenceOrContainsReferences<S>())
            {
                var mono = Stock<S>.Shared.Rent();
                mono.Set(value);
                return new(mono, -1);
            }
            else
            {
                var pool = Pool<S>.Shared;
                return new(pool, pool.Alloc(value));
            }
        }

        sealed class MonoNode<S> : Piece.IStockable<MonoNode<S>>, INode
            where S : struct, IAsyncStateMachine
        {
            // fields
            S origin;

            // properties
            MonoNode<S> Piece.IStockable<MonoNode<S>>.Next { get; set; }

            // constructors
            public MonoNode() {}

            // methods
            public void Set(in S origin) => this.origin = origin;
            public void UnsafeFree(int _)
            {
                this.origin = default; // 参照を含む構造体なのでクリアが必要
                Stock<S>.Shared.Return(this);
            }
            void INode.MoveNext(int _) => this.origin.MoveNext();
            void INode.Warmup(int _) { }

            // for debug
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            string INode.Name => Dev.Type<S>.Name;
            [UnityEngine.Scripting.Preserve] public static int GetOriginSize() => Unsafe.SizeOf<S>();
#endif
        }

        static class Stock<S>
            where S : struct, IAsyncStateMachine
        {
#if UNITY_EDITOR || (OMOCHAYA_DEBUG && !OMOCHAYA_NO_DEBUG)
// #if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static Stock()
            {
                Init();
#if UNITY_EDITOR
                Piece.DomainReloadResetter.Register(Init);
#endif
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                StoryDev.GenericDepthValidator.Validate<Piece.StockBase<MonoNode<S>>, S>();
#endif
            }
            static void Init() => core = new();
            internal static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            internal static readonly Core Shared = new();
#endif

            internal sealed class Core : Piece.StockBase<MonoNode<S>>
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                protected override MonoNode<S> Create() => new();

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => StoryDev.StateMachineStock<S>.Name;
                public override int TotalBytes => (Dev.Type<S>.Size + Unsafe.SizeOf<MonoNode<S>>()/* Nextのサイズ */) * Capacity;
#endif
            }
        }

        public // StoryWarmupper のため
        static class Pool<S>
            where S : struct, IAsyncStateMachine
        {
#if UNITY_EDITOR || (OMOCHAYA_DEBUG && !OMOCHAYA_NO_DEBUG)
// #if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static Core core;
            static Pool()
            {
                Init();
#if UNITY_EDITOR
                Piece.DomainReloadResetter.Register(Init);
#endif
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                StoryDev.GenericDepthValidator.Validate<S[], S>();
#endif
            }
            static void Init() => core = new();
            internal static Core Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            internal static readonly Core Shared = new();
#endif

            internal sealed class Core : Piece.PoolCore, INode
            {
                // fields
                S[] array;
                S origin;

                // properties

                // constructors
                // Pool() {}

                // methods

                // [MethodImpl(MethodImplOptions.AggressiveInlining)] // 仮想メソッド
                protected override int InitCount => 16;

                // [MethodImpl(MethodImplOptions.AggressiveInlining)] // 仮想メソッド
                protected override void ExpandArray(int count)
                {
                    var copy = this.array == null;
                    Piece.Pool.Expand(ref this.array, count);
                    if (copy) { this.array[0] = this.origin; }
                }

                [MethodImpl(MethodImplOptions.AggressiveInlining)] // StateMachine.Alloc からしか呼ばれないので
                internal int Alloc(in S value)
                {
                    var index = Alloc();
                    if (this.array == null) { Dev.Assert(index == 0); this.origin = value; }
                    else { this.array[index] = value; }
                    return index;
                }

                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
                public void UnsafeFree(int index)
                {
                    UnsafeFreeOnly(index);
                    // 純粋な構造体の配列なので = default は不要。
                }

                // [MethodImpl(MethodImplOptions.AggressiveInlining)] // 仮想メソッド
                void INode.MoveNext(int index)
                {
                    var array = this.array;
                    if (array == null) { this.origin.MoveNext(); }
                    else { array[index].MoveNext(); }
                    if (this.array == array) { return; }
                    // 配列拡張時に新しい配列へ情報を反映

                    if (array == null)
                    {
                        this.array[index] = this.origin;
                        return;
                    }

                    this.array[index] = array[index];
                }

                void INode.Warmup(int count)
                {
                    if (this.Length < count) { Expand(count); } // 再拡張も許可しておく（問題が起きないか注意！）
                }

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                string INode.Name => Dev.Type<S>.Name;
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => StoryDev.StateMachinePool<S>.Name;
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override int TotalBytes => (base.ItemSize + Unsafe.SizeOf<S>()) * Length;
#endif

            }
        }

// ↑↑↑↑↑↑ ここまでステートマシンのジェネリクスによるコードブロート対象 ↑↑↑↑↑↑

    }

    // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
    // awaiter

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public readonly struct Awaiter : INotifyCompletion
    {
        readonly Story.Task task;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Awaiter(Story.Task task) =>  this.task = task;

        // for INotifyCompletion

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsCompleted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => !StoryManager.Shared.IsNotCompleted(this.task);
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetResult() => StoryManager.Shared.GetResult();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void INotifyCompletion.OnCompleted(Action continuation) { }
    }

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public readonly struct Awaiter<R> : INotifyCompletion
    {
        readonly Story.Task task;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Awaiter(Story.Task task) =>  this.task = task;

        // for INotifyCompletion

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsCompleted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => !StoryManager.Shared.IsNotCompleted(this.task);
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public R GetResult() => StoryManager.Shared.GetResult<R>();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void INotifyCompletion.OnCompleted(Action continuation) { }
    }

    // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
    // Warmup

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public readonly struct AwaitWarmup : INotifyCompletion
    {
        readonly int count;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal AwaitWarmup(int count) { this.count = count; }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsCompleted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                Dev.Assert(StoryManager.Shared.IsRunningValid);
                return true;
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetResult()
        {
            StoryManager.Shared.GetRunningInfo().Warmup(this.count);
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void INotifyCompletion.OnCompleted(Action continuation) { }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AwaitWarmup GetAwaiter() => this;
    }

    // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
    // yield (and other...)

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public readonly struct AwaitYield : INotifyCompletion
    {
        readonly int bandNo;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal AwaitYield(int bandNo) { this.bandNo = bandNo; }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsCompleted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                Dev.Assert(StoryManager.Shared.IsRunningValid);
                StoryManager.Shared.LastAwaitBandNo = this.bandNo;
                return false;
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetResult() => StoryManager.Shared.GetResult();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void INotifyCompletion.OnCompleted(Action continuation) { }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AwaitYield GetAwaiter() => this;
    }

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public readonly struct AwaitCancel : INotifyCompletion
    {
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsCompleted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                Dev.Assert(StoryManager.Shared.IsRunningValid);
                return StoryManager.Shared.CancelByAwait();
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetResult() => StoryManager.Shared.GetResult();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void INotifyCompletion.OnCompleted(Action continuation) { }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AwaitCancel GetAwaiter() => this;
    }

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public readonly struct AwaitBreak : INotifyCompletion
    {
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsCompleted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                Dev.Assert(StoryManager.Shared.IsRunningValid);
                return StoryManager.Shared.BreakByAwait();
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetResult() => StoryManager.Shared.GetResult();

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void INotifyCompletion.OnCompleted(Action continuation) { }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AwaitBreak GetAwaiter() => this;
    }

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public readonly struct AwaitVoid : INotifyCompletion
    {
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsCompleted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                Dev.Assert(StoryManager.Shared.IsRunningValid);
                return true;
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetResult() { }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void INotifyCompletion.OnCompleted(Action continuation) { }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AwaitVoid GetAwaiter() => this;
    }

    // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
    // enumerator

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public readonly struct StoryEnumerator : IDisposable
    {
        readonly Story.Task task;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal StoryEnumerator(Story.Task task)
        {
            this.task = task;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public object Current
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => null;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool MoveNext() => StoryManager.Shared.MoveNext(this.task);

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => this.task.Stop();
    }

/*

[CompilerGenerated]
private sealed class <<Main>$>d__0 : IAsyncStateMachine
{
	public int <>1__state;

	public AsyncTaskMethodBuilder <>t__builder;

	public string[] args;

	private TaskAwaiter <>u__1;

	private void MoveNext()
	{
		int num = <>1__state;
		try
		{
			TaskAwaiter awaiter;
			if (num != 0)
			{
				awaiter = Task.Delay(100).GetAwaiter();
				if (!awaiter.IsCompleted)
				{
					num = (<>1__state = 0);
					<>u__1 = awaiter;
					<<Main>$>d__0 stateMachine = this;
					<>t__builder.AwaitUnsafeOnCompleted(ref awaiter, ref stateMachine);
					return;
				}
			}
			else
			{
				awaiter = <>u__1;
				<>u__1 = default(TaskAwaiter);
				num = (<>1__state = -1);
			}
			var ret = awaiter.GetResult();
			Console.WriteLine("waited:" + ret);
		}
		catch (Exception exception)
		{
			<>1__state = -2;
			<>t__builder.SetException(exception);
			return;
		}
		<>1__state = -2;
		<>t__builder.SetResult();
	}

	void IAsyncStateMachine.MoveNext()
	{
		//ILSpy generated this explicit interface implementation from .override directive in MoveNext
		this.MoveNext();
	}

	[DebuggerHidden]
	private void SetStateMachine(IAsyncStateMachine stateMachine)
	{
	}

	void IAsyncStateMachine.SetStateMachine(IAsyncStateMachine stateMachine)
	{
		//ILSpy generated this explicit interface implementation from .override directive in SetStateMachine
		this.SetStateMachine(stateMachine);
	}
}

*/
}
