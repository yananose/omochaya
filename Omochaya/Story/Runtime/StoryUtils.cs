// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryUtils.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
// Provides utility and extension methods for the Omochaya Story task system, 
// enabling zero-allocation asynchronous operations such as time-based waiting, 
// parallel execution, and task chaining optimized for Unity's lifecycle.
// </summary>
// --------------------------------------------------------------------------------------------------------------------
namespace Omochaya
{
    using System;
    using System.Runtime.CompilerServices;
    using UnityEngine;
    using HiddenStory;

    // タスク制御
    public static partial class Story
    {
        /// <summary>Replaces the current task with a new one, anchoring it to a owner component and starting it.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Start(this ref Task self, Component owner, Task task)
        {
            self.Stop();
            self = task;
            return self.Start(owner);
        }

        /// <summary>Anchors the current task to a specific owner component to govern its lifecycle.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void At(Component owner) => StoryManager.Shared.RunningTaskSyncOwner(owner);

        /// <summary>Suspends the execution for the specified amount of seconds.</summary>
        /// <remarks>
        /// 標準の <c>Task.Delay</c> とは異なり、メインスレッドのフレーム更新（<c>UnityEngine.Time</c>）に依存して時間を計測します。
        /// また、タスクがキャンセルされた場合でも <c>TaskCanceledException</c> のような例外はスローされず、安全に中断されます。
        /// 
        /// タスク内ではこのメソッドを使うより以下の書き方をしたほうが無駄がありません。
        /// var handle = new Story.WaitTimeHandle(seconds);
        /// while (handle.IsBusy()) { await Story.Yield; }
        /// 
        /// こちらはNGです。
        /// while (new WaitTimeHandle(seconds).IsBusy()) { await Story.Yield; }
        /// 
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task WaitTime(float seconds) => WaitTimeCore(new WaitTimeHandle(seconds));

        /// <summary>Provides the internal asynchronous loop for time-based waiting using a custom wait handle.</summary>
        public static async Task WaitTimeCore(WaitTimeHandle handle)
        {
            TaskCancelMode = CancelMode.Drop;
            while (handle.IsBusy()) { await Yield; }
        }

        /// <summary>Provides the internal asynchronous loop for time-based waiting until the specified end time is reached.</summary>
        public static async Task WaitTimeCore(double end)
        {
            TaskCancelMode = CancelMode.Drop;
            while (WaitTimeHandle.IsBusy(end)) { await Yield; }
        }

        /// <summary>Represents a handle used to track a time-based wait operation without allocations.</summary>
        public readonly struct WaitTimeHandle
        {
            /// <summary>Calculates the target end time based on the current time and the specified duration in seconds.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double End(float seconds) => Time.timeAsDouble + seconds;

            /// <summary>Determines whether the current time has not yet reached the specified end time.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool IsBusy(double end) => Time.timeAsDouble < end;

            // fields
            readonly double end;

            // constructors

            /// <summary>Initializes a new <see cref="WaitTimeHandle"/> targeting the specified duration in seconds.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public WaitTimeHandle(float seconds) { this.end = End(seconds); }

            // methods

            /// <summary>Determines whether this handle is still waiting for the target duration to elapse.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsBusy() => IsBusy(this.end);
        }

        /// <summary>Suspends the execution for the specified amount of unscaled seconds.</summary>
        /// <remarks>
        /// 標準の <c>Task.Delay</c> とは異なり、メインスレッドのフレーム更新（<c>UnityEngine.Time</c>）に依存して時間を計測します。
        /// また、タスクがキャンセルされた場合でも <c>TaskCanceledException</c> のような例外はスローされず、安全に中断されます。
        /// 
        /// タスク内ではこのメソッドを使うより以下の書き方をしたほうが無駄がありません。
        /// var handle = new Story.WaitTimeUnscaledHandle(seconds);
        /// while (handle.IsBusy()) { await Story.Yield; }
        /// 
        /// こちらはNGです。
        /// while (new WaitTimeUnscaledHandle(seconds).IsBusy()) { await Story.Yield; }
        /// 
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task WaitTimeUnscaled(float seconds) => WaitTimeUnscaledCore(new WaitTimeUnscaledHandle(seconds));

        /// <summary>Provides the internal asynchronous loop for unscaled time-based waiting using a custom wait handle.</summary>
        public static async Task WaitTimeUnscaledCore(WaitTimeUnscaledHandle handle)
        {
            TaskCancelMode = CancelMode.Drop;
            while (handle.IsBusy()) { await Yield; }
        }

