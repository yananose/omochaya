// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryTween.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
// Defines the core zero-allocation tweening engine, managing task scheduling, time steppers, and structural execution plans.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.omochaya.story.tween.Tests")]

namespace Omochaya
{
    using System;
    using System.Runtime.CompilerServices;
    using HiddenStoryTween;
#if OMOCHAYA_STORY_NO_TIME_CACHE
    using Time = UnityEngine.Time;
#else
    using Time = Story.Time;
#endif

    /// <summary>Provides a zero-allocation, struct-based tweening engine built on top of <see cref="Story"/>.</summary>
    public static partial class StoryTween
    {
        /// <summary>Retrieves the current scaled time as a double-precision starting point for tween operations.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double GetStart() => Time.timeAsDouble;

        /// <summary>Retrieves the current unscaled time as a double-precision starting point for tween operations.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double GetUnscaledStart() => Time.unscaledTimeAsDouble;

        /// <summary>Defines a zero-allocation interface for executing tween value updates based on normalized time.</summary>
        public interface IUpdater
        {
            /// <summary>Executes the tween update logic for the current normalized time.</summary>
            void Update(float now);
        }

// ==================================
// === 直接 Updater を指定するタイプ ===
// ==================================

        // 【interval】

        /// <summary>Creates a zero-allocation tween task executed over a specific interval with a structural updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<U, E>(float interval, in U updater, E ease, ref double start)
            where U : struct, IUpdater
            where E : struct, IEase
            => General.CreateTask(default(ScaledTime), interval, updater, ease, ref start);

        /// <summary>Creates a zero-allocation tween task executed over a specific interval with a structural updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<U, E>(float interval, in U updater, E ease)
            where U : struct, IUpdater
            where E : struct, IEase
            => General.CreateTask(default(ScaledTime), interval, updater, ease);

        /// <summary>Creates a zero-allocation linear tween task executed over a specific interval with a structural updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<U>(float interval, in U updater, ref double start)
            where U : struct, IUpdater
            => General.CreateTask(default(ScaledTime), interval, updater, Ease.None, ref start);

        /// <summary>Creates a zero-allocation linear tween task executed over a specific interval with a structural updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<U>(float interval, in U updater)
            where U : struct, IUpdater
            => General.CreateTask(default(ScaledTime), interval, updater, Ease.None);

        /// <summary>Creates a zero-allocation tween task executed over a specific interval using a delegate-based updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<T, E>(float interval, T args, Action<T, float> update, E ease, ref double start)
            where E : struct, IEase
            => General.CreateTask(default(ScaledTime), interval, new UpdaterImpl<T>(args, update), ease, ref start);

        /// <summary>Creates a zero-allocation tween task executed over a specific interval using a delegate-based updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<T, E>(float interval, T args, Action<T, float> update, E ease)
            where E : struct, IEase
            => General.CreateTask(default(ScaledTime), interval, new UpdaterImpl<T>(args, update), ease);

        /// <summary>Creates a zero-allocation linear tween task executed over a specific interval using a delegate-based updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<T>(float interval, T args, Action<T, float> update, ref double start)
            => General.CreateTask(default(ScaledTime), interval, new UpdaterImpl<T>(args, update), Ease.None, ref start);

        /// <summary>Creates a zero-allocation linear tween task executed over a specific interval using a delegate-based updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<T>(float interval, T args, Action<T, float> update)
            => General.CreateTask(default(ScaledTime), interval, new UpdaterImpl<T>(args, update), Ease.None);

        // 【from/to/speed】

        /// <summary>Creates a zero-allocation tween task driven by movement speed from a start to a target value with easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<U, E>(float from, float to, float speed, in U updater, E ease, ref double start)
            where U : struct, IUpdater
            where E : struct, IEase
            => General.CreateTask(default(ScaledTime), from, to, speed, updater, ease, ref start);

        /// <summary>Creates a zero-allocation tween task driven by movement speed from a start to a target value with easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<U, E>(float from, float to, float speed, in U updater, E ease)
            where U : struct, IUpdater
            where E : struct, IEase
            => General.CreateTask(default(ScaledTime), from, to, speed, updater, ease);

        /// <summary>Creates a zero-allocation linear tween task driven by movement speed from a start to a target value, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<U>(float from, float to, float speed, in U updater, ref double start)
            where U : struct, IUpdater
            => General.CreateTask(default(ScaledTime), from, to, speed, updater, Ease.None, ref start);

