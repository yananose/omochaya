// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryBand.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Implements the execution band structures and dense pointer arrays that group, 
//   prioritize, and systematically compact active task nodes during the framework update.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStory
{
    // interfaces

    interface IStoryTop
    {
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        int Index { get; set; }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        bool CheckInvalid();
    }

    // inner classes

    struct AutoTop : IStoryTop
    {
        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int Index { get; set; }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly bool CheckInvalid() => Index < 0;
    }

    struct ManualTop : IStoryTop
    {
        // fields

        internal Story.Task Caller;

        // for itop

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public int Index { get; set; }

        /// <summary>Don't touch! Only for system.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public readonly bool CheckInvalid()
        {
            var topIndex = Index;
            if (topIndex < 0) { return true; }

            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            ref var info = ref pool.UnsafeGet(topIndex);
            if (!info.WillCancel) // まずなによりもキャンセル予約されてないこと
            {
                if (info.IsPinned) { return false; } // ピン留めされていたら残す

                var id = Caller.Id;
                var age = id.Age;
                if (age == 0) // Caller.IsEmpty
                {
                    // 呼出タスクなし：オーナーが設定されており、かつ有効なら残す
                    if (info.IsValidOwnerForManual) { return false; }
                }
                else
                {
                    // 呼出タスクあり：呼出タスクが有効で、かつオーナーも無効になっていなければ残す
                    var index = id.Index;
                    if ((uint)index < pool.Length && pool.UnsafeGetSlot(index).Meta.Age == age &&
                        info.IsSafeOwnerForManual) { return false; }
                }
            }
/*
手動タスク（ManualTop）の生存・破棄判定表
| IsPinned | Owner    | Caller    | 判定結果
|----------|----------|-----------|--------
| true     | なんでも  | なんでも    | 生存（Keep() 時）
| false    | 未設定    | 未設定      | 死亡（放置タスクの自動回収）
| false    | 破棄済み  | なんでも    | 死亡
| false    | なんでも  | 終了済み    | 死亡
| false    | 未設定    | 有効        | 生存（By(caller) 時。Ownerは解除されない。その需要はないハズ）
| false    | 生存      | 未設定      | 生存（At(owner) 時。Callerは解除される）
| false    | 生存      | 有効       | 生存（SetOwner(owner)時。Callerは解除されない）
*/
            // 消えるべきものが消えるだけ。必要経費。生き残っても自動バンドに移動するので再チェックはされない
            StoryManager.Shared.UnsafeCancelManualChain(topIndex);

            return true;
        }
    }

    struct StoryBand<T>
        where T : struct, IStoryTop
    {
        // inner classes

        // fields
        T[] tops;
        int count;
        int type;

        // overrides

        internal ref T this[int index] => ref this.tops[index];

        // properties

        internal readonly bool IsValid => this.tops != null;

        internal readonly int Count => this.count;

        internal readonly int Type => this.type;

        // constructors

        internal StoryBand(int type)
        {
            this.tops = null;
            this.count = 0;
            this.type = type;
        }

        // methods

        internal void Expand(int count) => Piece.Pool.Expand(ref this.tops, count);

        internal int Add(int index)
        {
            var count = this.count;
            if (this.tops == null) { Piece.Pool.Expand(ref this.tops, 32); }
            else if (0 < count && this.tops[count - 1].Index == -1) { count--; } // 最後が空いてたら入れる（頻度次第だが後で詰め直すよりここで判定したほうがマシなはず）
            else if (count == this.tops.Length) { Piece.Pool.Expand(ref this.tops, count * 2); }
            this.tops[count] = new T { Index = index };
            this.count = count + 1;
            return count | this.type;
        }

        internal readonly ref T Get(int offset) => ref this.tops[offset & ~StoryManager.BAND_TYPE_MASK];

        internal void Compact()
        {
            // 最初の隙間
            var rawOffset = 0;
            var end = Count;
            while (rawOffset < end)
            {
                if (this.tops[rawOffset].CheckInvalid()) { break; }
                rawOffset++;
            }

            // 詰める
            var pool = Piece.Pool<TaskInfo, TaskInfo2>.Shared;
            for (var i=rawOffset+1; i<end; ++i)
            {
                var top = this.tops[i];
                var index = top.Index;
                if (top.CheckInvalid()) { continue; }
                pool.UnsafeGet(index).Offset = rawOffset | Type;
                this.tops[rawOffset++] = top;
            }

            // ManualBand でタスクが追加される可能性がある（配列拡張もあり得るが情報の受け渡しはうまく行ってるはず）
            for (var i=end; i<Count; ++i)
            {
                var top = this.tops[i];
                var index = top.Index;
                if (index < 0) { continue; } // 新規追加タスクのチェックは次回行うが、即時解放されていた場合のチェックは行う
                pool.UnsafeGet(index).Offset = rawOffset | Type;
                this.tops[rawOffset++] = top;
            }

            this.count = rawOffset;
        }
    }
}
