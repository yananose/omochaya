// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryTaskWarmup.cs" company="Omochaya">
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
    using HiddenStory;

    public static partial class Story
    {
        /// <summary>Enters a disposable warmup scope to safely pre-allocate pool capacities for tasks initialized within the block.</summary>
        public static TaskWarmupper WarmupMode() => TaskWarmup.Create();

        /// <summary>Configures and expands the capacity of the global task pools.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Warmup(int count) => TaskManager.Shared.Custom(DEFAULT_BAND_COUNT, count);

        /// <summary>Warmups the global pool capacity for the underlying state machine type associated with this task.</summary>
        public static void Warmup(this Task self, int count = 0)
        {
            if (TaskWarmup.IsValid)
            {
                Dev.RuntimeAssert(!self.IsValid, string.Format(Messages.Exceptions.CannotWarmupAllocatedPool, self));
                TaskWarmup.Shared.Warmup(count);
            }
            else
            {
                ref var info = ref self.Info();
                Dev.RuntimeAssert(info.IsValid, Messages.Exceptions.MustWarmupInBlock);
                Dev.LogWarning(string.Format(Messages.Warnings.ResizingAllocatedPool, self));
                info.Warmup(count);
            }
        }

        /// <summary></summary>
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

    static class TaskWarmup
    {
        static TaskWarmupper shared;

        internal static TaskWarmupper Shared => TaskWarmup.shared;

        internal static bool IsValid => TaskWarmup.shared != null;

        internal static TaskWarmupper Create()
        {
            var ret = new TaskWarmupper();
            ret.Parent = TaskWarmup.shared;
            TaskWarmup.shared = ret;
            return ret;
        }

        internal static void Destroy(this TaskWarmupper self)
        {
            Dev.Assert(TaskWarmup.shared == self);
            if (self != null) { TaskWarmup.shared = self.Parent; }
        }
    }

    /// <summary>Don't touch! Only for system.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public class TaskWarmupper : IDisposable
    {
        // fields
        Piece.PoolCore pool;
        Type type;
        internal TaskWarmupper Parent;

        // methods

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public void Dispose() => this.Destroy();

        internal void Setup<S>() where S : struct, IAsyncStateMachine
        {
            Dev.Assert(this.pool == null, string.Format(Messages.Exceptions.MustWarmupImmediately, this.type));
            this.type = typeof(S);
            if (RuntimeHelpers.IsReferenceOrContainsReferences<S>())
            {
                Dev.LogWarning("ステートマシンに参照が含まれるためStockで管理します。事前確保は行いません");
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
