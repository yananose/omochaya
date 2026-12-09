// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PieceStock.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Provides intrusive linked-list object stocks and lifecycle interfaces for zero-overhead
//   class instance recycling without auxiliary arrays.
// </summary>
// --------------------------------------------------------------------------------------------------------------------
namespace Omochaya
{
    using System.Runtime.CompilerServices;
    using UnityEngine;
    using HiddenPiece;

    public static partial class Piece
    {
        /// <summary>Defines a reset callback invoked automatically when an object is returned to a stock or pool.</summary>
        public interface IResettable { void Reset(); }

        /// <summary>Defines an object tracked by a generation age counter for liveness validation.</summary>
        public interface IExistable { int Age { get; set; } }

        /// <summary>Defines an intrusive linked-list node capable of being pooled by <see cref="Stock{T}"/>.</summary>
        public interface IStockable<T> where T : class { T Next { get; set; } }

        /// <summary>Defines a stockable object compatible with <see cref="UnsafeHandle{T}"/> without generation tracking.</summary>
        public interface IUnsafeHandleable<T> : IStockable<T>, IUnsafeNode where T : class { }

        /// <summary>Defines a stockable object compatible with <see cref="Handle{T}"/> with full generation tracking.</summary>
        public interface IHandleable<T> : IUnsafeHandleable<T>, INode, IExistable where T : class { }

        /// <summary>Returns the stockable instance directly back to its shared <see cref="Stock{T}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void UnsafeFree<T>(this T self) // T は厳密であること！
            where T : class, IStockable<T>, new()
            => Stock<T>.Return(self);

        /// <summary>Provides static shared access to an intrusive linked-list stock for class type <typeparamref name="T"/>.</summary>
        public static class Stock<T>
            where T : class, new()
        {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            static StockBase<T> core;
            static Stock()
            {
                Init();
                DomainReloadResetter.Register(Init);
            }
            static void Init() => core = CreateCore();
            internal static StockBase<T> Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => core; }
#else
            internal static readonly StockBase<T> Shared = CreateCore();
#endif
            static StockBase<T> CreateCore()
            {
                if (typeof(IHandleable<T>).IsAssignableFrom(typeof(T))) { return new HandleableStock(); }
                if (StockBase<T>.IsStockable) { return new SimpleStock(); }
                return null;
            }

            /// <summary>Rents an instance of <typeparamref name="T"/> from the shared stock, creating a new one if empty.</summary>
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            [MethodImpl(MethodImplOptions.NoInlining)]
#else
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
#endif
            public static T Rent()
            {
                Dev.Assert(Shared != null, string.Format(Messages.Exceptions.NotStockable, typeof(T)));
                return Shared.Rent();
            }

            /// <summary>Rents an instance of <typeparamref name="T"/> from the shared stock and outputs its current generation age.</summary>
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            [MethodImpl(MethodImplOptions.NoInlining)]
#else
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
#endif
            public static T Rent(out int age)
            {
                Dev.Assert(Shared != null, string.Format(Messages.Exceptions.NotStockable, typeof(T)));
                return Shared.Rent(out age);
            }

            /// <summary>Returns an instance of <typeparamref name="T"/> back to the shared stock for reuse.</summary>
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            [MethodImpl(MethodImplOptions.NoInlining)]
#else
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
#endif
            public static void Return(T item)
            {
                Dev.Assert(Shared != null, string.Format(Messages.Exceptions.NotStockable, typeof(T)));
                Shared.Return(item);
            }

            /// <summary>Clears all currently stocked instances from the shared stock.</summary>
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
            [MethodImpl(MethodImplOptions.NoInlining)]
#else
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
#endif
            public static void Clear()
            {
                Dev.Assert(Shared != null, string.Format(Messages.Exceptions.NotStockable, typeof(T)));
                Shared.Clear();
            }

            sealed class SimpleStock : StockBase<T>
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                protected override T Create() => new();
            }

            sealed class HandleableStock : StockBase<T>
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                protected override T Create() => new();

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public override T Rent(out int age)
                {
                    var item = RentInternal();
                    // Dev.Assert(typeof(IHandleable<T>).IsAssignableFrom(typeof(T))); // 明らかなのでチェックしない
                    var real = Unsafe.As<IHandleable<T>>(item);
                    age = real.Age;
                    return item;
                }

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                protected override void OnRentCore(T item)
                {
                    // Dev.Assert(typeof(IHandleable<T>).IsAssignableFrom(typeof(T))); // 明らかなのでチェックしない
                    base.OnRentCore(item);
                    var real = Unsafe.As<IHandleable<T>>(item);
                    if (real.Age == 0) { real.Age = 1; }
                }

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                protected override void ReturnCore(T item)
                {
                    // Dev.Assert(typeof(IHandleable<T>).IsAssignableFrom(typeof(T))); // 明らかなのでチェックしない
                    var real = Unsafe.As<IHandleable<T>>(item);
                    if (++real.Age == 0) { real.Age = 1; }
                    base.ReturnCore(item);
                }
            }
        }

        /// <summary>Provides a base implementation for intrusive linked-list object stocks.</summary>
        public abstract class StockBase<T>
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            : IPieceMonitorForDebug
#endif
            where T : class
        {
            static readonly bool IsResettable = typeof(IResettable).IsAssignableFrom(typeof(T));
            public static readonly bool IsStockable = typeof(IStockable<T>).IsAssignableFrom(typeof(T));

            // fields
            T node;

            // construcors
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            public StockBase() => PieceDev.PieceMonitorRegister(this);
#endif

            // methods

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public virtual T Rent() => RentInternal();

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public virtual T Rent(out int age)
            {
                age = default;
                return RentInternal();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public virtual void Return(T item) => ReturnInternal(item);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public virtual void Clear() => ClearInternal();

            protected bool TryPop(out T item)
            {
                if (this.node == null)
                {
                    item = default;
                    return false;
                }
                Dev.Assert(IsStockable);
                var node = Unsafe.As<IStockable<T>>(this.node);
                var next = node.Next;
                node.Next = default;
                item = this.node;
                this.node = next;
                return true;
            }
            protected void Push(T item)
            {
                Dev.Assert(IsStockable);
                var node = Unsafe.As<IStockable<T>>(item);
                Dev.Assert(node.Next == null && this.node != node, Messages.Exceptions.DoubleReturn);
                node.Next = this.node;
                this.node = item;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            protected void ClearInternal() => this.node = null;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            protected T RentInternal()
            {
                if (!TryPop(out var item)) { item = Create(); }
                OnRentCore(item);
                return item;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            protected virtual void OnRentCore(T item)
            {
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                OnRentForDebug();
#endif
            }

            protected abstract T Create();

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            protected void ReturnInternal(T item)
            {
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                OnReturnForDebug();
#endif
                if (IsResettable) { Unsafe.As<IResettable>(item).Reset(); }
                ReturnCore(item);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            protected virtual void ReturnCore(T item)
                => Push(item);

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            // fields
            int useCount;
            int worstCount;

            // methods
            protected void OnRentForDebug() => this.worstCount = Mathf.Max(this.worstCount, ++this.useCount);
            protected void OnReturnForDebug() => this.useCount--;

            protected int Capacity => this.worstCount;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            int IPieceMonitorForDebug.ActiveCount => this.useCount;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            int IPieceMonitorForDebug.WorstCount => this.worstCount;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            int IPieceMonitorForDebug.CapacityCount => Capacity;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public virtual string PieceName => PieceDev.Stock<T>.Name;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public virtual int TotalBytes => Dev.Type<T>.Size * Capacity;
#endif
        }
    }
}
