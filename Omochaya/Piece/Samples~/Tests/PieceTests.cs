namespace OmochayaTests.PieceTests
{
    using System.Collections.Generic;
    using System.Text;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Omochaya;
    using Omochaya.HiddenPiece;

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

            var warmObj = Piece.Handle<CleanableBox>.Rent();
            warmObj.Get().Value = 500;
            var rawInstance = warmObj.Get();
            warmObj.Return();
            Assert.AreEqual(-1, rawInstance.Value, "Free時にCleanerの登録処理が実行されるべき");

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                using (var h = Piece.Handle<CleanableBox>.Rent())
                {
                    Assert.AreSame(rawInstance, h.Get());
                    h.Get().Value = 888;
                }
            }
            Utils.LogGCAlloc();
            Assert.AreEqual(-1, rawInstance.Value);
        }

        sealed class HandleableNode : Piece.IFullHandleable<HandleableNode>
        {
            HandleableNode Piece.IStockable<HandleableNode>.Next { get; set; }
            public int Age { get; set; }
            bool Piece.INode.IsValid(Piece.Id id) => id.Age == this.Age;
            void Piece.IUnsafeNode.UnsafeFree(int _) => this.UnsafeFree();
            void Piece.IResettable.Reset()
            {
                this.Value = 0;
                this.ResetCount++;
            }

            public int Value;
            public int ResetCount;
        }

        sealed class UnsafeHandleableNode : Piece.IStockable<UnsafeHandleableNode>, Piece.IUnsafeNode, Piece.IResettable
        {
            UnsafeHandleableNode Piece.IStockable<UnsafeHandleableNode>.Next { get; set; }
            void Piece.IUnsafeNode.UnsafeFree(int _) => this.UnsafeFree();
            void Piece.IResettable.Reset() => this.Value = 0;

            public int Value;
        }

        // ------------------------------------------------------------------------
        // IHandleable<T> 侵入型ストックハンドル・アンセーフハンドル・Cleaner・診断のテスト
        // ------------------------------------------------------------------------

        [Test]
        public void Handle_IHandleable実装クラスの型付きおよび型消去Handleで世代管理とResetが機能すること()
        {
            // 初回確保（JIT・静的初期化を先に済ませる）
            using (var warmup = Piece.Handle<HandleableNode>.Rent()) { } // ここで ResetCount = 1

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                // 1. 型付き Handle<HandleableNode>（Stock<T> 直接経路）
                var h1 = Piece.Handle<HandleableNode>.Rent();
                Assert.IsFalse(h1.IsEmpty);
                Assert.IsTrue(h1.IsValid);

                var node = h1.Get();
                node.Value = 123;
                h1.Dispose();

                Assert.IsFalse(h1.IsValid, "Dispose後は世代が進み旧Handleは無効になるべき");
                Assert.AreEqual(0, node.Value, "IResettable.Resetにより返却時に値がクリアされるべき");
                Assert.AreEqual(2, node.ResetCount);

                // 2. 型消去 Piece.Handle での再貸出・世代更新検証
                var h2 = Piece.Handle.Rent<HandleableNode>();
                Assert.IsTrue(h2.IsValid);
                Assert.IsFalse(h1.IsValid, "同一インスタンスが再貸出されても旧Handleは有効化してはいけない");
                Assert.AreSame(node, h2.Get<HandleableNode>());
                h2.Get<HandleableNode>().Value = 456;
                h2.Return();

                Assert.IsFalse(h2.IsValid);
                Assert.AreEqual(0, node.Value);
                Assert.AreEqual(3, node.ResetCount);
            }
            Utils.LogGCAlloc();
        }

        [Test]
        public void UnsafePool_および各種UnsafeHandleがアロケーションなしで再利用できること()
        {
            // 初回確保（JIT・プール拡張を先に済ませる）
            var warmupIndex = Piece.UnsafePool<int>.Shared.Alloc();
            Piece.UnsafePool<int>.Shared.UnsafeFree(warmupIndex);
            using (Piece.UnsafeHandle<UnsafeHandleableNode>.Rent()) { }
            using (Piece.UnsafeHandle.Rent<UnsafeHandleableNode>()) { }
            using (Piece.Ref.UnsafeHandle<Vector3>.Alloc()) { }
            using (Piece.Ref.UnsafeHandle.Alloc<Vector3>()) { }

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                // 1. UnsafePool<T>
                var pool = Piece.UnsafePool<int>.Shared;
                var idx = pool.Alloc();
                pool.UnsafeGet(idx) = 777;
                Assert.AreEqual(777, pool.UnsafeGet(idx));
                pool.UnsafeFree(idx);
                Assert.AreEqual(0, pool.UnsafeGet(idx), "UnsafeFree後はdefaultクリアされるべき");

                // 2. クラス用 UnsafeHandle<T> / 型消去 UnsafeHandle
                using (var uh = Piece.UnsafeHandle<UnsafeHandleableNode>.Rent())
                {
                    Assert.IsFalse(uh.IsEmpty);
                    uh.Get().Value = 99;
                }
                using (var rawUh = Piece.UnsafeHandle.Rent<UnsafeHandleableNode>())
                {
                    Assert.IsFalse(rawUh.IsEmpty);
                    Assert.AreEqual(0, rawUh.Get<UnsafeHandleableNode>().Value, "返却時のResetにより0に戻っているべき");
                }

                // 3. 値型用 Ref.UnsafeHandle<T> / 型消去 Ref.UnsafeHandle
                using (var rUh = Piece.Ref.UnsafeHandle<Vector3>.Alloc())
                {
                    Assert.IsFalse(rUh.IsEmpty);
                    rUh.Get() = new Vector3(1f, 2f, 3f);
                    Assert.AreEqual(new Vector3(1f, 2f, 3f), rUh.Get());
                }
                using (var rawRUh = Piece.Ref.UnsafeHandle.Alloc<Vector3>())
                {
                    Assert.IsFalse(rawRUh.IsEmpty);
                    Assert.AreEqual(Vector3.zero, rawRUh.Get<Vector3>(), "再利用時はdefaultクリアされているべき");
                }
            }
            Utils.LogGCAlloc();
        }

        [Test]
        public void Cleaner_組み込みコレクションとStringBuilderが返却時に自動クリアされること()
        {
            using (var listHandle = Piece.Handle<List<int>>.Rent())
            {
                listHandle.Get().Add(10);
                listHandle.Get().Add(20);
            }
            using (var listHandle2 = Piece.Handle<List<int>>.Rent())
            {
                Assert.AreEqual(0, listHandle2.Get().Count, "IList実装クラスは返却時に自動Clearされるべき");
            }

            using (var dictHandle = Piece.Handle<Dictionary<string, int>>.Rent())
            {
                dictHandle.Get()["key"] = 1;
            }
            using (var dictHandle2 = Piece.Handle<Dictionary<string, int>>.Rent())
            {
                Assert.AreEqual(0, dictHandle2.Get().Count, "IDictionary実装クラスは返却時に自動Clearされるべき");
            }

            using (var sbHandle = Piece.Handle<StringBuilder>.Rent())
            {
                sbHandle.Get().Append("Hello");
            }
            using (var sbHandle2 = Piece.Handle<StringBuilder>.Rent())
            {
                Assert.AreEqual(0, sbHandle2.Get().Length, "StringBuilderは返却時に自動Clearされるべき");
            }
        }

        [Test]
        public void Pool_RebornとGetMetaおよびDumpによるリーク検出が機能すること()
        {
            var pool = Piece.Pool<int>.Shared;
            var id = pool.Alloc();
            try
            {
                pool.Get(id) = 555;
                var initialAge = pool.GetMeta(id).Age;
                Assert.AreEqual(id.Age, initialAge);

                // Reborn で世代を進めると旧 ID は無効化され、新 ID で同じスロット値を引き継げること
                pool.Reborn(id);
                Assert.IsFalse(pool.IsValid(id), "Reborn後は旧IDが無効になるべき");

                var rebornId = pool.UnsafeGetId(id.Index);
                Assert.IsTrue(pool.IsValid(rebornId));
                Assert.AreNotEqual(initialAge, rebornId.Age);
                Assert.AreEqual(555, pool.Get(rebornId));
                id = rebornId;

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
                // 未解放要素がある状態で Dump(forLeak: true) を呼ぶと警告ログが出力されること
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(".*Leaked !!!.*"));
                Piece.Dump(forLeak: true);
#endif
            }
            finally
            {
                pool.Free(id);
            }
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
            var h = Piece.Handle<CleanableBox>.Rent();
            h.Get().Value = 10;
            var instance = h.Get();
            h.Return();
            Assert.AreEqual(-99, instance.Value);
        }
#endif
    }
}