        /// <summary>Creates a zero-allocation linear tween task driven by movement speed from a start to a target value, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<U>(float from, float to, float speed, in U updater)
            where U : struct, IUpdater
            => General.CreateTask(default(ScaledTime), from, to, speed, updater, Ease.None);

        /// <summary>Creates a zero-allocation tween task driven by movement speed using a delegate-based updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<T, E>(float from, float to, float speed, T args, Action<T, float> update, E ease, ref double start)
            where E : struct, IEase
            => General.CreateTask(default(ScaledTime), from, to, speed, new UpdaterImpl<T>(args, update), ease, ref start);

        /// <summary>Creates a zero-allocation tween task driven by movement speed using a delegate-based updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<T, E>(float from, float to, float speed, T args, Action<T, float> update, E ease)
            where E : struct, IEase
            => General.CreateTask(default(ScaledTime), from, to, speed, new UpdaterImpl<T>(args, update), ease);

        /// <summary>Creates a zero-allocation linear tween task driven by movement speed using a delegate-based updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<T>(float from, float to, float speed, T args, Action<T, float> update, ref double start)
            => General.CreateTask(default(ScaledTime), from, to, speed, new UpdaterImpl<T>(args, update), Ease.None, ref start);

        /// <summary>Creates a zero-allocation linear tween task driven by movement speed using a delegate-based updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Create<T>(float from, float to, float speed, T args, Action<T, float> update)
            => General.CreateTask(default(ScaledTime), from, to, speed, new UpdaterImpl<T>(args, update), Ease.None);

        // 【interval】

        /// <summary>Creates a zero-allocation unscaled time tween task executed over a specific interval with a structural updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<U, E>(float interval, in U updater, E ease, ref double start)
            where U : struct, IUpdater
            where E : struct, IEase
            => General.CreateTask(default(UnscaledTime), interval, updater, ease, ref start);

        /// <summary>Creates a zero-allocation unscaled time tween task executed over a specific interval with a structural updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<U, E>(float interval, in U updater, E ease)
            where U : struct, IUpdater
            where E : struct, IEase
            => General.CreateTask(default(UnscaledTime), interval, updater, ease);

        /// <summary>Creates a zero-allocation unscaled linear time tween task executed over a specific interval with a structural updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<U>(float interval, in U updater, ref double start)
            where U : struct, IUpdater
            => General.CreateTask(default(UnscaledTime), interval, updater, Ease.None, ref start);

        /// <summary>Creates a zero-allocation unscaled linear time tween task executed over a specific interval with a structural updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<U>(float interval, in U updater)
            where U : struct, IUpdater
            => General.CreateTask(default(UnscaledTime), interval, updater, Ease.None);

        /// <summary>Creates a zero-allocation unscaled time tween task executed over a specific interval using a delegate-based updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<T, E>(float interval, T args, Action<T, float> update, E ease, ref double start)
            where E : struct, IEase
            => General.CreateTask(default(UnscaledTime), interval, new UpdaterImpl<T>(args, update), ease, ref start);

        /// <summary>Creates a zero-allocation unscaled time tween task executed over a specific interval using a delegate-based updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<T, E>(float interval, T args, Action<T, float> update, E ease)
            where E : struct, IEase
            => General.CreateTask(default(UnscaledTime), interval, new UpdaterImpl<T>(args, update), ease);

        /// <summary>Creates a zero-allocation unscaled linear time tween task executed over a specific interval using a delegate-based updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<T>(float interval, T args, Action<T, float> update, ref double start)
            => General.CreateTask(default(UnscaledTime), interval, new UpdaterImpl<T>(args, update), Ease.None, ref start);

        /// <summary>Creates a zero-allocation unscaled linear time tween task executed over a specific interval using a delegate-based updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<T>(float interval, T args, Action<T, float> update)
            => General.CreateTask(default(UnscaledTime), interval, new UpdaterImpl<T>(args, update), Ease.None);

        // 【from/to/speed】

        /// <summary>Creates a zero-allocation unscaled time tween task driven by movement speed from a start to a target value with easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<U, E>(float from, float to, float speed, in U updater, E ease, ref double start)
            where U : struct, IUpdater
            where E : struct, IEase
            => General.CreateTask(default(UnscaledTime), from, to, speed, updater, ease, ref start);

