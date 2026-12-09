// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryTween.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
// Defines the core zero-allocation tweening engine, managing task scheduling, time steppers, and structural execution plans.
// </summary>
// --------------------------------------------------------------------------------------------------------------------
namespace Omochaya
{
    using System;
    using System.Runtime.CompilerServices;
    using UnityEngine;
    using UnityEngine.LowLevel;
    using UnityEngine.PlayerLoop;
    using HiddenPiece;
    using HiddenStoryTween;

    public static partial class StoryTween
    {
        /// <summary>Retrieves the current scaled time as a double-precision starting point for tween operations.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double GetStart() => Time.timeAsDouble;

        /// <summary>Retrieves the current unscaled time as a double-precision starting point for tween operations.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double GetUnscaledStart() => Time.unscaledTimeAsDouble;

        /// <summary>Creates a zero-allocation tween task executed over a specific interval with a structural updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<U, E>(float interval, in U updater, E ease, ref double start)
            where U : struct, IUpdater
            where E : struct, IEase
        {
            Dev.Assert(0f <= interval);
            return float.Epsilon < interval ? TweenTask(default(ScaledTime), interval, updater, ease, ref start)
                : ImmediateTask(updater, ease.Calc(1f)); // interval = 0 : 即終了
        }

        /// <summary>Creates a zero-allocation tween task executed over a specific interval with a structural updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<U, E>(float interval, in U updater, E ease)
            where U : struct, IUpdater
            where E : struct, IEase
        {
            var start = GetStart();
            return Tween(interval, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation linear tween task executed over a specific interval with a structural updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<U>(float interval, in U updater, ref double start)
            where U : struct, IUpdater
        {
            return Tween(interval, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation linear tween task executed over a specific interval with a structural updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<U>(float interval, in U updater)
            where U : struct, IUpdater
        {
            var start = GetStart();
            return Tween(interval, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation tween task executed over a specific interval using a delegate-based updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<E, T>(float interval, T args, Action<T, float> update, E ease, ref double start)
            where E : struct, IEase
        {
            var updater = Updater(args, update);
            return Tween(interval, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation tween task executed over a specific interval using a delegate-based updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<E, T>(float interval, T args, Action<T, float> update, E ease)
            where E : struct, IEase
        {
            var start = GetStart();
            var updater = Updater(args, update);
            return Tween(interval, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation linear tween task executed over a specific interval using a delegate-based updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<T>(float interval, T args, Action<T, float> update, ref double start)
        {
            var updater = Updater(args, update);
            return Tween(interval, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation linear tween task executed over a specific interval using a delegate-based updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<T>(float interval, T args, Action<T, float> update)
        {
            var start = GetStart();
            var updater = Updater(args, update);
            return Tween(interval, updater, Ease.None, ref start);
        }

        // 【from/to/speed】

        /// <summary>Creates a zero-allocation tween task driven by movement speed from a start to a target value with easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<U, E>(float from, float to, float speed, in U updater, E ease, ref double start)
            where U : struct, IUpdater
            where E : struct, IEase
        {
            Dev.Assert(0f <= speed);
            return float.Epsilon < speed ? TweenTask(default(ScaledTime), Mathf.Abs((to - from) / speed), updater, ease.FromTo(from, to), ref start)
                : ImmediateTask(updater, from); // speed = 0 : 始まらない
        }

        /// <summary>Creates a zero-allocation tween task driven by movement speed from a start to a target value with easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<U, E>(float from, float to, float speed, in U updater, E ease)
            where U : struct, IUpdater
            where E : struct, IEase
        {
            var start = GetStart();
            return Tween(from, to, speed, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation linear tween task driven by movement speed from a start to a target value, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<U>(float from, float to, float speed, in U updater, ref double start)
            where U : struct, IUpdater
        {
            return Tween(from, to, speed, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation linear tween task driven by movement speed from a start to a target value, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<U>(float from, float to, float speed, in U updater)
            where U : struct, IUpdater
        {
            var start = GetStart();
            return Tween(from, to, speed, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation tween task driven by movement speed using a delegate-based updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<T, E>(float from, float to, float speed, T args, Action<T, float> update, E ease, ref double start)
            where E : struct, IEase
        {
            var updater = Updater(args, update);
            return Tween(from, to, speed, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation tween task driven by movement speed using a delegate-based updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<T, E>(float from, float to, float speed, T args, Action<T, float> update, E ease)
            where E : struct, IEase
        {
            var updater = Updater(args, update);
            var start = GetStart();
            return Tween(from, to, speed, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation linear tween task driven by movement speed using a delegate-based updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<T>(float from, float to, float speed, T args, Action<T, float> update, ref double start)
        {
            var updater = Updater(args, update);
            return Tween(from, to, speed, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation linear tween task driven by movement speed using a delegate-based updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Tween<T>(float from, float to, float speed, T args, Action<T, float> update)
        {
            var updater = Updater(args, update);
            var start = GetStart();
            return Tween(from, to, speed, updater, Ease.None, ref start);
        }


        /// <summary>Creates a zero-allocation unscaled time tween task executed over a specific interval with a structural updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<U, E>(float interval, in U updater, E ease, ref double start)
            where U : struct, IUpdater
            where E : struct, IEase
        {
            Dev.Assert(0f <= interval);
            return float.Epsilon < interval ? TweenTask(default(UnscaledTime), interval, updater, ease, ref start)
                : ImmediateTask(updater, ease.Calc(1f)); // interval = 0 : 即終了
        }

        /// <summary>Creates a zero-allocation unscaled time tween task executed over a specific interval with a structural updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<U, E>(float interval, in U updater, E ease)
            where U : struct, IUpdater
            where E : struct, IEase
        {
            var start = GetUnscaledStart();
            return UnscaledTween(interval, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled linear time tween task executed over a specific interval with a structural updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<U>(float interval, in U updater, ref double start)
            where U : struct, IUpdater
        {
            return UnscaledTween(interval, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled linear time tween task executed over a specific interval with a structural updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<U>(float interval, in U updater)
            where U : struct, IUpdater
        {
            var start = GetUnscaledStart();
            return UnscaledTween(interval, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled time tween task executed over a specific interval using a delegate-based updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<E, T>(float interval, T args, Action<T, float> update, E ease, ref double start)
            where E : struct, IEase
        {
            var updater = Updater(args, update);
            return UnscaledTween(interval, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled time tween task executed over a specific interval using a delegate-based updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<E, T>(float interval, T args, Action<T, float> update, E ease)
            where E : struct, IEase
        {
            var start = GetUnscaledStart();
            var updater = Updater(args, update);
            return UnscaledTween(interval, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled linear time tween task executed over a specific interval using a delegate-based updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<T>(float interval, T args, Action<T, float> update, ref double start)
        {
            var updater = Updater(args, update);
            return UnscaledTween(interval, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled linear time tween task executed over a specific interval using a delegate-based updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<T>(float interval, T args, Action<T, float> update)
        {
            var start = GetUnscaledStart();
            var updater = Updater(args, update);
            return UnscaledTween(interval, updater, Ease.None, ref start);
        }

        // 【from/to/speed】

        /// <summary>Creates a zero-allocation unscaled time tween task driven by movement speed from a start to a target value with easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<U, E>(float from, float to, float speed, in U updater, E ease, ref double start)
            where U : struct, IUpdater
            where E : struct, IEase
        {
            Dev.Assert(0f <= speed);
            return float.Epsilon < speed ? TweenTask(default(UnscaledTime), Mathf.Abs((to - from) / speed), updater, ease.FromTo(from, to), ref start)
                : ImmediateTask(updater, from); // speed = 0 : 始まらない
        }

        /// <summary>Creates a zero-allocation unscaled time tween task driven by movement speed from a start to a target value with easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<U, E>(float from, float to, float speed, in U updater, E ease)
            where U : struct, IUpdater
            where E : struct, IEase
        {
            var start = GetUnscaledStart();
            return UnscaledTween(from, to, speed, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled linear time tween task driven by movement speed from a start to a target value, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<U>(float from, float to, float speed, in U updater, ref double start)
            where U : struct, IUpdater
        {
            return UnscaledTween(from, to, speed, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled linear time tween task driven by movement speed from a start to a target value, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<U>(float from, float to, float speed, in U updater)
            where U : struct, IUpdater
        {
            var start = GetUnscaledStart();
            return UnscaledTween(from, to, speed, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled time tween task driven by movement speed using a delegate-based updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<T, E>(float from, float to, float speed, T args, Action<T, float> update, E ease, ref double start)
            where E : struct, IEase
        {
            var updater = Updater(args, update);
            return UnscaledTween(from, to, speed, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled time tween task driven by movement speed using a delegate-based updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<T, E>(float from, float to, float speed, T args, Action<T, float> update, E ease)
            where E : struct, IEase
        {
            var updater = Updater(args, update);
            var start = GetUnscaledStart();
            return UnscaledTween(from, to, speed, updater, ease, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled linear time tween task driven by movement speed using a delegate-based updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<T>(float from, float to, float speed, T args, Action<T, float> update, ref double start)
        {
            var updater = Updater(args, update);
            return UnscaledTween(from, to, speed, updater, Ease.None, ref start);
        }

        /// <summary>Creates a zero-allocation unscaled linear time tween task driven by movement speed using a delegate-based updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledTween<T>(float from, float to, float speed, T args, Action<T, float> update)
        {
            var updater = Updater(args, update);
            var start = GetUnscaledStart();
            return UnscaledTween(from, to, speed, updater, Ease.None, ref start);
        }

        // updater

        /// <summary>Defines a zero-allocation interface for executing tween value updates based on normalized time.</summary>
        public interface IUpdater
        {
            /// <summary>Executes the tween update logic for the current normalized time.</summary>
            void Update(float now);
        }

        readonly struct UpdaterImpl<T> : IUpdater
        {
            // fields

            readonly Action<T, float> action;
            readonly T args;

            // constructors

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal UpdaterImpl(T args, Action<T, float> action)
            {
                this.args = args;
                this.action = action;
            }

            // methods

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Update(float now) => this.action(this.args, now);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static UpdaterImpl<T> Updater<T>(T args, Action<T, float> action) => new UpdaterImpl<T>(args, action);

        // task
        static async Story.Task ImmediateTask<U>(U updater, float end)
            where U : struct, IUpdater
        {
            updater.Update(end);
            await Story.Void;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static Story.Task TweenTask<TS, U, E>(TS _, float interval, in U updater, E ease, ref double start)
            where TS : struct, ITimeSource
            where U : struct, IUpdater
            where E : struct, IEase
        {
            var stepper = new Stepper<TS>(interval, ref start);
            return IntervalTask(stepper, updater, ease);
        }

        // task
        static async Story.Task IntervalTask<TS, U, E>(Stepper<TS> stepper, U updater, E ease)
            where TS : struct, ITimeSource
            where U : struct, IUpdater
            where E : struct, IEase
        {
            Story.TaskCancelMode = Story.CancelMode.Drop;
            while (stepper.Step(updater, ease)) { await Story.Yield; }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public interface ITimeSource
        {
            double TimeAsDouble { get; }
            double DeltaTime { get; }
            bool IsSkip { get; }
        }

        internal readonly struct ScaledTime : ITimeSource
        {
            public double TimeAsDouble => Time.timeAsDouble;
            public double DeltaTime => Time.deltaTime;
            public bool IsSkip => false;
        }

        internal readonly struct UnscaledTime : ITimeSource
        {
            public double TimeAsDouble => Time.unscaledTimeAsDouble;
            public double DeltaTime => Time.unscaledDeltaTime;
            public bool IsSkip => false;
        }

        internal struct Stepper<TS>
            where TS : struct, ITimeSource
        {
            // fields

            double prev;
            double start;
            readonly float interval;
            float seek;

            // properties

            readonly float Now
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get { Dev.Assert(float.Epsilon < this.interval); return this.seek / this.interval; }
            }

            // constructors

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal Stepper(float interval, ref double start)
            {
                AdjustStart(ref start);
                this.prev = this.start = start;
                this.interval = interval;
                this.seek = 0f;
                start = this.start + interval;
            }

            // methods

            [MethodImpl(MethodImplOptions.NoInlining)] // インライン化禁止
            internal void Proceed()
            {
                if (default(TS).IsSkip)
                {
                    this.seek = this.interval;
                    return;
                }

                var timeAsDouble = default(TS).TimeAsDouble;
                var diff = timeAsDouble - this.prev;
                if (diff < 0)
                {
#if UNITY_EDITOR
                    if (timeAsDouble < this.start) { /*Dev.Log(string.Format(HiddenStoryTween.Messages.Warnings.TimeRewoundDelayedStart, diff));*/ }
                    else { Dev.LogWarning(string.Format(HiddenStoryTween.Messages.Warnings.TimeRewoundA, diff)); }
#endif
                    this.seek = -1f;
                    return;
                }

                double delta = default(TS).DeltaTime;
                if (delta * 1.25 < diff)
                {
                    diff -= delta;
                    Dev.LogWarning(string.Format(HiddenStoryTween.Messages.Warnings.SkippedUnexecutedFrames, diff));
                    this.start += diff;
                }
                this.prev = timeAsDouble;

                var seek = (float)(timeAsDouble - this.start);
#if UNITY_EDITOR
                if (seek < 0f) { Dev.LogWarning(string.Format(HiddenStoryTween.Messages.Warnings.TimeRewoundB, seek)); }
#endif
                this.seek = seek;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal bool Step<U, E>(in U updater, E ease)
                where U : struct, IUpdater
                where E : struct, IEase
            {
                Proceed();
                if (0f <= this.seek)
                {
                    if (this.interval <= this.seek)
                    {
                        updater.Update(ease.Calc(1f));
                        return false;
                    }
                    updater.Update(ease.Calc(Now));
                }
                return true;
            }

            internal static void AdjustStart(ref double start)
            {
                // Proceedでスキップされる start を補正する
                var timeAsDouble = default(TS).TimeAsDouble;
                var diff = timeAsDouble - start;
                double delta = default(TS).DeltaTime;
                if (diff <= delta * 1.25) { return; }
                Dev.LogWarning(string.Format(HiddenStoryTween.Messages.Warnings.AdjustedUnexecutedFrames, diff));
                start = timeAsDouble;
            }
        }

        /// <summary>Converts a structural tween plan into a zero-allocation task executed over a specific interval with easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Interval<C, M, T, E>(this Mover.Plan<C, M, T> plan, float interval, E ease, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
        {
            return plan.CreateTask(default(ScaledTime), new(interval, 0f), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation task executed over a specific interval with easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Interval<C, M, T, E>(this Mover.Plan<C, M, T> plan, float interval, E ease)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
        {
            var start = GetStart();
            return plan.CreateTask(default(ScaledTime), new(interval, 0f), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation linear task executed over a specific interval, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Interval<C, M, T>(this Mover.Plan<C, M, T> plan, float interval, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
        {
            var ease = Ease.None;
            return plan.CreateTask(default(ScaledTime), new(interval, 0f), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation linear task executed over a specific interval, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Interval<C, M, T>(this Mover.Plan<C, M, T> plan, float interval)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
        {
            var start = GetStart();
            var ease = Ease.None;
            return plan.CreateTask(default(ScaledTime), new(interval, 0f), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation task driven by movement speed and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Speed<C, M, T, E>(this Mover.Plan<C, M, T> plan, float speed, E ease, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
        {
            return plan.CreateTask(default(ScaledTime), new(0f, speed, true), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation task driven by movement speed and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Speed<C, M, T, E>(this Mover.Plan<C, M, T> plan, float speed, E ease)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
        {
            var start = GetStart();
            return plan.CreateTask(default(ScaledTime), new(0f, speed, true), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation linear task driven by movement speed, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Speed<C, M, T>(this Mover.Plan<C, M, T> plan, float speed, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
        {
            var ease = Ease.None;
            return plan.CreateTask(default(ScaledTime), new(0f, speed, true), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation linear task driven by movement speed, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Speed<C, M, T>(this Mover.Plan<C, M, T> plan, float speed)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
        {
            var start = GetStart();
            var ease = Ease.None;
            return plan.CreateTask(default(ScaledTime), new(0f, speed, true), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled time task executed over a specific interval with easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledInterval<C, M, T, E>(this Mover.Plan<C, M, T> plan, float interval, E ease, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
        {
            return plan.CreateTask(default(UnscaledTime), new(interval, 0f), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled time task executed over a specific interval with easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledInterval<C, M, T, E>(this Mover.Plan<C, M, T> plan, float interval, E ease)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
        {
            var start = GetUnscaledStart();
            return plan.CreateTask(default(UnscaledTime), new(interval, 0f), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled linear time task executed over a specific interval, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledInterval<C, M, T>(this Mover.Plan<C, M, T> plan, float interval, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
        {
            var ease = Ease.None;
            return plan.CreateTask(default(UnscaledTime), new(interval, 0f), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled linear time task executed over a specific interval, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledInterval<C, M, T>(this Mover.Plan<C, M, T> plan, float interval)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
        {
            var start = GetUnscaledStart();
            var ease = Ease.None;
            return plan.CreateTask(default(UnscaledTime), new(interval, 0f), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled time task driven by movement speed and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledSpeed<C, M, T, E>(this Mover.Plan<C, M, T> plan, float speed, E ease, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
        {
            return plan.CreateTask(default(UnscaledTime), new(0f, speed, true), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled time task driven by movement speed and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledSpeed<C, M, T, E>(this Mover.Plan<C, M, T> plan, float speed, E ease)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
        {
            var start = GetUnscaledStart();
            return plan.CreateTask(default(UnscaledTime), new(0f, speed, true), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled linear time task driven by movement speed, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledSpeed<C, M, T>(this Mover.Plan<C, M, T> plan, float speed, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
        {
            var ease = Ease.None;
            return plan.CreateTask(default(UnscaledTime), new(0f, speed, true), ease, ref start);
        }

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled linear time task driven by movement speed, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledSpeed<C, M, T>(this Mover.Plan<C, M, T> plan, float speed)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
        {
            var start = GetUnscaledStart();
            var ease = Ease.None;
            return plan.CreateTask(default(UnscaledTime), new(0f, speed, true), ease, ref start);
        }

        // /// <summary>Warmups the global pool capacity for the underlying state machine type associated with this tween.</summary>
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static void Warmup<C, M, T, E>(this Mover.Plan<C, M, T> plan, E ease, int count = 0)
        //     where C : struct, Mover.ICarrier<T>
        //     where M : struct, Mover.IMapper<T>
        //     where E : struct, IEase
        // {
        //     plan.CreateDummy(default(ScaledTime), ease).Warmup(count);
        // }

        // /// <summary>Warmups the global pool capacity for the underlying state machine type associated with this tween.</summary>
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static void Warmup<C, M, T>(this Mover.Plan<C, M, T> plan, int count = 0)
        //     where C : struct, Mover.ICarrier<T>
        //     where M : struct, Mover.IMapper<T>
        // {
        //     var ease = Ease.None;
        //     plan.CreateDummy(default(ScaledTime), ease).Warmup(count);
        // }

        // /// <summary>Warmups the global pool capacity for the underlying state machine type associated with this tween.</summary>
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static void UnscaledWarmup<C, M, T, E>(this Mover.Plan<C, M, T> plan, E ease, int count = 0)
        //     where C : struct, Mover.ICarrier<T>
        //     where M : struct, Mover.IMapper<T>
        //     where E : struct, IEase
        // {
        //     plan.CreateDummy(default(UnscaledTime), ease).Warmup(count);
        // }

        // /// <summary>Warmups the global pool capacity for the underlying state machine type associated with this tween.</summary>
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static void UnscaledWarmup<C, M, T>(this Mover.Plan<C, M, T> plan, int count = 0)
        //     where C : struct, Mover.ICarrier<T>
        //     where M : struct, Mover.IMapper<T>
        // {
        //     var ease = Ease.None;
        //     plan.CreateDummy(default(UnscaledTime), ease).Warmup(count);
        // }

#if STORY_NO_TIME_CACHE
#else

        /// <summary></summary>
        public static class Time
        {

            // statics

            /// <summary>The double precision time at the beginning of this frame. This is the time in seconds since the start of the game.</summary>
            public static double timeAsDouble;
            /// <summary>The double precision timeScale-independent time for this frame. This is the time in seconds since the start of the game.</summary>
            public static double unscaledTimeAsDouble;
            /// <summary>The interval in seconds from the last frame to the current one.</summary>
            public static float deltaTime;
            /// <summary>The timeScale-independent interval in seconds from the last frame to the current one.</summary>
            public static float unscaledDeltaTime;
            /// <summary>The total number of frames since the start of the game.</summary>
            public static int frameCount;

            // methods

            static void UpdateCache()
            {
                timeAsDouble = UnityEngine.Time.timeAsDouble;
                unscaledTimeAsDouble = UnityEngine.Time.unscaledTimeAsDouble;
                deltaTime = UnityEngine.Time.deltaTime;
                unscaledDeltaTime = UnityEngine.Time.unscaledDeltaTime;
                frameCount = UnityEngine.Time.frameCount;
            }

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
            static void RegisterTimeCache()
            {
                UpdateCache(); // 初期値

                var defaultLoop = PlayerLoop.GetCurrentPlayerLoop();
                var customLoop = new PlayerLoopSystem { type = typeof(Time), updateDelegate = Time.UpdateCache };

                if (PlayerLoopUtility.AppendToPhase<EarlyUpdate>(ref defaultLoop, customLoop)) { PlayerLoop.SetPlayerLoop(defaultLoop); }
                else { Dev.LogError(HiddenStoryTween.Messages.Exceptions.TimeCacheInjectionFailed); }
            }
        }

        static class PlayerLoopUtility
        {
            /// <summary>
            /// 指定したメインフェーズの「一番最後」にカスタムループを追加します。
            /// </summary>
            internal static bool AppendToPhase<TTargetPhase>(ref PlayerLoopSystem rootLoop, PlayerLoopSystem customLoop)
                where TTargetPhase : struct
            {
                if (rootLoop.subSystemList == null) return false;

                for (int i = 0; i < rootLoop.subSystemList.Length; i++)
                {
                    if (rootLoop.subSystemList[i].type == typeof(TTargetPhase))
                    {
                        var subSystems = rootLoop.subSystemList[i].subSystemList ?? new PlayerLoopSystem[0];
                        foreach (var subSystem in subSystems)
                        {
                            if (subSystem.type == customLoop.type)
                            {
                                // Dev.Log($"登録済み： {subSystem}");
                                return true;
                            }
                        }
                        var newSubSystems = new PlayerLoopSystem[subSystems.Length + 1];

                        // 既存のものをすべてコピー
                        System.Array.Copy(subSystems, 0, newSubSystems, 0, subSystems.Length);
                        // 最後尾にカスタムループを配置
                        newSubSystems[subSystems.Length] = customLoop;

                        rootLoop.subSystemList[i].subSystemList = newSubSystems;
                        return true;
                    }

                    if (AppendToPhase<TTargetPhase>(ref rootLoop.subSystemList[i], customLoop))
                    {
                        return true;
                    }
                }
                return false;
            }
        }
#endif
    }
}

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStoryTween
{
    using System.Runtime.CompilerServices;
    using UnityEngine;
    using HiddenPiece;

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static class Mover
    {
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public interface ICarrier<T>
        {
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            Component Component { get; }
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            Component Owner { get; }
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            T Current { get; }
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            void SetCurrent(T current);
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public interface ICarrierProperty<C, T>
        {
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            T Get(C component);
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            void Set(C component, T value);
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly struct Carrier<CS, T, CP> : ICarrier<T>
            where CS : Component
            where CP : struct, ICarrierProperty<CS, T>
        {
            // fields

            readonly CS self;
            readonly Component owner;

            // properties

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            Component ICarrier<T>.Component => this.self;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public Component Owner => this.owner;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public T Current => default(CP).Get(this.self);

            // constructors

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Carrier(CS self, Component owner) 
            { 
                this.self = self;
                this.owner = GetOwner(self, owner); 
            }

            // methods

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void SetCurrent(T value) => default(CP).Set(this.self, value);
        }

        /// <summary>Don't touch! Only for system.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static Component GetOwner(Component self, Component owner)
        {
            if (self == null) { return self; } // 自身が偽装nullなら偽装nullを返してタスク生成を失敗させる（タスク生成すらしないほうがいいが）
            if (owner is not null) { return owner; }
            if (self.TryGetComponent<Story.IOwner>(out var other)) { return (Component)other; }
            return self;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public interface IMapper<T>
        {
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            float GetLength(T to, T from);
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            T Lerp(T current, T to, T diff, float rt);
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            T Set(T current, T to);
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            (T, T) GetParam(T from, T to, bool isDelta);
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public interface IAxisFlag
        {
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            float GetSqDiff(float to, float from);
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            float Lerp(float current, float to, float diff, float rt);
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            float Set(float current, float to);
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly struct AxisUse : IAxisFlag
        {
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public float GetSqDiff(float to, float from)
            {
                var diff = to - from;
                return diff * diff;
            }

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public float Lerp(float current, float to, float diff, float rt) => to + diff * rt;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public float Set(float current, float to) => to;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly struct AxisIgnore : IAxisFlag
        {
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public float GetSqDiff(float to, float from) => 0f;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public float Lerp(float current, float to, float diff, float rt) => current;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public float Set(float current, float to) => current;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly struct TimeArg
        {
            // fields

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public readonly float Interval;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public readonly float Speed;
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public readonly bool IsSpeed;

            // constructors

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public TimeArg(float interval = 0f, float speed = 0f, bool isSpeed = false)
            {
                Dev.Assert(0f <= interval && 0f <= speed);
                this.Interval = interval;
                this.Speed = speed;
                this.IsSpeed = isSpeed;
            }
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly struct Plan<C, M, T>
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
        {
            // fields

            internal readonly C Carrier;
            internal readonly M Mapper;
            internal readonly T To;
            internal readonly bool IsDelta;

            // constructors

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal Plan(C carrier, bool isDelta, M mapper, T to)
            {
                this.Carrier = carrier;
                this.Mapper = mapper;
                this.To = to;
                this.IsDelta = isDelta;
            }
        }
        internal static float GetLength<C, M, T>(this in Plan<C, M, T> self)
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            => self.Mapper.GetLength(self.To, self.IsDelta ? default : self.Carrier.Current);
        internal static void SetEnd<C, M, T>(this in Plan<C, M, T> self)
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            => self.Carrier.SetCurrent(self.Mapper.Set(self.Carrier.Current, self.To));
        internal static (T, T) CreateParam<C, M, T>(this in Plan<C, M, T> self)
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            => self.Mapper.GetParam(self.Carrier.Current, self.To, self.IsDelta);
        internal static Story.Task CreateTask<C, M, T, TS, E>(this in Plan<C, M, T> self, in TS _, in TimeArg arg, E ease, ref double start)
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where TS : struct, StoryTween.ITimeSource
            where E : struct, StoryTween.IEase
            => Task(new Creator<TS, C, M, T>(self, arg, ref start), ease).SetOwner(self.Carrier.Owner);
        internal static Story.Task CreateDummy<C, M, T, TS, E>(this in Plan<C, M, T> self, in TS _, E ease)
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where TS : struct, StoryTween.ITimeSource
            where E : struct, StoryTween.IEase
            => Task(default(Creator<TS, C, M, T>), ease);

        // task
        static async Story.Task Task<TS, C, M, T, E>(Creator<TS, C, M, T> creator, E ease)
            where TS : struct, StoryTween.ITimeSource
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where E : struct, StoryTween.IEase
        {
            if (creator.IsImmediate)
            {
                creator.ApplyImmediate(ease.Calc(1f));
                return;
            }
            var updater = creator.CreateUpdater();
            if (!updater.IsValid) { return; }
            Story.TaskCancelMode = Story.CancelMode.Drop;
            while (updater.Step(ease)) { await Story.Yield; }
        }

        readonly struct Creator<TS, C, M, T>
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where TS : struct, StoryTween.ITimeSource
        {
            // fields

            readonly Plan<C, M, T> plan;
            readonly TimeArg timeArg;
            readonly double start;

            // constructors

            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる（インライン化するとeaseごとに生成されるので）
            internal Creator(in Plan<C, M, T> plan, in TimeArg timeArg, ref double start)
            {
                StoryTween.Stepper<TS>.AdjustStart(ref start);
                this.plan = plan;
                this.timeArg = timeArg;
                this.start = start;
                if (!this.timeArg.IsSpeed)
                {
                    start += this.timeArg.Interval;
                }
                else if (float.Epsilon < this.timeArg.Speed && plan.Carrier.Component != null)
                {
                    var length = plan.GetLength();
                    start += length / this.timeArg.Speed;
                }
            }

            // methods

            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる（インライン化するとeaseごとに生成されるので）
            internal Updater<TS, C, M, T> CreateUpdater()
            {
                // interval 確定
                var interval = this.timeArg.Interval;
                if (float.Epsilon < this.timeArg.Speed)
                {
                    var length = this.plan.GetLength();
                    interval = length / this.timeArg.Speed;

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
                    // 変化したら警告
                    if ((float.Epsilon < this.timeArg.Interval) && this.timeArg.Interval != interval) { Dev.LogWarning(HiddenStoryTween.Messages.Warnings.MovementDurationChanged); }
#endif
                }
                else if (this.timeArg.IsSpeed)
                {
                    // 速度が小さい場合はそのまま終了させる
                    return default;
                }

                // 生成
                var start = this.start;
                var stepper = new StoryTween.Stepper<TS>(interval, ref start);
                return new(stepper, this.plan);
            }

            // 間隔が小さい場合は終了地点で終了させる
            internal bool IsImmediate => !this.timeArg.IsSpeed && this.timeArg.Interval <= float.Epsilon;
            // 終了地点で終了させる
            internal void ApplyImmediate(float end)
            {
                var current = this.plan.Carrier.Current;
                var prm = this.plan.Mapper.GetParam(current, this.plan.To, this.plan.IsDelta);
                this.plan.Carrier.SetCurrent(this.plan.Mapper.Lerp(current, prm.Item1, prm.Item2, 1f - end));
            }
        }

        struct Updater<TS, C, M, T> : StoryTween.IUpdater
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where TS : struct, StoryTween.ITimeSource
        {
            // fields

            StoryTween.Stepper<TS> stepper;
            C carrier;
            readonly M mapper;
            readonly T to, diff;
            internal readonly bool IsValid;

            // constructors

            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            internal Updater(in StoryTween.Stepper<TS> stepper, Plan<C, M, T> plan)
            {
                this.stepper = stepper;
                this.carrier = plan.Carrier;
                this.mapper = plan.Mapper;
                var prm = plan.CreateParam();
                this.to = prm.Item1;
                this.diff = prm.Item2;
                this.IsValid = true;
            }

            // methods

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal bool Step<E>(E ease)
                where E : struct, StoryTween.IEase
                => this.stepper.Step(this, ease);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public void Update(float now)
                => this.carrier.SetCurrent(this.mapper.Lerp(this.carrier.Current, this.to, this.diff, 1f - now));
        }
    }
}
