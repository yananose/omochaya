// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryWarmup.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Provides scoped initialization mechanisms and extension methods to safely pre-allocate 
//   state machine pool capacities, avoiding runtime expansion overhead.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace Omochaya
{
    using System.Runtime.CompilerServices;
    using HiddenPiece;
    using HiddenStory;

    public static partial class Story
    {
        /// <summary>Enters a disposable warmup scope to safely pre-allocate pool capacities for tasks initialized within the block.</summary>
        public static StoryWarmupper WarmupMode() => new();

        /// <summary>Configures and expands the capacity of the global task pools.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Warmup(int count) => StoryManager.Shared.Custom(DEFAULT_BAND_COUNT, count);

        /// <summary>Warmups the global pool capacity for the underlying state machine type associated with this task.</summary>
        public static void Warmup(this Task self, int count = 0)
        {
            if (StoryWarmupper.IsValid)
            {
                Dev.RuntimeAssert(!self.IsValid, string.Format(HiddenStory.Messages.Exceptions.CannotWarmupAllocatedPool, self));
                StoryWarmupper.Shared.Warmup(count);
            }
            else
            {
                ref var info = ref self.Info();
                Dev.RuntimeAssert(info.IsValid, HiddenStory.Messages.Exceptions.MustWarmupInBlock);
                Dev.LogWarning(string.Format(HiddenStory.Messages.Warnings.ResizingAllocatedPool, self));
                info.Warmup(count);
            }
        }

        /// <summary>Warms up the global pool capacity for the underlying state machine type associated with this result-returning task.</summary>
        public static void Warmup<R>(this Task<R> self, int count = 0) => self.Raw.Warmup(count);
    }
}

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStory
{
    using System;
    using System.Runtime.CompilerServices;
    using HiddenPiece;

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public class StoryWarmupper : IDisposable
    {
        // statics
        static StoryWarmupper shared;
#if UNITY_EDITOR
        static StoryWarmupper() => Piece.DomainReloadResetter.Register(static () => shared = null);
#endif
        internal static StoryWarmupper Shared => shared;
        internal static bool IsValid => shared != null;
        // fields
        Piece.PoolCore pool;
        Type type;
        internal StoryWarmupper Parent;

        // constructs
        internal StoryWarmupper()
        {
            Parent = shared;
            shared = this;
        }

        // methods

        void IDisposable.Dispose()
        {
            Dev.Assert(this == shared, Messages.Exceptions.MustDisposeInnerWarmupperFirst);
            shared = this.Parent;
        }

        internal void Setup<S>() where S : struct, IAsyncStateMachine
        {
            Dev.Assert(this.pool == null, string.Format(Messages.Exceptions.MustWarmupImmediately, this.type));
            this.type = typeof(S);
            if (RuntimeHelpers.IsReferenceOrContainsReferences<S>())
            {
                Dev.Log(Messages.DebugInfo.WarmupSkippedForRefStateMachine);
                return;
            }
            this.pool = StateMachine.Pool<S>.Shared;
        }

        internal void Warmup(int count)
        {
            if (this.pool == null)
            {
                Dev.Assert(this.type != null, Messages.Exceptions.MustSpecifyTaskInWarmupMode);
                this.type = null;
            }
            else
            {
                if (this.pool.IsValid) { Dev.LogWarning(string.Format(Messages.Warnings.IgnoredWarmupForAllocatedPool, this.type)); }
                else { this.pool.Expand(count); }
                this.pool = null;
                this.type = null;
            }
        }
    }
}