        /// <summary>Creates a zero-allocation unscaled time tween task driven by movement speed from a start to a target value with easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<U, E>(float from, float to, float speed, in U updater, E ease)
            where U : struct, IUpdater
            where E : struct, IEase
            => General.CreateTask(default(UnscaledTime), from, to, speed, updater, ease);

        /// <summary>Creates a zero-allocation unscaled linear time tween task driven by movement speed from a start to a target value, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<U>(float from, float to, float speed, in U updater, ref double start)
            where U : struct, IUpdater
            => General.CreateTask(default(UnscaledTime), from, to, speed, updater, Ease.None, ref start);

        /// <summary>Creates a zero-allocation unscaled linear time tween task driven by movement speed from a start to a target value, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<U>(float from, float to, float speed, in U updater)
            where U : struct, IUpdater
            => General.CreateTask(default(UnscaledTime), from, to, speed, updater, Ease.None);

        /// <summary>Creates a zero-allocation unscaled time tween task driven by movement speed using a delegate-based updater and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<T, E>(float from, float to, float speed, T args, Action<T, float> update, E ease, ref double start)
            where E : struct, IEase
            => General.CreateTask(default(UnscaledTime), from, to, speed, new UpdaterImpl<T>(args, update), ease, ref start);

        /// <summary>Creates a zero-allocation unscaled time tween task driven by movement speed using a delegate-based updater and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<T, E>(float from, float to, float speed, T args, Action<T, float> update, E ease)
            where E : struct, IEase
            => General.CreateTask(default(UnscaledTime), from, to, speed, new UpdaterImpl<T>(args, update), ease);

        /// <summary>Creates a zero-allocation unscaled linear time tween task driven by movement speed using a delegate-based updater, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<T>(float from, float to, float speed, T args, Action<T, float> update, ref double start)
            => General.CreateTask(default(UnscaledTime), from, to, speed, new UpdaterImpl<T>(args, update), Ease.None, ref start);

        /// <summary>Creates a zero-allocation unscaled linear time tween task driven by movement speed using a delegate-based updater, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task CreateUnscaled<T>(float from, float to, float speed, T args, Action<T, float> update)
            => General.CreateTask(default(UnscaledTime), from, to, speed, new UpdaterImpl<T>(args, update), Ease.None);

// =============================================
// === コンポーネントの拡張メソッドで起動するタイプ ===
// =============================================

        /// <summary>Converts a structural tween plan into a zero-allocation task executed over a specific interval with easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Interval<C, M, T, E>(this Mover.Plan<C, M, T> plan, float interval, E ease, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
            => plan.CreateTask(default(ScaledTime), interval, float.NaN, ease, ref start);

        /// <summary>Converts a structural tween plan into a zero-allocation task executed over a specific interval with easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Interval<C, M, T, E>(this Mover.Plan<C, M, T> plan, float interval, E ease)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
            => plan.CreateTask(default(ScaledTime), interval, float.NaN, ease);

        /// <summary>Converts a structural tween plan into a zero-allocation linear task executed over a specific interval, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Interval<C, M, T>(this Mover.Plan<C, M, T> plan, float interval, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            => plan.CreateTask(default(ScaledTime), interval, float.NaN, Ease.None, ref start);

        /// <summary>Converts a structural tween plan into a zero-allocation linear task executed over a specific interval, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Interval<C, M, T>(this Mover.Plan<C, M, T> plan, float interval)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            => plan.CreateTask(default(ScaledTime), interval, float.NaN, Ease.None);

        /// <summary>Converts a structural tween plan into a zero-allocation task driven by movement speed and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Speed<C, M, T, E>(this Mover.Plan<C, M, T> plan, float speed, E ease, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
            => plan.CreateTask(default(ScaledTime), float.NaN, speed, ease, ref start);

        /// <summary>Converts a structural tween plan into a zero-allocation task driven by movement speed and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Speed<C, M, T, E>(this Mover.Plan<C, M, T> plan, float speed, E ease)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
            => plan.CreateTask(default(ScaledTime), float.NaN, speed, ease);

        /// <summary>Converts a structural tween plan into a zero-allocation linear task driven by movement speed, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Speed<C, M, T>(this Mover.Plan<C, M, T> plan, float speed, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            => plan.CreateTask(default(ScaledTime), float.NaN, speed, Ease.None, ref start);

