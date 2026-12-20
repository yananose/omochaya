// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryCompStock.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Provides asynchronous prefab pooling and automatic background replenishment using
//   Unity's GameObject.InstantiateAsync and generation-aware component liveness tracking.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace Omochaya
{
    using System;
    using System.Runtime.CompilerServices;
    using UnityEngine;
    using HiddenPiece;
    using HiddenStory;

    public static partial class Story
    {
        /// <summary>Defines a pooled component that caches references to its <see cref="UnityEngine.GameObject"/> and <see cref="UnityEngine.Transform"/>.</summary>
        public interface ICompStockable : Piece.IExistable
        {
            /// <summary>Gets or sets the cached <see cref="UnityEngine.GameObject"/> reference for this component.</summary>
            GameObject GameObject { get; set; }

            /// <summary>Gets or sets the cached <see cref="UnityEngine.Transform"/> reference for this component.</summary>
            Transform Transform { get; set; }
        }

        /// <summary>Defines a component type capable of being asynchronously stocked and recycled by <see cref="CompStock"/>.</summary>
        public interface ICompStockable<T> : Piece.IStockable<T>, ICompStockable, IOwner where T : class {}

        /// <summary>Manages asynchronous prefab instantiation and intrusive pooling for <see cref="ICompStockable{T}"/> components.</summary>
        public static class CompStock
        {
            // statics
            static Transform Root;
#if UNITY_EDITOR
            static CompStock()
            {
                Piece.DomainReloadResetter.Register(static () => Root = null);
            }
#endif

            // methods

            /// <summary>Sets the inactive root <see cref="Transform"/> used to hold newly instantiated prefab instances.</summary>
            public static void Prepare(Transform root)
            {
                CompStock.Root = root;
                Dev.Assert(root != null && !root.gameObject.activeSelf);
            }

            /// <summary>Initializes the stock for component type <typeparamref name="T"/> with a target prefab and starts background replenishment.</summary>
            public static void Init<T>(Component owner, GameObject prefab, int stock = 3) // PieceMonitor上では need は Capacity に反映されないので注意。
                where T : Component, ICompStockable<T>
                => Impl<T>.Shared.InitInternal(owner, prefab, stock);

            /// <summary>Restarts the background replenishment task for component type <typeparamref name="T"/> under a new owner.</summary>
            public static void Restore<T>(Component owner)
                where T : Component, ICompStockable<T>
                => Impl<T>.Shared.RestoreInternal(owner);

            /// <summary>Stops the background replenishment task for component type <typeparamref name="T"/> without destroying stocked instances.</summary>
            public static void Stop<T>()
                where T : Component, ICompStockable<T>
                => Impl<T>.Shared.StopInternal();

            /// <summary>Stops replenishment, destroys all stocked instances, and resets the configuration for component type <typeparamref name="T"/>.</summary>
            public static void Clear<T>()
                where T : Component, ICompStockable<T>
                => Impl<T>.Shared.ClearInternal();

            /// <summary>Rents an active instance of <typeparamref name="T"/> from the stock, instantiating synchronously if the stock is empty.</summary>
            public static T Rent<T>(Transform parent = null)
                where T : Component, ICompStockable<T>
                => Impl<T>.Shared.RentInternal(parent);

            /// <summary>Attempts to rent an active instance of <typeparamref name="T"/> from the stock without synchronous fallback instantiation.</summary>
            public static bool TryRent<T>(out T item, Transform parent = null)
                where T : Component, ICompStockable<T>
                => Impl<T>.Shared.TryRentInternal(out item, parent);

            /// <summary>Deactivates and returns an instance of <typeparamref name="T"/> back to the stock for reuse.</summary>
            public static void Return<T>(T item)
                where T : Component, ICompStockable<T>
                => Impl<T>.Shared.ReturnInternal(item);

            class Impl<T> : Piece.StockBase<T>
                where T : Component, ICompStockable<T>
            {
#if UNITY_EDITOR // 呼ばなくても Shared が参照されてモニタへ登録されてしまうため（IL2CPPビルド時は参照されない）
                static Impl<T> impl;
                static Impl()
                {
                    Init();
                    Piece.DomainReloadResetter.Register(Init);
                }
                static void Init() => impl = new();
                internal static Impl<T> Shared { [MethodImpl(MethodImplOptions.NoInlining)] get => impl; }
#else
                internal static readonly Impl<T> Shared = new();
#endif

                // fields
                GameObject prefab;
                Task task;

                // for stock hidden
                public int Need { get; set; }
                bool IsValid(T item) => item != null; // 偽装nullチェック
                void Destroy(T item) => GameObject.Destroy(item.GameObject);
                protected override T Create()
                {
                    Dev.LogWarning(HiddenStory.Messages.Warnings.CompStockInstantiateAsyncDelayed, this.prefab.name, typeof(T));
                    var gameObject = GameObject.Instantiate(this.prefab, CompStock.Root);
                    var item = PrepareItem(gameObject);
                    return item;
                }
                T PrepareItem(GameObject gameObject)
                {
                    if (!gameObject.TryGetComponent<T>(out var comp))
                    {
                        Dev.LogWarning(HiddenStory.Messages.Warnings.CompStockComponentAdded, this.prefab.name, typeof(T));
                        comp = gameObject.AddComponent<T>();
                    }
                    comp.GameObject = gameObject;
                    comp.Transform = gameObject.transform;
                    return comp;
                }

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                /// <summary>Don't touch! Only for system.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public override string PieceName => StoryDev.CompStock<T>.Name;
#endif

                // methods
                internal void InitInternal(Component owner, GameObject prefab, int need = 3)
                {
                    Dev.Assert(CompStock.Root != null, HiddenStory.Messages.Exceptions.CompStockNotPrepared);
                    Dev.Assert(this.prefab == null); // 二重初期化は不許可
                    Need = need;
                    this.prefab = prefab;
                    RestoreInternal(owner);
                }

                internal void StopInternal()
                {
                    this.task.Stop();
                    this.task = default;
                }

                internal void RestoreInternal(Component owner)
                {
                    Dev.Assert(this.prefab != null, HiddenStory.Messages.Exceptions.CompStockNotInitialized);
                    this.task.Start(owner, SupplyTask());
                }
                async Task SupplyTask()
                {
                    while (true)
                    {
                        TaskCancelMode = CancelMode.Drop; // タスクがキャンセルされても何もしない
                        while (Need <= 0) { await Yield; }

                        TaskCancelMode = CancelMode.DontThrow; // タスクがキャンセルされたら IsCanceled で１回だけ再呼び出し
                        var handler = GameObject.InstantiateAsync(this.prefab, Need, CompStock.Root);
                        while (!handler.isDone)
                        {
                            await Yield;
                            if (IsCanceled)
                            {
                                if (!handler.isDone)
                                {
                                    Dev.LogWarning(HiddenStory.Messages.Warnings.CompStockCanceledDuringInstantiate, typeof(T));
                                    handler.Cancel();
                                }
                                else if (handler.Result != null && 0 < handler.Result.Length)
                                {
                                    Dev.LogWarning(HiddenStory.Messages.Warnings.CompStockDestroyedOnCompletion, typeof(T));
                                    var result = handler.Result;
                                    for (var i=0; i<result.Length; ++i) { GameObject.Destroy(result[i]); }
                                }
                                return;
                            }
                        }
                        {
                            var result = handler.Result;
                            if (result == null || result.Length == 0)
                            {
                                await Yield;
                                continue;
                            }
                            for (var i=0; i<result.Length; ++i)
                            {
                                var gameObject = result[i];
                                var comp = PrepareItem(gameObject);
                                Supply(comp);
                            }
                        }
                    }
                }

                internal new void ClearInternal()
                {
                    this.prefab = null;
                    this.task.Stop();
                    this.task = default;
                    Need = 0;
                    while (TryPop(out T item))
                    {
                        // 無効でないなら解体
                        if (IsValid(item)) { Destroy(item); }
                    }
                    base.ClearInternal();
                }

                internal bool TryRentInternal(out T item, Transform parent)
                {
                    while (true)
                    {
                        if (!TryPop(out item)) { return false; }
                        Need++;
                        if (IsValid(item)) { break; }
                        Dev.LogWarning(HiddenStory.Messages.Warnings.CompStockInvalidStockItem, typeof(Impl<T>), item);
                    }

                    OnRentCore(item, parent);
                    return true;
                }
                internal T RentInternal(Transform parent)
                {
                    if (TryRentInternal(out var item, parent)) { return item; }

                    item = Create();
                    // item.GameObject.SetActive(false); // パフォーマンス重視でオフにしない
                    OnRentCore(item, parent);
                    return item;
                }
                void OnRentCore(T item, Transform parent)
                {
                    base.OnRentCore(item);
                    if (item.Age == 0) { item.Age = 1; }
                    item.IsDestroyed = false; // ↓ で OnEnable するのでこの位置なら OnEnable 内でも task.Start(item) できる
                    if (parent != item.Transform.parent) { item.Transform.SetParent(parent, false); }
                    item.GameObject.SetActive(true); // ここで OnEnable を発火させたいならパフォーマンスを犠牲にしてでも他2箇所で SetActive(false) しておくこと。
                }
                internal new void ReturnInternal(T item)
                {
                    item.GameObject.SetActive(false);
                    base.ReturnInternal(item);
                    Need--;
                }
                void Supply(T item)
                {
                    // item.GameObject.SetActive(false); // パフォーマンス重視でオフにしない
                    ReturnCore(item); // Age 更新を通す（リストにつながっているものは0以外が入るように統一しておく。0のままにしておけば未使用の判定も出来るけど...）
                    Need--;
                }

                protected override void ReturnCore(T item)
                {
                    if (++item.Age == 0) { item.Age = 1; }
                    item.IsDestroyed = true;
                    base.ReturnCore(item);
                }
            }
        }

        /// <summary>Represents a lightweight, generation-aware handle for checking whether a pooled object is still alive and unrecycled.</summary>
        public readonly struct Existence : IEquatable<Existence>
        {
            // fields
            readonly Piece.IExistable existable;
            readonly int age;

            // properties

            /// <summary>Gets a value indicating whether this handle has no target assigned.</summary>
            public bool IsEmpty => this.existable == null;

            /// <summary>Gets a value indicating whether the target object is still valid and matches its original generation age.</summary>
            public bool IsAlive => this.existable != null && this.existable.Age == this.age;

            // constructors

            /// <summary>Initializes a new <see cref="Existence"/> handle capturing the current generation age of <paramref name="existable"/>.</summary>
            public Existence(Piece.IExistable existable)
            {
                this.existable = existable;
                this.age = existable?.Age ?? 0; // nullでの生成も許容
            }

            // methods

            /// <summary>Returns the target cast to <typeparamref name="T"/> if it is still alive; otherwise returns <c>null</c>.</summary>
            public T Get<T>() where T : class, Piece.IExistable => IsAlive ? this.existable as T : default;

            /// <summary>Attempts to retrieve the target cast to <typeparamref name="T"/> if it is still alive.</summary>
            public bool TryGet<T>(out T item) where T : class, Piece.IExistable
            {
                item = Get<T>();
                return item != null;
            }

            // for IEquatable

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public bool Equals(Existence other) => this.existable == other.existable && this.age == other.age;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override bool Equals(object obj) => obj is Existence other && Equals(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override int GetHashCode() => HashCode.Combine(this.existable, this.age);
        }
    }
}
