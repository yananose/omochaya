namespace OmochayaTests.PieceTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using Omochaya;

    public class PieceTests : PieceTestBase
    {
        sealed class StockNode : Piece.IStockable<StockNode>, Piece.IResettable
        {
            public StockNode Next { get; set; }
            public int Value;
            public void Reset() => this.Value = 0;
        }

        sealed class CleanableBox
        {
            public int Value;
        }

        struct RefStructData
        {
            public string Text;
            public int Number;
        }

        [Test]
        public void Pool_境界値での配列拡張と世代管理が正しく機能すること()
        {
            var pool = Piece.Pool<int>.Shared;
            pool.Expand(8);

            var ids = new List<Piece.Id>();
            for (int i = 0; i < 8; i++)
            {
                var id = pool.Alloc();
                pool.Get(id) = i * 10;
                ids.Add(id);
            }

            Piece.Id extraId = default;
            Assert.DoesNotThrow(() => extraId = pool.Alloc(), "限界値での追加割り当てが例外なく成功すること");

            // 解放後の世代(Age)無効化検証
            var firstId = ids[0];
            pool.Free(firstId);
            Assert.IsFalse(pool.IsValid(firstId), "解放されたIDは無効になるべき");

            var reallocatedId = pool.Alloc();
            Assert.AreEqual(firstId.Index, reallocatedId.Index, "空きスロットが再利用されるべき");
            Assert.IsFalse(pool.IsValid(firstId), "再利用後も旧世代のIDは無効のままであるべき");
            Assert.IsTrue(pool.IsValid(reallocatedId));

            pool.Free(reallocatedId);
            for (int i = 1; i < ids.Count; i++) { pool.Free(ids[i]); }
            if (extraId.IsValid) { pool.Free(extraId); }
        }

        [Test]
        public void Pool_HotCool分離プールと定常ゼロアロケーションが機能すること()
        {
            var pool = Piece.Pool<int, float>.Shared;
            pool.Expand(4);

            // ウォームアップ（初回JIT除外）
            var warm = pool.Alloc();
            pool.Get(warm) = 1;
            pool.Get2(warm) = 1.5f;
            pool.Free(warm);

            int hotVal = 0;
            float coolVal = 0f;

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                var id = pool.Alloc();
                pool.Get(id) = 42;
                pool.Get2(id) = 3.5f;
                hotVal = pool.Get(id);
                coolVal = pool.Get2(id);
                pool.Free(id);
            }
            Utils.LogGCAlloc();

            Assert.AreEqual(42, hotVal);
            Assert.AreEqual(3.5f, coolVal);
        }

        [Test]
        public void Stock_貸出と返却でResetが実行され定常ゼロアロケーションで再利用されること()
        {
            var first = Piece.Stock<StockNode>.Rent();
            first.Value = 99;
            Piece.Stock<StockNode>.Return(first);
            Assert.AreEqual(0, first.Value, "Return時にIResettable.Resetが呼ばれるべき");

            StockNode reused = null;
            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                reused = Piece.Stock<StockNode>.Rent();
                reused.Value = 123;
                Piece.Stock<StockNode>.Return(reused);
            }
            Utils.LogGCAlloc();

            Assert.AreSame(first, reused, "ストックされた同一インスタンスが再利用されるべき");
            Assert.AreEqual(0, reused.Value);
        }

        [Test]
        public void Handle_参照を含む構造体とCleaner登録済みクラスの再利用が正しく機能すること()
        {
            // 1. 参照を含む構造体 (Piece.Ref.Handle<T>)
            var warmRef = Piece.Ref.Handle<RefStructData>.Alloc();
            warmRef.Get() = new RefStructData { Text = "init", Number = 1 };
            warmRef.Free();

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                using (var h = Piece.Ref.Handle<RefStructData>.Alloc())
                {
                    h.Get().Text = "hello";
                    h.Get().Number = 7;
                    Assert.AreEqual("hello", h.Get().Text);
                    Assert.AreEqual(7, h.Get().Number);
                }
            }
            Utils.LogGCAlloc();

            // 2. クラスインスタンス + Cleaner<T>
            Piece.Cleaner<CleanableBox>.Register(static b => b.Value = -1);

            var warmObj = Piece.Handle<CleanableBox>.Alloc();
            warmObj.Get().Value = 500;
            var rawInstance = warmObj.Get();
            warmObj.Free();
            Assert.AreEqual(-1, rawInstance.Value, "Free時にCleanerの登録処理が実行されるべき");

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                using (var h = Piece.Handle<CleanableBox>.Alloc())
                {
                    Assert.AreSame(rawInstance, h.Get());
                    h.Get().Value = 888;
                }
            }
            Utils.LogGCAlloc();
            Assert.AreEqual(-1, rawInstance.Value);
        }

#if UNITY_EDITOR
        [Test]
        public void DomainReloadResetter_リセット後もCleaner設定が維持されPoolは再初期化されること()
        {
            Piece.Cleaner<CleanableBox>.Register(static b => b.Value = -99);

            var pool = Piece.Pool<int>.Shared;
            var id = pool.Alloc();
            Assert.IsTrue(pool.IsValid(id));

            Piece.DomainReloadResetter.ResetAll();

            // リセット後は新しい Pool インスタンスになっているため旧 ID は無効
            Assert.IsFalse(Piece.Pool<int>.Shared.IsValid(id));

            // Cleaner の登録は維持されていること
            var h = Piece.Handle<CleanableBox>.Alloc();
            h.Get().Value = 10;
            var instance = h.Get();
            h.Free();
            Assert.AreEqual(-99, instance.Value);
        }
#endif
    }
}