        /// <summary>Provides the internal asynchronous loop for unscaled time-based waiting until the specified unscaled end time is reached.</summary>
        public static async Task WaitTimeUnscaledCore(double end)
        {
            TaskCancelMode = CancelMode.Drop;
            while (WaitTimeUnscaledHandle.IsBusy(end)) { await Yield; }
        }

        /// <summary>Represents a handle used to track an unscaled time-based wait operation without allocations.</summary>
        public readonly struct WaitTimeUnscaledHandle
        {
            /// <summary>Calculates the target end time based on the current unscaled time and the specified duration in seconds.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static double End(float seconds) => Time.unscaledTimeAsDouble + seconds;

            /// <summary>Determines whether the current unscaled time has not yet reached the specified end time.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool IsBusy(double end) => Time.unscaledTimeAsDouble < end;

            // fields
            readonly double end;

            // constructors

            /// <summary>Initializes a new <see cref="WaitTimeUnscaledHandle"/> targeting the specified unscaled duration in seconds.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public WaitTimeUnscaledHandle(float seconds) { this.end = End(seconds); }

            // methods

            /// <summary>Determines whether this handle is still waiting for the target unscaled duration to elapse.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsBusy() => IsBusy(this.end);
        }

        /// <summary>Suspends the execution for the specified number of frames.</summary>
        /// <remarks>
        /// Unityのコルーチンと同様に、完全にメインスレッドの更新タイミングに同期して動作します。
        /// 
        /// タスク内ではこのメソッドを使うより以下の書き方をしたほうが無駄がありません。
        /// var handle = new Story.WaitFrameHandle(frames);
        /// while (handle.IsBusy) { await Story.Yield; }
        /// 
        /// こちらはNGです。
        /// while (new WaitFrameHandle(frames).IsBusy) { await Story.Yield; }
        /// 
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task WaitFrame(int frames) => WaitFrameCore(new WaitFrameHandle(frames));

        /// <summary>Provides the internal asynchronous loop for frame-based waiting using a custom wait handle.</summary>
        public static async Task WaitFrameCore(WaitFrameHandle handle)
        {
            TaskCancelMode = CancelMode.Drop;
            while (handle.IsBusy()) { await Yield; }
        }

        /// <summary>Provides the internal asynchronous loop for frame-based waiting until the specified end frame index is reached.</summary>
        public static async Task WaitFrameCore(int end)
        {
            TaskCancelMode = CancelMode.Drop;
            while (Time.frameCount < end) { await Yield; }
        }

        /// <summary>Represents a handle used to track a frame-based wait operation without allocations.</summary>
        public readonly struct WaitFrameHandle
        {
            /// <summary>Calculates the target end frame index based on the current frame count and the specified number of frames.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static int End(int frames) => Time.frameCount + frames;

            /// <summary>Determines whether the current frame count has not yet reached the specified end frame.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool IsBusy(int end) => Time.frameCount < end;

            // fields
            readonly int end;

            // constructors

            /// <summary>Initializes a new <see cref="WaitFrameHandle"/> targeting the specified number of frames.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public WaitFrameHandle(int frames) { this.end = End(frames); }

            // methods

            /// <summary>Determines whether this handle is still waiting for the target number of frames to elapse.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsBusy() => IsBusy(this.end);
        }

        /// <summary>Suspends the execution until the provided condition evaluates to true.</summary>
        /// <remarks>
        /// 条件が <c>true</c> になるまで待機します。
        /// ラムダ式の外部変数キャプチャ（クロージャ）による意図しないメモリアロケーションを防ぐため、
        /// 判定に使用する外部変数は必ず <paramref name="args"/> 引数経由で渡してください。
        /// 複数必要な場合はタプルを使用してください。
        /// 
        /// タスク内ではこのメソッドを使うより以下の書き方をしたほうが無駄がありません。
        /// while (!condition(args)) { await Story.Yield; }
        /// </remarks>
        public static async Task WaitUntil<T>(T args, Func<T, bool> condition)
        {
            TaskCancelMode = CancelMode.Drop;
            while (!condition(args)) { await Yield; }
        }