        /// <summary>Converts a structural tween plan into a zero-allocation linear task driven by movement speed, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task Speed<C, M, T>(this Mover.Plan<C, M, T> plan, float speed)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            => plan.CreateTask(default(ScaledTime), float.NaN, speed, Ease.None);

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled time task executed over a specific interval with easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledInterval<C, M, T, E>(this Mover.Plan<C, M, T> plan, float interval, E ease, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
            => plan.CreateTask(default(UnscaledTime), interval, float.NaN, ease, ref start);

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled time task executed over a specific interval with easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledInterval<C, M, T, E>(this Mover.Plan<C, M, T> plan, float interval, E ease)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
            => plan.CreateTask(default(UnscaledTime), interval, float.NaN, ease);

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled linear time task executed over a specific interval, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledInterval<C, M, T>(this Mover.Plan<C, M, T> plan, float interval, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            => plan.CreateTask(default(UnscaledTime), interval, float.NaN, Ease.None, ref start);

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled linear time task executed over a specific interval, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledInterval<C, M, T>(this Mover.Plan<C, M, T> plan, float interval)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            => plan.CreateTask(default(UnscaledTime), interval, float.NaN, Ease.None);

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled time task driven by movement speed and easing, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledSpeed<C, M, T, E>(this Mover.Plan<C, M, T> plan, float speed, E ease, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
            => plan.CreateTask(default(UnscaledTime), float.NaN, speed, ease, ref start);

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled time task driven by movement speed and easing, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledSpeed<C, M, T, E>(this Mover.Plan<C, M, T> plan, float speed, E ease)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            where E : struct, IEase
            => plan.CreateTask(default(UnscaledTime), float.NaN, speed, ease);

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled linear time task driven by movement speed, starting at a designated time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledSpeed<C, M, T>(this Mover.Plan<C, M, T> plan, float speed, ref double start)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            => plan.CreateTask(default(UnscaledTime), float.NaN, speed, Ease.None, ref start);

        /// <summary>Converts a structural tween plan into a zero-allocation unscaled linear time task driven by movement speed, starting immediately.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Story.Task UnscaledSpeed<C, M, T>(this Mover.Plan<C, M, T> plan, float speed)
            where C : struct, Mover.ICarrier<T>
            where M : struct, Mover.IMapper<T>
            => plan.CreateTask(default(UnscaledTime), float.NaN, speed, Ease.None);
    }
}

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStoryTween
{
    using System;
    using System.Runtime.CompilerServices;
    using UnityEngine;
    using HiddenPiece;

    readonly struct UpdaterImpl<T> : StoryTween.IUpdater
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
        void StoryTween.IUpdater.Update(float now) => this.action(this.args, now);
    }

    static class General
    {
        // create task
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Story.Task CreateTask<TS, U, E>(TS _, float interval, in U updater, E ease, ref double start)
            where TS : struct, ITimeSource
            where U : struct, StoryTween.IUpdater
            where E : struct, StoryTween.IEase
        {
            Dev.Assert(0f <= interval);
            var request = start;
            start += interval;
            return IntervalTask<TS, U, E>(interval, request, updater, ease);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Story.Task CreateTask<TS, U, E>(TS _, float interval, in U updater, E ease)
            where TS : struct, ITimeSource
            where U : struct, StoryTween.IUpdater
            where E : struct, StoryTween.IEase
        {
            Dev.Assert(0f <= interval);
            return IntervalTask<TS, U, E>(interval, double.NaN, updater, ease);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Story.Task CreateTask<TS, U, E>(TS _, float from, float to, float speed, in U updater, E ease, ref double start)
            where TS : struct, ITimeSource
            where U : struct, StoryTween.IUpdater
            where E : struct, StoryTween.IEase
        {
            Dev.Assert(0f <= speed);
            var interval = General.CalcInterval(to - from, speed);
            var request = start;
            start += interval;
            return SpeedTask<TS, U, E>(interval, request, updater, ease, from, to);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Story.Task CreateTask<TS, U, E>(TS _, float from, float to, float speed, in U updater, E ease)
            where TS : struct, ITimeSource
            where U : struct, StoryTween.IUpdater
            where E : struct, StoryTween.IEase
        {
            Dev.Assert(0f <= speed);
            var interval = speed < float.Epsilon ? 0f : Mathf.Abs((to - from) / speed);
            return SpeedTask<TS, U, E>(interval, double.NaN, updater, ease, from, to);
        }

        // task
        static async Story.Task IntervalTask<TS, U, E>(float interval, double start, U updater, E ease)
            where TS : struct, ITimeSource
            where U : struct, StoryTween.IUpdater
            where E : struct, StoryTween.IEase
        {
            Story.TaskCancelMode = Story.CancelMode.Drop;
            if (interval <= float.Epsilon) { updater.Update(ease.Calc(1f)); } // interval = 0 : 即終了
            else
            {
                var stepper = new Stepper<TS>(interval, start);
                while (stepper.Step(ref updater, ease)) { await Story.Yield; }
            }
        }
        static async Story.Task SpeedTask<TS, U, E>(float interval, double start, U updater, E ease, float from, float to)
            where TS : struct, ITimeSource
            where U : struct, StoryTween.IUpdater
            where E : struct, StoryTween.IEase
        {
            Story.TaskCancelMode = Story.CancelMode.Drop;
            if (interval <= float.Epsilon) { updater.Update(Mathf.LerpUnclamped(from, to, ease.Calc(0f))); } // speed = 0 : 始まらない
            else
            {
                var stepper = new Stepper<TS>(interval, start);
                while (stepper.Step(ref updater, ease, from, to)) { await Story.Yield; }
            }
        }

        // utils
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float CalcInterval(float length, float speed)
        {
            var interval = length / speed;
            return float.IsFinite(interval) ? Mathf.Abs(interval) : 0f;
        }
    }

    interface ITimeSource
    {
        double TimeAsDouble { get; }
        double DeltaTime { get; }
        bool IsSkip { get; }
    }

    readonly struct ScaledTime : ITimeSource
    {
        double ITimeSource.TimeAsDouble => Time.timeAsDouble;
        double ITimeSource.DeltaTime => Time.deltaTime;
        bool ITimeSource.IsSkip => false;
    }

    readonly struct UnscaledTime : ITimeSource
    {
        double ITimeSource.TimeAsDouble => Time.unscaledTimeAsDouble;
        double ITimeSource.DeltaTime => Time.unscaledDeltaTime;
        bool ITimeSource.IsSkip => false;
    }

    struct Stepper<TS>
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
        internal Stepper(float interval, double start)
        {
            this.prev = default(TS).TimeAsDouble;
            this.start = double.IsNaN(start) ? this.prev : start;
            this.interval = interval;
            this.seek = 0f;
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
                if (timeAsDouble < this.start) { /*Dev.Log(Messages.Warnings.TimeRewoundDelayedStart, diff);*/ }
                else { Dev.LogWarning(Messages.Warnings.TimeRewound, diff); }
                this.seek = -1f;
                return;
            }

            double delta = default(TS).DeltaTime;
            if (delta * 1.25 < diff)
            {
                diff -= delta;
                Dev.LogWarning(Messages.Warnings.SkippedUnexecutedFrames, diff);
                this.start += diff;
            }

            this.prev = timeAsDouble;
            this.seek = (float)(timeAsDouble - this.start);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool TryStep(out float now, out bool completed)
        {
            Proceed();
            if (this.seek < 0f)
            {
                now = 0f;
                completed = false;
                return false;
            }

            if (this.interval <= this.seek)
            {
                now = 1f;
                completed = true;
                return true;
            }

            now = Now;
            completed = false;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool Step<U, E>(ref U updater, E ease)
            where U : struct, StoryTween.IUpdater
            where E : struct, StoryTween.IEase
        {
            if (TryStep(out var now, out var completed)) { updater.Update(ease.Calc(now)); }
            return !completed;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool Step<U, E>(ref U updater, E ease, float from, float to)
            where U : struct, StoryTween.IUpdater
            where E : struct, StoryTween.IEase
        {
            if (TryStep(out var now, out var completed)) { updater.Update(Mathf.LerpUnclamped(from, to, ease.Calc(now))); }
            return !completed;
        }
    }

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

            // properties

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            Component ICarrier<T>.Component => this.self;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            T ICarrier<T>.Current => default(CP).Get(this.self);

            // constructors

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Carrier(CS self) 
            { 
                this.self = self;
            }

            // methods

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            void ICarrier<T>.SetCurrent(T value) => default(CP).Set(this.self, value);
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
            float IAxisFlag.GetSqDiff(float to, float from)
            {
                var diff = to - from;
                return diff * diff;
            }

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            float IAxisFlag.Lerp(float current, float to, float diff, float rt) => to + diff * rt;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            float IAxisFlag.Set(float current, float to) => to;
        }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly struct AxisIgnore : IAxisFlag
        {
            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            float IAxisFlag.GetSqDiff(float to, float from) => 0f;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            float IAxisFlag.Lerp(float current, float to, float diff, float rt) => current;

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            float IAxisFlag.Set(float current, float to) => current;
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

        // create task
        internal static Story.Task CreateTask<C, M, T, TS, E>(this in Plan<C, M, T> plan, in TS _, float interval, float speed, E ease, ref double start)
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where TS : struct, ITimeSource
            where E : struct, StoryTween.IEase
        {
            Dev.Assert((float.IsNaN(speed) && 0f <= interval) || (float.IsNaN(interval) && 0f <= speed));
            if (plan.Carrier.Component == null) { interval = 0f; } // 復活はしないハズ
            else if (float.IsNaN(interval)) { interval = CalcInterval(plan, speed); }
            var request = start;
            start += interval;
            return CompTask<TS, C, M, T, E>(plan, interval, speed, request, ease);
        }

        internal static Story.Task CreateTask<C, M, T, TS, E>(this in Plan<C, M, T> plan, in TS _, float interval, float speed, E ease)
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where TS : struct, ITimeSource
            where E : struct, StoryTween.IEase
        {
            Dev.Assert((float.IsNaN(speed) && 0f <= interval) || (float.IsNaN(interval) && 0f <= speed));
            return CompTask<TS, C, M, T, E>(plan, interval, speed, double.NaN, ease);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static float CalcInterval<C, M, T>(in Plan<C, M, T> plan, float speed)
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            => General.CalcInterval(plan.GetLength(), speed);

        // task
        static async Story.Task CompTask<TS, C, M, T, E>(Plan<C, M, T> plan, float interval, float speed, double start, E ease)
            where TS : struct, ITimeSource
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where E : struct, StoryTween.IEase
        {
            // 無効
            if (plan.Carrier.Component == null) { return; }

            // interval 確定
            if (float.IsNaN(speed)) { }
            else
            {
                var origin = interval;
                interval = CalcInterval(plan, speed);
                if (!float.IsNaN(origin) && !Mathf.Approximately(origin, interval)) { Dev.LogWarning(Messages.Warnings.MovementDurationChanged); }
            }

            // 即反映
            if (interval <= float.Epsilon)
            {
                var current = plan.Carrier.Current;
                var prm = plan.Mapper.GetParam(current, plan.To, plan.IsDelta);
                var end = ease.Calc(float.IsNaN(speed) ? 1f : 0f); // interval = 0 : 即終了 / speed = 0 : 始まらない
                plan.Carrier.SetCurrent(plan.Mapper.Lerp(current, prm.Item1, prm.Item2, 1f - end));
                return;
            }

            // 開始
            Story.TaskCancelMode = Story.CancelMode.Drop;
            var stepper = new Stepper<TS>(interval, start);
            var updater = new Updater<TS, C, M, T>(stepper, plan);
            while (updater.Step(ease)) { await Story.Yield; }
        }

        struct Updater<TS, C, M, T> : StoryTween.IUpdater
            where C : struct, ICarrier<T>
            where M : struct, IMapper<T>
            where TS : struct, ITimeSource
        {
            // fields

            Stepper<TS> stepper;
            C carrier;
            readonly M mapper;
            readonly T to, diff;

            // constructors

            // [MethodImpl(MethodImplOptions.AggressiveInlining)] // コンパイラに任せる
            internal Updater(in Stepper<TS> stepper, Plan<C, M, T> plan)
            {
                this.stepper = stepper;
                this.carrier = plan.Carrier;
                this.mapper = plan.Mapper;
                var prm = plan.CreateParam();
                this.to = prm.Item1;
                this.diff = prm.Item2;
            }

            // methods

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal bool Step<E>(E ease)
                where E : struct, StoryTween.IEase
                => this.carrier.Component != null && // MoverはComponentを操作することが確定しているので偽装nullチェックとはいえ相対的には軽い。二重チェックになるのはもったいないけど。
                    this.stepper.Step(ref this, ease);

            /// <summary>Don't touch! Only for system.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            void StoryTween.IUpdater.Update(float now)
                => this.carrier.SetCurrent(this.mapper.Lerp(this.carrier.Current, this.to, this.diff, 1f - now));
        }
    }
}
