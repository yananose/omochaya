// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryTask.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Defines the core asynchronous task abstractions, handles, and custom awaiters 
//   for the Omochaya Story framework.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.story.Editor")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.story.Tests")]

namespace Omochaya
{
    using System;
    using System.Runtime.CompilerServices;
    using UnityEngine;
    using HiddenStory;

    /*

    【目的・特徴】
    ・コルーチン(IEnumerator)から非同期タスク(async)への置き換え。
    ・遅延起動。
    ・手動での MoveNext や foreach での実行が可能。

    【前提】
    ・Story.Update() を毎フレーム実行すること。
    ・自動タスクは毎フレーム TaskManager.Update でステートマシンが MoveNext される。順番は後で登録された（自動タスクになった）ものほど先に実行される。
    ・手動タスクは任意のタイミングで MoveNext や foreach 等で実行する。
    ・タスクAがタスクBをawaitするとタスクAの代わりにタスクBが実行されるようになる。タスクBが終了するとタスクAが実行されるようになる。

    【動作イメージ】（追加）
    ・タスクは複数の配列（ManualBand と複数の AutoBand）で管理される。
    ・生成されたタスクは ManualBand に入る。
    ・タスクをStartすると AutoBand に移動する。
    ・タスク内で他のタスクを await すると、Band内の位置を await したタスクに譲り、自身は await したタスクにリンクでつながる
    ・AutoBand に配置されたタスクは毎フレーム MoveNext され、終了するとリンクにつながったタスクに位置を譲る。（譲られたタスクはすぐに MoveNext する）
    ・ManualBand のタスクは手動で MoveNext できる。
    ・ManualBand のタスクはどのタスクに MoveNext されたかを持っている。誰からもされてない場合は自身を生成したタスクを持つ。明示的に設定（By）することもできる。
    ・ManualBand のタスクは自身を MoveNext（あるいは生成 or By）したタスクが終了していれば終了する。（毎フレームポーリング）
    ・AutoBand のタスクはオーナーとしてコンポーネントを持っており、オーナーが破棄されていたら終了する。（自身の MoveNext を処理する前）
    ・ManualBand のタスクもオーナーが設定されていれば、毎フレームとMoveNext前にオーナーを確認し破棄されていれば終了する。
    ・オーナーはタスクの Start 時あるいは任意のタイミングで設定（At）できる。ただし、一度オーナーが設定されたタスクに対して再設定することはできない。
    ・オーナーを設定しようとしたタスクが他のタスクを await していた場合、そのタスクにオーナーが設定されていなければ同じオーナーを設定する。
    ・タスク外で生成されたタスクはそのままだと次のフレームに削除される。他の状況も含め削除されて都合が悪い場合は Keep すること。
    ・Keep した場合はタスクの破棄に責任を持つこと（Start、Await、MoveNext、Stop、By、At、タスクを最後まで実行する、のいずれかが必要）。

    【注意点】
    ・メインスレッド限定。
    ・他の非同期タスクで await Story.Task することはできない。
    ・Story.Task で他の非同期タスクを await することはできない。await できるのは Story.Task, Story.Yield系、Story.Cancel、Story.Break、Story.WarmupByAwait、Story.Void のみ。
    ・await されたタスク及び Start したタスクを await することはできない。 待つ場合は while (task.IsValid) { await Story.Yield; } すること。なお、結果を受け取ることはできない。
    ・await が終了したタスクから結果を受け取ることはできない。
    ・高速化のため、可能であれば owner に指定するコンポーネントは ITaskOwner インターフェイスを実装すること。Story.TaskBehaviour を継承してもよい。
    ・Story.Task がキャンセル（Task.Stop 実行 / foreach 中の break / owner 等消失による削除）された場合は finally ブロックを実行する。
    ・キャンセル発生以降は owner に指定したコンポーネントを参照してはならない。
    ・キャンセル発生以降は owner を無視するので await する場合は使用者が責任を持って解放すること。
    ・キャンセル発生以降は、await task や task.MoveNext することはできない。する場合は Story.Uncanceled() でキャンセル状態を解除すること。
    ・子がキャンセルされても親はキャンセルされずに続きの処理を再開する。その際、親が受け取る結果は default となる。await の直後であれば Story.HasValidResult == false でキャンセルされたかどうか検知できる。
    ・Story.Uncanceled() でキャンセル状態を解除している場合は Story.HasValidResult == true となるので、親へキャンセルを伝える場合は await Story.Cancel すること。

    */
    public static partial class Story
    {
        /// <summary>Specifies the behavior of a task when a cancellation is requested.</summary>
        public enum CancelMode
        {
            /// <summary>Throws an exception upon cancellation to ensure finally blocks are executed.</summary>
            // 例外を投げて finally を実行
            Safe,