        /// <summary>Suspends the execution until the provided condition evaluates to false.</summary>
        /// <remarks>
        /// 条件が <c>false</c> になるまで待機します。
        /// <c>WaitUntil</c> と同様に、アロケーションを防ぐため判定変数は <paramref name="args"/> を経由して渡してください。
        /// 
        /// タスク内ではこのメソッドを使うより以下の書き方をしたほうが無駄がありません。
        /// while (condition(args)) { await Story.Yield; }
        /// </remarks>
        public static async Task WaitWhile<T>(T args, Func<T, bool> condition)
        {
            TaskCancelMode = CancelMode.Drop;
            while (condition(args)) { await Yield; }
        }

        /// <summary>Creates a task that will complete when both the current task and the specified task have completed.</summary>
        /// <remarks>
        /// <b>[重要]</b> 標準の <c>Task.WhenAll</c> とは挙動が異なります。
        /// 実行中のいずれかのタスクが外部から強制キャンセル（<c>Stop()</c>）されても、残りのタスクを道連れにしてキャンセルすることはありません。
        /// ゲームのキャラクター制御（例：足の移動と腕の振りを独立して実行する）などを想定し、それぞれが独立して完了・中断するのを最後まで待機します。
        /// </remarks>
        public static Task With(this Task self, Task other)
        {
            if (!self.IsValid) { return other; }
            if (!other.IsValid) { return self; }
            var ret = With2(self, other);
            self.By(ret);
            other.By(ret);
            return ret;
        }
        static async Task With2(Task self, Task other)
        {
            TaskCancelMode = CancelMode.Drop;
            while (true)
            {
                if (!self.MoveNext())
                {
                    while (other.MoveNext()) { await Yield; }
                    return;
                }
                if (!other.MoveNext())
                {
                    do { await Yield; } while (self.MoveNext());
                    return;
                }
                await Yield;
            }
        }

        /// <summary>Creates a task that will complete when all specified tasks have completed.</summary>
        public static Task With(this Task a, Task b, Task c)
        {
            var ret = With2(a, b, c);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            return ret;
        }
        static async Task With2(this Task a, Task b, Task c)
        {
            TaskCancelMode = CancelMode.Drop;
            while ( // 面倒なので終わったタスクへの無駄な IsValid は許容する
                a.MoveNext() | // || じゃないよ
                b.MoveNext() |
                c.MoveNext()) { await Yield; }
        }

        /// <summary>Creates a task that will complete when all specified tasks have completed.</summary>
        public static Task With(this Task a, Task b, Task c, Task d)
        {
            var ret = With2(a, b, c, d);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            if (d.IsValid) { d.By(ret); }
            return ret;
        }
        static async Task With2(this Task a, Task b, Task c, Task d)
        {
            TaskCancelMode = CancelMode.Drop;
            while (
                a.MoveNext() |
                b.MoveNext() |
                c.MoveNext() |
                d.MoveNext()) { await Yield; }
        }

        /// <summary>Creates a task that will complete when all specified tasks have completed.</summary>
        public static Task With(this Task a, Task b, Task c, Task d, Task e)
        {
            var ret = With2(a, b, c, d, e);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            if (d.IsValid) { d.By(ret); }
            if (e.IsValid) { e.By(ret); }
            return ret;
        }
        static async Task With2(this Task a, Task b, Task c, Task d, Task e)
        {
            TaskCancelMode = CancelMode.Drop;
            while (
                a.MoveNext() |
                b.MoveNext() |
                c.MoveNext() |
                d.MoveNext() |
                e.MoveNext()) { await Yield; }
        }

        /// <summary>Creates a task that will complete when all specified tasks have completed.</summary>
        public static Task With(this Task a, Task b, Task c, Task d, Task e, Task f)
        {
            var ret = With2(a, b, c, d, e, f);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            if (d.IsValid) { d.By(ret); }
            if (e.IsValid) { e.By(ret); }
            if (f.IsValid) { f.By(ret); }
            return ret;
        }
        static async Task With2(this Task a, Task b, Task c, Task d, Task e, Task f)
        {
            TaskCancelMode = CancelMode.Drop;
            while (
                a.MoveNext() |
                b.MoveNext() |
                c.MoveNext() |
                d.MoveNext() |
                e.MoveNext() |
                f.MoveNext()) { await Yield; }
        }

        /// <summary>Creates a task that will complete when all specified tasks have completed.</summary>
        public static Task With(this Task a, Task b, Task c, Task d, Task e, Task f, Task g)
        {
            var ret = With2(a, b, c, d, e, f, g);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            if (d.IsValid) { d.By(ret); }
            if (e.IsValid) { e.By(ret); }
            if (f.IsValid) { f.By(ret); }
            if (g.IsValid) { g.By(ret); }
            return ret;
        }
        static async Task With2(this Task a, Task b, Task c, Task d, Task e, Task f, Task g)
        {
            TaskCancelMode = CancelMode.Drop;
            while (
                a.MoveNext() |
                b.MoveNext() |
                c.MoveNext() |
                d.MoveNext() |
                e.MoveNext() |
                f.MoveNext() |
                g.MoveNext()) { await Yield; }
        }

        /// <summary>Creates a task that will complete when all specified tasks have completed.</summary>
        public static Task With(this Task a, Task b, Task c, Task d, Task e, Task f, Task g, Task h)
        {
            var ret = With2(a, b, c, d, e, f, g, h);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            if (d.IsValid) { d.By(ret); }
            if (e.IsValid) { e.By(ret); }
            if (f.IsValid) { f.By(ret); }
            if (g.IsValid) { g.By(ret); }
            if (h.IsValid) { h.By(ret); }
            return ret;
        }
        static async Task With2(this Task a, Task b, Task c, Task d, Task e, Task f, Task g, Task h)
        {
            TaskCancelMode = CancelMode.Drop;
            while (
                a.MoveNext() |
                b.MoveNext() |
                c.MoveNext() |
                d.MoveNext() |
                e.MoveNext() |
                f.MoveNext() |
                g.MoveNext() |
                h.MoveNext()) { await Yield; }
        }

        /// <summary>Executes the current task until the specified interrupting task completes.</summary>
        /// <remarks>
        /// <b>[重要]</b> 標準の <c>Task.WhenAny</c> とは挙動が異なります。
        /// どちらか一方が正常完了した瞬間（中断・キャンセルされたタスクは除く）、もう一方のタスク（敗者）は自動的に道連れとして <c>Stop()</c> され、即座に終了します。
        /// この際、敗者のタスク内で例外はスローされず、安全に <c>finally</c> ブロックへ遷移してクリーンアップされます。
        /// </remarks>
        public static Task Until(this Task a, Task b)
        {
            var ret = Until2(a, b);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            return ret;
        }
        static async Task Until2(this Task a, Task b)
        {
            TaskCancelMode = CancelMode.Drop;
            while (true)
            {
                var aEnd = !a.MoveNext();
                if (aEnd && HasValidResult()) { b.Stop(); return; }
                var bEnd = !b.MoveNext();
                if (bEnd && HasValidResult()) { a.Stop(); return; }
                if (aEnd && bEnd) { await Break; }
                await Yield;
            }
        }

        /// <summary>Executes the current task until the specified interrupting task completes.</summary>
        public static Task Until(this Task a, Task b, Task c)
        {
            var ret = Until2(a, b, c);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            return ret;
        }
        static async Task Until2(this Task a, Task b, Task c)
        {
            TaskCancelMode = CancelMode.Drop;
            while (true)
            {
                var aEnd = !a.MoveNext();
                if (aEnd && HasValidResult()) { b.Stop(); c.Stop(); return; }
                var bEnd = !b.MoveNext();
                if (bEnd && HasValidResult()) { c.Stop(); a.Stop(); return; }
                var cEnd = !c.MoveNext();
                if (cEnd && HasValidResult()) { a.Stop(); b.Stop(); return; }
                if (aEnd &&
                    bEnd &&
                    cEnd) { await Break; }
                await Yield;
            }
        }

        /// <summary>Executes the current task until the specified interrupting task completes.</summary>
        public static Task Until(this Task a, Task b, Task c, Task d)
        {
            var ret = Until2(a, b, c, d);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            if (d.IsValid) { d.By(ret); }
            return ret;
        }
        static async Task Until2(this Task a, Task b, Task c, Task d)
        {
            TaskCancelMode = CancelMode.Drop;
            while (true)
            {
                var aEnd = !a.MoveNext();
                if (aEnd && HasValidResult()) { b.Stop(); c.Stop(); d.Stop(); return; }
                var bEnd = !b.MoveNext();
                if (bEnd && HasValidResult()) { c.Stop(); d.Stop(); a.Stop(); return; }
                var cEnd = !c.MoveNext();
                if (cEnd && HasValidResult()) { d.Stop(); a.Stop(); b.Stop(); return; }
                var dEnd = !d.MoveNext();
                if (dEnd && HasValidResult()) { a.Stop(); b.Stop(); c.Stop(); return; }
                if (aEnd &&
                    bEnd &&
                    cEnd &&
                    dEnd) { await Break; }
                await Yield;
            }
        }