            /// <summary>Suppresses the cancellation exception to allow manual branching via the IsCanceled flag.</summary>
            // 例外を投げず、IsCanceled フラグで分岐
            DontThrow,

            /// <summary>Silently discards the task without throwing an exception or executing finally blocks.</summary>
            // 何もせずタスクを消失させる (ForceCancel)
            Drop
        }

        /// <summary>Gets or sets the global default cancellation behavior for newly created tasks.</summary>
        public static CancelMode DefaultCancelMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => TaskManager.Shared.DefaultCancelMode;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => TaskManager.Shared.DefaultCancelMode = value;
        }

        /// <summary>Gets or sets the cancellation behavior specifically for the currently executing task.</summary>
        public static CancelMode TaskCancelMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => TaskManager.Shared.TaskCancelMode;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => TaskManager.Shared.TaskCancelMode = value;
        }

        /// <summary>Gets a value indicating whether the currently executing task has been canceled.</summary>
        public static bool IsCanceled
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => TaskManager.Shared.GetRunningInfo().ShouldCancel;
        }

        /// <summary></summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Uncanceled() => TaskManager.Shared.GetRunningInfo().Uncancel();

        /// <summary>The default number of execution bands (Auto, Late, and Fixed) allocated for the task manager.</summary>
        public const int DEFAULT_BAND_COUNT = 3;

        /// <summary>The default initial capacity allocated for task pools and execution band arrays.</summary>
        public const int DEFAULT_TASK_COUNT = 1024;

        /// <summary>Configures and expands the capacity of the global task execution bands and pools.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Custom(
            int bandCount = DEFAULT_BAND_COUNT,
            int taskCount = DEFAULT_TASK_COUNT,
            Story.CancelMode defaultCancelMode = Story.CancelMode.Safe)
        {
            DefaultCancelMode = defaultCancelMode;
            TaskManager.Shared.Custom(bandCount, taskCount);
        }

        /// <summary>Drives the global task manager loop forward, executing all registered automated tasks for the current frame.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Update() => TaskManager.Shared.Update();

        /// <summary>Drives the late task manager loop forward, executing all registered automated late tasks.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void LateUpdate() => TaskManager.Shared.BandUpdate(1);

        /// <summary>Drives the fixed task manager loop forward, executing all registered automated fixed tasks.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void FixedUpdate() => TaskManager.Shared.BandUpdate(2);

        /// <summary>Drives a specific execution band loop forward based on the provided band index.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void BandUpdate(int bandNo) => TaskManager.Shared.BandUpdate(bandNo);

        /// <summary>A globally accessible token to await a single-frame yield.</summary>
        public static AwaitYield Yield => new(0);

        /// <summary>A globally accessible token to await a late-frame yield.</summary>
        public static AwaitYield YieldLate => new(1);

        /// <summary>A globally accessible token to await a fixed-frame yield.</summary>
        public static AwaitYield YieldFixed => new(2);

        /// <summary>A globally accessible token to await a same-frame yield.</summary>
        public static AwaitYield YieldSame => new(TaskManager.SAME_BAND);

        /// <summary>Creates a custom yield token bound to a specific execution band index.</summary>
        public static AwaitYield YieldNo(int bandNo) => new(bandNo);

        /// <summary></summary>
        public static AwaitWarmup WarmupByAwait(int count) => new(count);

        /// <summary></summary>
        public static AwaitCancel Cancel => new();

        /// <summary></summary>
        public static AwaitBreak Break => new();

        // 即返却（await しない async メソッドの遅延実行用）
        /// <summary>A globally accessible token to await an immediate void or finished state.</summary>
        public static AwaitVoid Void => default;

        /// <summary></summary>
        public static Component RunningOwner
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => TaskManager.Shared.GetRunningInfo().Owner;
        }

        /// <summary>Determines whether the last awaited task completed successfully and returned a valid result.</summary>
        /// 値が保証されるのは、await task の直後、または MoveNext() / Start() が false（終了）を返した直後のみ。
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool HasValidResult() => TaskManager.Shared.HasValidResult;

        /// <summary>Determines whether the specified exception indicates a task cancellation.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsCanceledException(Exception e) => TaskManager.Shared.IsCanceledException(e);

        /// <summary>Specifies the initial pool capacity to be allocated for the state machine associated with an asynchronous task method.</summary>
        [AttributeUsage(AttributeTargets.Method, Inherited = false)]
        [UnityEngine.Scripting.Preserve]
        public class CapacityAttribute : Attribute
        {
            public int Capacity { get; }
            public CapacityAttribute(int capacity)
            {
                Capacity = capacity;
            }
        }

        // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
        // タスク（ハンドラ）

        /// <summary>Represents a zero-allocation asynchronous task handle.</summary>
        [AsyncMethodBuilder(typeof(TaskMethodBuilder))]
        public readonly struct Task : IEquatable<Task>
        {
            // fields

            /// <summary>The unique pool identifier of this task.</summary>
            public readonly Piece.Id Id;

            // properties

            /// <summary>Gets a value indicating whether the task is unassigned or empty.</summary>
            public bool IsEmpty
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => !this.Id.IsValid; // 未割り当て
            }

            /// <summary>Gets a value indicating whether the task handle is valid and active in the pool.</summary>
            public bool IsValid
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => !IsEmpty && Piece.Pool<TaskInfo, TaskInfo2>.Shared.IsValid(this.Id);
            }

            // constructors
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Task(Piece.Id id)
            {
                this.Id = id;
            }

            // methods

            /// <summary>Anchors the task to a owner component and registers it to the automation loop.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Start(Component owner)
            {
                At(owner);
                return Start();
            }

            /// <summary>Registers the task to the automation loop using its pre-assigned owner component.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Start() => TaskManager.Shared.Boot(this);

            /// <summary>Explicitly releases and cancels the task, recycling its resources.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Stop()
            {
                if (IsEmpty) { return; }
                TaskManager.Shared.Free(this);
            }

            /// <summary></summary>
            // どのタスクが実行するか。デフォルトでは生成タスクが入っており、MoveNext時に上書きされる。該当タスクが無効になると自身も終了する
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Task By(Task caller)
            {
                if (IsValid) { TaskManager.Shared.UnsafeBy(this.Id.Index, caller); }
                else if (!TaskWarmup.IsValid) { Dev.LogError(Messages.Exceptions.CannotOperateInvalidTask); }
                return this;
            }

            /// <summary></summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Task By<R>(Task<R> caller) => By(caller.Raw);

            /// <summary></summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            // どのコンポーネントに所属するか。コンポーネントが無効になると自身も終了する。合わせて起動タスクを解除する。基本的にStartやawaitの直前に実行する
            public Task At(Component owner)
            {
                if (IsValid) { TaskManager.Shared.UnsafeAt(this.Id.Index, owner); }
                else if (!TaskWarmup.IsValid) { Dev.LogError(Messages.Exceptions.CannotOperateInvalidTask); }
                return this;
            }

            /// <summary></summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            // どのコンポーネントに所属するか。コンポーネントが無効になると自身も終了する
            public Task SetOwner(Component owner)
            {
                if (IsValid) { TaskManager.Shared.UnsafeSyncOwner(this.Id.Index, owner); }
                else if (!TaskWarmup.IsValid) { Dev.LogError(Messages.Exceptions.CannotOperateInvalidTask); }
                return this;
            }

            /// <summary>Anchors the task to a specific owner component to govern its lifecycle.</summary>
            // 実行までコンポーネントや他のタスクに依存した終了がなくなる
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Keep()
            {
                if (IsValid) { TaskManager.Shared.UnsafeKeep(this.Id.Index); }
                else if (!TaskWarmup.IsValid) { Dev.LogError(Messages.Exceptions.CannotOperateInvalidTask); }
            }

            /// <summary>Drives the task state machine forward manually by one step.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool MoveNext() => TaskManager.Shared.MoveNext(this);

            /// <summary>Determines whether this task matches the specified task.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Matches(Task a) => this.Id.Matches(a.Id);

            /// <summary>Creates a task handle directly from a raw pool index without validation.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static Task UnsafeCreate(int index) => new(Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGetId(index));

            // for awaiter（利用者による呼び出し禁止）

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public Awaiter GetAwaiter() => new(this);

            // for collection（利用者による呼び出し禁止）

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public bool Equals(Task other) => Matches(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override bool Equals(object obj) => obj is Task other && Equals(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override int GetHashCode() => HashCode.Combine(Id);

            // for foreach（利用者による呼び出し禁止）

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public TaskEnumerator GetEnumerator() => new(this);

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            /// <summary>Returns a string that represents the current task status and identification.</summary>
            public override string ToString() => Dev.ToString(this);
#endif
        }

        // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
        // タスク（ハンドラ）：戻り値あり版

        /// <summary>Represents a zero-allocation asynchronous task handle that yields a result of type <typeparamref name="R"/>.</summary>
        [AsyncMethodBuilder(typeof(TaskMethodBuilder<>))]
        public readonly struct Task<R> : IEquatable<Task<R>>
        {
            // fields
            readonly Task rawTask;

            // properties

            /// <summary></summary>
            internal Task Raw
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.rawTask;
            }

            /// <summary>The unique pool identifier of this task.</summary>
            public Piece.Id Id
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.rawTask.Id;
            }

            /// <summary>Gets a value indicating whether the task is unassigned or empty.</summary>
            public bool IsEmpty
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.rawTask.IsEmpty;
            }

            /// <summary>Gets a value indicating whether the task handle is valid and active in the pool.</summary>
            public bool IsValid
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => this.rawTask.IsValid;
            }

            // constructors
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Task(Task naked)
            {
                this.rawTask = naked;
            }

            // methods

            /// <summary>Anchors the task to a owner component and registers it to the automation loop.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Start(Component owner) => this.rawTask.Start(owner);

            /// <summary>Registers the task to the automation loop using its pre-assigned owner component.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Start() => this.rawTask.Start();

            /// <summary>Explicitly releases and cancels the task, recycling its resources.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Stop() => this.rawTask.Stop();

            /// <summary></summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Task<R> By(Task caller)
            {
                this.rawTask.By(caller);
                return this;
            }

            /// <summary></summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Task<R> By<R2>(Task<R2> caller)
            {
                this.rawTask.By(caller.Raw);
                return this;
            }

            /// <summary></summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Task<R> At(Component owner)
            {
                this.rawTask.At(owner);
                return this;
            }

            /// <summary></summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Task<R> SetOwner(Component owner)
            {
                this.rawTask.SetOwner(owner);
                return this;
            }

            /// <summary></summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Keep() => this.rawTask.Keep();

            /// <summary>Drives the task state machine forward manually by one step.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool MoveNext() => this.rawTask.MoveNext();

            /// <summary>Determines whether this task matches the specified task.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Matches(Task<R> a) => this.rawTask.Matches(a.rawTask);

            // for awaiter（利用者による呼び出し禁止）

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public Awaiter<R> GetAwaiter() => new(this.rawTask);

            // for collection（利用者による呼び出し禁止）

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public bool Equals(Task<R> other) => Matches(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override bool Equals(object obj) => obj is Task<R> other && Equals(other);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public override int GetHashCode() => HashCode.Combine(rawTask);

            // for foreach（利用者による呼び出し禁止）

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public TaskEnumerator GetEnumerator() => this.rawTask.GetEnumerator();

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            /// <summary>Returns a string that represents the current task status and identification.</summary>
            public override string ToString() => this.rawTask.ToString();
#endif
        }

        // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
        // 偽装nullチェック回避と一時停止対応用

        /// <summary>Defines a owner object that governs the lifecycle and destruction state of associated tasks.</summary>
        public interface ITaskOwner
        {
            /// <summary>Gets or sets a value indicating whether the owner object has been destroyed.</summary>
            bool IsDestroyed { get; set; }
            /// <summary>Gets a value indicating whether the owner object is currently paused or inactive.</summary>
            bool IsPaused { get; }
        }

        /// <summary>A base MonoBehaviour that implements ITaskOwner to manage tasks bound to its lifecycle.</summary>
        public class TaskBehaviour : MonoBehaviour, ITaskOwner // 実装漏れ回避用
        {
            /// <summary>Invoked when the component is destroyed, allowing derived classes to perform custom cleanup.</summary>
            protected virtual void OnDestroyed() {}

            /// <summary>Invoked when the component becomes enabled and active, allowing derived classes to handle initialization.</summary>
            protected virtual void OnEnabled() {}

            /// <summary>Invoked when the component becomes disabled or inactive, allowing derived classes to handle pausing logic.</summary>
            protected virtual void OnDisabled() {}

            /// <summary>Gets or sets a value indicating whether this component has been destroyed.</summary>
            public bool IsDestroyed { get; set; }
            /// <summary>Gets or sets a value indicating whether this component is currently paused or inactive.</summary>
            public bool IsPaused { get; set; }

            // 派生クラスで OnDestroy を定義する場合は base.OnDestroy を呼び出してください。あるいは OnDestroy の代わりに OnDestroyed を定義すれば base 呼び出しは不要です。
            protected void OnDestroy()
            {
                this.IsDestroyed = true;
                OnDestroyed();
            }

            // 派生クラスで OnEnable を定義する場合は base.OnEnable を呼び出してください。あるいは OnEnable の代わりに OnEnabled を定義すれば base 呼び出しは不要です。
            protected void OnEnable()
            {
                this.IsPaused = false;
                OnEnabled();
            }

            // 派生クラスで OnDisable を定義する場合は base.OnDisable を呼び出してください。あるいは OnDisable の代わりに OnDisabled を定義すれば base 呼び出しは不要です。
            protected void OnDisable()
            {
                this.IsPaused = true;
                OnDisabled();
            }
        }

        // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
        // extra
        // オプション機能。タスク内外でアクセスできるゼロアロケーション領域。タスク毎に１つのみ。

        /// <summary>Gets a reference to the custom extra metadata structure bound to the currently executing task.</summary>
        public static ref E GetExtra<E>()
        {
            Dev.RuntimeAssert(TaskManager.Shared.IsRunningValid);
            return ref TaskManager.Shared.GetRunningInfo2().GetExtra<E>();
        }

        /// <summary>Gets a reference to the custom extra metadata structure bound to this specific task handle.</summary>
        public static ref E GetExtra<E>(this Story.Task self)
        {
            ref var info2 = ref self.Info2();
            Dev.RuntimeAssert(info2.IsValid, Messages.Exceptions.InvalidExtraOperation);
            return ref info2.GetExtra<E>();
        }

        /// <summary>Assigns a custom extra metadata structure directly to the specified task handle.</summary>
        public static void SetExtra<E>(this Story.Task self, in E extra)
        {
            self.GetExtra<E>() = extra;
        }

    }
}

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStory
{
    using System;
    using System.Runtime.CompilerServices;
    using System.Runtime.InteropServices;
    using System.Text;
    using UnityEngine;

    static partial class Extensions
    {
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref TaskInfo Info(this Story.Task self)
        {
            if (Piece.Pool<TaskInfo, TaskInfo2>.Shared.IsValid(self.Id)) { return ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet(self.Id.Index); }
            else { return ref TaskInfo.Invalid; }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref TaskInfo2 Info2(this Story.Task self)
        {
            if (Piece.Pool<TaskInfo, TaskInfo2>.Shared.IsValid(self.Id)) { return ref Piece.Pool<TaskInfo, TaskInfo2>.Shared.UnsafeGet2(self.Id.Index); }
            else { return ref TaskInfo2.Invalid; }
        }
    }

    // 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
    // タスク（中身）

    [StructLayout(LayoutKind.Sequential, Size = 32)]
    struct TaskInfo
    {
        // static

        public static TaskInfo Invalid;

        static TaskInfo()
        {
            Dev.Assert(Unsafe.SizeOf<TaskInfo>() == 32);
            Invalid.Offset = TaskManager.INVALID_OFFSET;
        }

        // inner classes
        [Flags] enum Flags : ushort
        {
            None = 0,
            IsValid = 1 << 0,
            IsStarted = 1 << 1,
            IsFastOwner = 1 << 2,
            IsPinned = 1 << 3,
            IsRunning = 1 << 4,
            WillCancel = 1 << 5,
            CancelMode0 = 1 << 6,
            CancelMode1 = 1 << 7,
        }

        // fields
        StateMachine stateMachine; // 12 バイトしか使ってないが 16 バイトを占有
        Component owner;
        public int Offset;
        Flags flags; // 1 バイトで足りるが後々のため 2 バイト

        // properties

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => (this.flags & Flags.IsValid) != 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private set { if (value) { this.flags |= Flags.IsValid; } else { this.flags &= ~Flags.IsValid; } }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsStarted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => (this.flags & Flags.IsStarted) != 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { if (value) { this.flags |= Flags.IsStarted; } else { this.flags &= ~Flags.IsStarted; } }
        }

        bool IsFastOwner
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => (this.flags & Flags.IsFastOwner) != 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { if (value) { this.flags |= Flags.IsFastOwner; } else { this.flags &= ~Flags.IsFastOwner; } }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsPinned
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => (this.flags & Flags.IsPinned) != 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if (value)
                {
                    Dev.Assert(!WillCancel, "キャンセル予約があるのでピン留めできない");
                    this.flags |= Flags.IsPinned;
                }
                else { this.flags &= ~Flags.IsPinned; }
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsRunning
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => (this.flags & Flags.IsRunning) != 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { if (value) { this.flags |= Flags.IsRunning; } else { this.flags &= ~Flags.IsRunning; } }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool WillCancel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => (this.flags & Flags.WillCancel) != 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal set
            {
                Dev.Assert(value);
                this.flags |= Flags.WillCancel;
                IsPinned = false; // ピン留めを外す
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public Story.CancelMode TaskCancelMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get
            {
                switch (this.flags & (Flags.CancelMode0|Flags.CancelMode1))
                {
                    case Flags.CancelMode0: return Story.CancelMode.DontThrow;
                    case Flags.CancelMode1: return Story.CancelMode.Drop;
                    default: return Story.CancelMode.Safe;
                }
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                this.flags &= ~(Flags.CancelMode0|Flags.CancelMode1);
                switch (value)
                {
                    case Story.CancelMode.DontThrow: this.flags |= Flags.CancelMode0; break;
                    case Story.CancelMode.Drop: this.flags |= Flags.CancelMode1; break;
                }
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly Component Owner => this.owner;

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly bool IsTop
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this.Offset != TaskManager.INVALID_OFFSET;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly bool ShouldCancel // 終了すべきか
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                // 最頻出の「キャンセルもキープもされていない」ケースを1回のビット演算で通過させる
                if ((this.flags & (Flags.WillCancel | Flags.IsPinned)) != 0) { return WillCancel; }
                if (this.owner is null) { return false; } // オーナーが設定されてなければキャンセル扱いしない
                if (IsFastOwner) { return ((Story.ITaskOwner)this.owner).IsDestroyed; }
                return this.owner == null; // 偽装nullチェック
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly bool IsValidOwnerForManual // 有効なオーナーか（手動タスク用）
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (IsPinned) { return true; } // キープされていたらオーナーは無視
                if (IsFastOwner) { return !((Story.ITaskOwner)this.owner).IsDestroyed; }
                return this.owner != null; // 偽装nullチェック（オーナーが設定されていなければならない）
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly bool IsPaused
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (IsFastOwner)
                {
                    var owner = (Story.ITaskOwner)this.owner;
                    return !owner.IsDestroyed && owner.IsPaused;
                }
                return false;
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly bool UnsafeIsPaused // ShouldCancel == false が確定している前提の高速版
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => IsFastOwner && ((Story.ITaskOwner)this.owner).IsPaused;
        }

        // methods

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Entry(in StateMachine stateMachine, int offset, Story.CancelMode taskCancelMode)
        {
            this.stateMachine = stateMachine;
            // IsValid = true;
            this.flags = Flags.IsValid; // こっちのがシンプル
            Offset = offset;
            TaskCancelMode = taskCancelMode;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetOwner(Component owner)
        {
            this.owner = owner;
            IsFastOwner = owner is Story.ITaskOwner;
            IsPinned = false; // ピン留めを外してオーナー依存に戻す
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Keep()
        {
            Dev.Assert(this.owner is null, "オーナー設定済みのタスクはキープできない");
            Dev.Assert(!IsStarted, "起動済みのタスクはキープできない");
            IsPinned = true;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Free()
        {
            this.stateMachine.Free();
            this.stateMachine = default; // TaskManager からしか呼ばれないので不要だけど、一応 stateMachine の多重解放を予防（null参照で止める）
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Run()
        {
            IsStarted = true;
            this.stateMachine.MoveNext();
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly void Warmup(int count) => this.stateMachine.Warmup(count);

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Uncancel()
        {
            Dev.Assert(ShouldCancel, "キャンセル予定がありません"); // WillCancelはNG
            this.flags &= ~Flags.WillCancel;
            // オーナー依存でもなくすので、利用者が責任を持って解放すること
            this.owner = null;
            IsFastOwner = false;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
        public StringBuilder GetMethodName(StringBuilder sb) => sb.Append(this.stateMachine.Name);
        public string GetMethodName() => GetMethodName(new StringBuilder()).ToString();
#else
        public string GetMethodName() => string.Empty;
#endif
    }

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    struct TaskInfo2
    {
        // static

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public static TaskInfo2 Invalid;

        static TaskInfo2()
        {
            Invalid.Next = Invalid.Prev = -1;
        }

        // inner classes
        [Flags] enum Flags : byte
        {
            None = 0,
            IsValid = 1 << 0,
        }

        // fields
        Piece.Ref.Handle extra;
        public int Prev; // 子タスクの方向
        public int Next; // 親タスクの方向
        Flags flags;

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public long SortKeyForDebug;
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public string CreationTraceForDebug;
#endif

        // properties

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get => (this.flags & Flags.IsValid) != 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { if (value) { this.flags |= Flags.IsValid; } else { this.flags &= ~Flags.IsValid; } }
        }

        // methods

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Entry(int index)
        {
            this.IsValid = true;
            this.Next = this.Prev = index;
#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
            if (Omochaya.HiddenStory.Dev.EnableTaskTracking)
            {
                var st = new System.Diagnostics.StackTrace(3, true);
                var sb = new System.Text.StringBuilder(2048);
                for (int i = 0; i < st.FrameCount; i++)
                {
                    var frame = st.GetFrame(i);
                    var fileName = frame.GetFileName();
                    
                    if (string.IsNullOrEmpty(fileName)) continue;

                    var method = frame.GetMethod();
                    var typeName = method.DeclaringType != null ? method.DeclaringType.FullName : "Unknown";
                    var line = frame.GetFileLineNumber();

                    var displayPath = fileName.Replace('\\', '/');
                    var assetsIndex = displayPath.IndexOf("Assets/");
                    var packagesIndex = displayPath.IndexOf("Packages/");

                    if (assetsIndex >= 0) displayPath = displayPath.Substring(assetsIndex);
                    else if (packagesIndex >= 0) displayPath = displayPath.Substring(packagesIndex);

                    // ★ UI Toolkit専用の <link> タグを使用。IDに「絶対パス:行番号」を仕込む
                    sb.Append("<link=\"")
                      .Append(fileName)
                      .Append(":")
                      .Append(line)
                      .Append("\"><u>")
                      .Append(typeName)
                      .Append(":")
                      .Append(method.Name)
                      .Append("() (at ")
                      .Append(displayPath)
                      .Append(":")
                      .Append(line)
                      .Append(")</u></link>")
                      .AppendLine();
                }

                CreationTraceForDebug = sb.ToString();
            }
            else
            {
                CreationTraceForDebug = null;
            }

#endif
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Free()
        {
            if (!this.extra.IsEmpty)
            {
                this.extra.Free();
                this.extra = default;
            }
        }

        // extra

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref E GetExtra<E>()
        {
            if (this.extra.IsEmpty) { this.extra = Piece.Ref.Handle.Alloc<E>(); }
            return ref this.extra.Get<E>();
        }
    }
}