        static async Task UntilResult<R>(Task<R> task, Piece.Ref.Handle<R> handle)
        {
            TaskCancelMode = CancelMode.Drop;
            var result = await task;
            if (!HasValidResult()) { await Break; }
            handle.Get() = result;
        }

        /// <summary>Suspends the execution until any of the provided tasks complete, returning the result of the first completed task.</summary>
        public static Task<R> Until<R>(this Task<R> a, Task<R> b)
        {
            var ret = Until2(a, b);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            return ret;
        }
        static async Task<R> Until2<R>(this Task<R> a, Task<R> b)
        {
            TaskCancelMode = CancelMode.DontThrow;
            using (var handle = Piece.Ref.Handle<R>.Alloc())
            {
                await Until(
                    UntilResult(a, handle),
                    UntilResult(b, handle));
                if (!IsCanceled && HasValidResult()) { return handle.Get(); } // 成功
            }

            // 失敗
            await Break;
            return default;
        }

        /// <summary>Suspends the execution until any of the provided tasks complete, returning the result of the first completed task.</summary>
        public static Task<R> Until<R>(this Task<R> a, Task<R> b, Task<R> c)
        {
            var ret = Until2(a, b, c);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            return ret;
        }
        static async Task<R> Until2<R>(this Task<R> a, Task<R> b, Task<R> c)
        {
            TaskCancelMode = CancelMode.DontThrow;
            using (var handle = Piece.Ref.Handle<R>.Alloc())
            {
                await Until(
                    UntilResult(a, handle),
                    UntilResult(b, handle),
                    UntilResult(c, handle));
                if (!IsCanceled && HasValidResult()) { return handle.Get(); } // 成功
            }

            // 失敗
            await Break;
            return default;
        }

        /// <summary>Suspends the execution until any of the provided tasks complete, returning the result of the first completed task.</summary>
        public static Task<R> Until<R>(this Task<R> a, Task<R> b, Task<R> c, Task<R> d)
        {
            var ret = Until2(a, b, c, d);
            if (a.IsValid) { a.By(ret); }
            if (b.IsValid) { b.By(ret); }
            if (c.IsValid) { c.By(ret); }
            if (d.IsValid) { d.By(ret); }
            return ret;
        }
        static async Task<R> Until2<R>(this Task<R> a, Task<R> b, Task<R> c, Task<R> d)
        {
            TaskCancelMode = CancelMode.DontThrow;
            using (var handle = Piece.Ref.Handle<R>.Alloc())
            {
                await Until(
                    UntilResult(a, handle),
                    UntilResult(b, handle),
                    UntilResult(c, handle),
                    UntilResult(d, handle));
                if (!IsCanceled && HasValidResult()) { return handle.Get(); } // 成功
            }

            // 失敗
            await Break;
            return default;
        }

        /// <summary>Suspends the execution until the task completes or the specified timeout duration elapses.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task Timeout(this Task self, float seconds) => Until(self, WaitTime(seconds));

        /// <summary>Suspends the execution until the task completes or the specified unscaled timeout duration elapses.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Task TimeoutUnscaled(this Task self, float seconds) => Until(self, WaitTimeUnscaled(seconds));

        /// <summary>Executes the specified task sequentially after the current task completes.</summary>
        // タスク内ではこのメソッドを使うより以下の書き方をしたほうが無駄がありません。
        // await self;
        // await other;
        public static Task Then(this Task self, Task other)
        {
            if (!self.IsValid) { return other; }
            if (!other.IsValid) { return self; }
            var ret = Then2(self, other);
            self.By(ret);
            other.By(ret);
            return ret;
        }
        static async Task Then2(Task self, Task other)
        {
            TaskCancelMode = CancelMode.Drop;
            await self;
            await other;
        }

        /// <summary>
        /// Executes the specified action sequentially after the current task completes.
        /// Accepts an argument to prevent closure memory allocations.
        /// </summary>
        // タスク内ではこのメソッドを使うより以下の書き方をしたほうが無駄がありません。
        // await self;
        // action(args);
        public static Task Then<T>(this Task self, T args, Action<T> action)
        {
            var ret = Then2(self, args, action);
            if (self.IsValid) { self.By(ret); }
            return ret;
        }
        static async Task Then2<T>(Task self, T args, Action<T> action)
        {
            TaskCancelMode = CancelMode.Drop;
            if (self.IsValid) { await self; }
            action(args);
        }
    }
}
