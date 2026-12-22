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

            string capturedText;
            int capturedNumber;

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                using (var h = Piece.Ref.Handle<RefStructData>.Alloc())
                {
                    h.Get().Text = "hello";
                    h.Get().Number = 7;
                    capturedText = h.Get().Text;
                    capturedNumber = h.Get().Number;
                }
            }
            Utils.LogGCAlloc();

            Assert.AreEqual("hello", capturedText);
            Assert.AreEqual(7, capturedNumber);

            // 2. クラスインスタンス + Cleaner<T>
            Piece.Cleaner<CleanableBox>.Register(static b => b.Value = -1);

            var warmObj = Piece.Handle<CleanableBox>.Rent();
            warmObj.Get().Value = 500;
            var rawInstance = warmObj.Get();
            warmObj.Return();
            Assert.AreEqual(-1, rawInstance.Value, "Free時にCleanerの登録処理が実行されるべき");

            CleanableBox rentedObj;
            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                using (var h = Piece.Handle<CleanableBox>.Rent())
                {
                    rentedObj = h.Get();
                    rentedObj.Value = 888;
                }
            }
            Utils.LogGCAlloc();

            Assert.AreSame(rawInstance, rentedObj);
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
            using (var warmup = Piece.Handle<HandleableNode>.Rent()) { } // ここで ResetCount = 1

            bool h1Empty, h1ValidBefore, h1ValidAfterDispose, h1ValidAfterReuse;
            bool h2ValidBefore, h2ValidAfterReturn;
            HandleableNode node, reusedNode;
            int valueAfterH1, resetAfterH1, valueAfterH2, resetAfterH2;

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                // 1. 型付き Handle<HandleableNode>（Stock<T> 直接経路）
                var h1 = Piece.Handle<HandleableNode>.Rent();
                h1Empty = h1.IsEmpty;
                h1ValidBefore = h1.IsValid;

                node = h1.Get();
                node.Value = 123;
                h1.Dispose();

                h1ValidAfterDispose = h1.IsValid;
                valueAfterH1 = node.Value;
                resetAfterH1 = node.ResetCount;

                // 2. 型消去 Piece.Handle での再貸出・世代更新検証
                var h2 = Piece.Handle.Rent<HandleableNode>();
                h2ValidBefore = h2.IsValid;
                h1ValidAfterReuse = h1.IsValid;
                reusedNode = h2.Get<HandleableNode>();
                reusedNode.Value = 456;
                h2.Return();

                h2ValidAfterReturn = h2.IsValid;
                valueAfterH2 = node.Value;
                resetAfterH2 = node.ResetCount;
            }
            Utils.LogGCAlloc();

            Assert.IsFalse(h1Empty);
            Assert.IsTrue(h1ValidBefore);
            Assert.IsFalse(h1ValidAfterDispose, "Dispose後は世代が進み旧Handleは無効になるべき");
            Assert.AreEqual(0, valueAfterH1, "IResettable.Resetにより返却時に値がクリアされるべき");
            Assert.AreEqual(2, resetAfterH1);

            Assert.IsTrue(h2ValidBefore);
            Assert.IsFalse(h1ValidAfterReuse, "同一インスタンスが再貸出されても旧Handleは有効化してはいけない");
            Assert.AreSame(node, reusedNode);
            Assert.IsFalse(h2ValidAfterReturn);
            Assert.AreEqual(0, valueAfterH2);
            Assert.AreEqual(3, resetAfterH2);
        }

        [Test]
        public void UnsafePool_および各種UnsafeHandleがアロケーションなしで再利用できること()
        {
            var warmupIndex = Piece.UnsafePool<int>.Shared.Alloc();
            Piece.UnsafePool<int>.Shared.UnsafeFree(warmupIndex);
            using (Piece.UnsafeHandle<UnsafeHandleableNode>.Rent()) { }
            using (Piece.UnsafeHandle.Rent<UnsafeHandleableNode>()) { }
            using (Piece.Ref.UnsafeHandle<Vector3>.Alloc()) { }
            using (Piece.Ref.UnsafeHandle.Alloc<Vector3>()) { }

            int poolBeforeFree, poolAfterFree;
            bool uhEmpty, rawUhEmpty, rUhEmpty, rawRUhEmpty;
            int rawUhValue;
            Vector3 rUhValue, rawRUhValue;

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                // 1. UnsafePool<T>
                var pool = Piece.UnsafePool<int>.Shared;
                var idx = pool.Alloc();
                pool.UnsafeGet(idx) = 777;
                poolBeforeFree = pool.UnsafeGet(idx);
                pool.UnsafeFree(idx);
                poolAfterFree = pool.UnsafeGet(idx);

                // 2. クラス用 UnsafeHandle<T> / 型消去 UnsafeHandle
                using (var uh = Piece.UnsafeHandle<UnsafeHandleableNode>.Rent())
                {
                    uhEmpty = uh.IsEmpty;
                    uh.Get().Value = 99;
                }
                using (var rawUh = Piece.UnsafeHandle.Rent<UnsafeHandleableNode>())
                {
                    rawUhEmpty = rawUh.IsEmpty;
                    rawUhValue = rawUh.Get<UnsafeHandleableNode>().Value;
                }

                // 3. 値型用 Ref.UnsafeHandle<T> / 型消去 Ref.UnsafeHandle
                using (var rUh = Piece.Ref.UnsafeHandle<Vector3>.Alloc())
                {
                    rUhEmpty = rUh.IsEmpty;
                    rUh.Get() = new Vector3(1f, 2f, 3f);
                    rUhValue = rUh.Get();
                }
                using (var rawRUh = Piece.Ref.UnsafeHandle.Alloc<Vector3>())
                {
                    rawRUhEmpty = rawRUh.IsEmpty;
                    rawRUhValue = rawRUh.Get<Vector3>();
                }
            }
            Utils.LogGCAlloc();

            Assert.AreEqual(777, poolBeforeFree);
            Assert.AreEqual(0, poolAfterFree, "UnsafeFree後はdefaultクリアされるべき");
            Assert.IsFalse(uhEmpty);
            Assert.IsFalse(rawUhEmpty);
            Assert.AreEqual(0, rawUhValue, "返却時のResetにより0に戻っているべき");
            Assert.IsFalse(rUhEmpty);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), rUhValue);
            Assert.IsFalse(rawRUhEmpty);
            Assert.AreEqual(Vector3.zero, rawRUhValue, "再利用時はdefaultクリアされているべき");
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

        sealed class MinimalUnsafeHandleNode : Piece.IStockable<MinimalUnsafeHandleNode>, Piece.IResettable
        {
            MinimalUnsafeHandleNode Piece.IStockable<MinimalUnsafeHandleNode>.Next { get; set; }
            public int Value;
            public void Reset() => this.Value = 0;
        }

        sealed class MinimalTypedHandleNode : Piece.IStockable<MinimalTypedHandleNode>, Piece.IExistable, Piece.IResettable
        {
            MinimalTypedHandleNode Piece.IStockable<MinimalTypedHandleNode>.Next { get; set; }
            public int Age { get; set; }
            public int Value;
            public void Reset() => this.Value = 0;
        }

        sealed class ExistableOnlyNode : Piece.IExistable, Piece.IResettable
        {
            public int Age { get; set; }
            public int Value;
            public void Reset() => this.Value = 0;
        }

        [Test]
        public void Handle_最小インターフェース実装でのStock直接経路とBodyPoolフォールバックが機能すること()
        {
            // 1. IStockable<T> のみ実装: UnsafeHandle<T> は Stock 直接経路、他は BodyPool フォールバック
            Assert.IsTrue(Piece.UnsafeHandle<MinimalUnsafeHandleNode>.IsDirect);
            Assert.IsFalse(Piece.Handle<MinimalUnsafeHandleNode>.IsDirect);

            var uh = Piece.UnsafeHandle<MinimalUnsafeHandleNode>.Rent();
            var unsafeDirectInst = uh.Get();
            unsafeDirectInst.Value = 10;
            uh.Return();
            Assert.AreEqual(0, unsafeDirectInst.Value);

            var stockUnsafeInst = Piece.Stock<MinimalUnsafeHandleNode>.Rent();
            Assert.AreSame(unsafeDirectInst, stockUnsafeInst, "UnsafeHandle<T>はIStockable<T>のみでStock<T>と共有されるべき");
            Piece.Stock<MinimalUnsafeHandleNode>.Return(stockUnsafeInst);

            using (var erasedUh = Piece.UnsafeHandle.Rent<MinimalUnsafeHandleNode>())
            {
                Assert.AreNotSame(unsafeDirectInst, erasedUh.Get<MinimalUnsafeHandleNode>(), "IUnsafeNode非実装時はUnsafeBodyPoolへフォールバックすべき");
                erasedUh.Get<MinimalUnsafeHandleNode>().Value = 20;
            }

            // 2. IStockable<T> + IExistable 実装 (INode 非実装): Handle<T> は Stock 直接経路、型消去 Handle は BodyPool フォールバック
            Assert.IsTrue(Piece.Handle<MinimalTypedHandleNode>.IsDirect);

            var th = Piece.Handle<MinimalTypedHandleNode>.Rent();
            var typedDirectInst = th.Get();
            typedDirectInst.Value = 30;
            th.Return();
            Assert.IsFalse(th.IsValid);
            Assert.AreEqual(0, typedDirectInst.Value);

            var stockTypedInst = Piece.Stock<MinimalTypedHandleNode>.Rent();
            Assert.AreSame(typedDirectInst, stockTypedInst, "Handle<T>はINode無しでもStock<T>と共有されるべき");
            Piece.Stock<MinimalTypedHandleNode>.Return(stockTypedInst);

            var erasedTh = Piece.Handle.Rent<MinimalTypedHandleNode>();
            var fallbackInst = erasedTh.Get<MinimalTypedHandleNode>();
            Assert.AreNotSame(typedDirectInst, fallbackInst, "INode非実装時は型消去HandleでBodyPoolへフォールバックすべき");
            fallbackInst.Value = 40;
            erasedTh.Return();
            Assert.IsFalse(erasedTh.IsValid);
            Assert.AreEqual(0, fallbackInst.Value, "BodyPoolフォールバック時もCleaner経由でIResettable.Resetが呼ばれるべき");

            // 3. IExistable のみ実装 (IStockable<T> 非実装): Stock<T> は無効(null)となり、Handle<T> は BodyPool で安全に動作すること
            Assert.IsNull(Piece.Stock<ExistableOnlyNode>.Shared);
            Assert.IsFalse(Piece.Handle<ExistableOnlyNode>.IsDirect);

            var eh = Piece.Handle<ExistableOnlyNode>.Rent();
            var existableOnlyInst = eh.Get();
            existableOnlyInst.Value = 50;
            eh.Return();
            Assert.IsFalse(eh.IsValid);
            Assert.AreEqual(0, existableOnlyInst.Value);

            // 4. 最小インターフェース直接経路の定常ゼロアロケーション検証
            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                using (var h1 = Piece.UnsafeHandle<MinimalUnsafeHandleNode>.Rent()) { h1.Get().Value = 1; }
                using (var h2 = Piece.Handle<MinimalTypedHandleNode>.Rent()) { h2.Get().Value = 2; }
            }
            Utils.LogGCAlloc();
        }

        [Test]
        public void Handle_空ハンドル操作および再貸出中の旧ハンドル二重返却が安全に無視されること()
        {
            Piece.Cleaner<CleanableBox>.Register(static b => b.Value = -1);

            // 1. default（空ハンドル）への Return / Free が例外なく無視されること
            Piece.Handle<MinimalTypedHandleNode> emptyTyped = default;
            Piece.Handle emptyErased = default;
            Piece.Ref.Handle<int> emptyRefTyped = default;
            Piece.Ref.Handle emptyRefErased = default;

            Assert.IsTrue(emptyTyped.IsEmpty && !emptyTyped.IsValid);
            Assert.IsTrue(emptyErased.IsEmpty && !emptyErased.IsValid);
            Assert.IsTrue(emptyRefTyped.IsEmpty && !emptyRefTyped.IsValid);
            Assert.IsTrue(emptyRefErased.IsEmpty && !emptyRefErased.IsValid);

            Assert.DoesNotThrow(() =>
            {
                emptyTyped.Return();
                emptyErased.Return();
                emptyRefTyped.Free();
                emptyRefErased.Free();
            });

            // 2. Stock 直接経路: 再貸出中に旧ハンドルを二重返却しても稼働中のハンドルが破壊されないこと
            var h1 = Piece.Handle<MinimalTypedHandleNode>.Rent();
            var node = h1.Get();
            h1.Return();
            h1.Return(); // 待機中の二重返却

            var h2 = Piece.Handle<MinimalTypedHandleNode>.Rent();
            Assert.AreSame(node, h2.Get());
            h2.Get().Value = 55;
            h1.Return(); // 再貸出中の旧ハンドル返却
            Assert.IsTrue(h2.IsValid, "旧ハンドルのReturnで稼働中の新ハンドルが無効化されてはいけない");
            Assert.AreEqual(55, h2.Get().Value, "旧ハンドルのReturnで稼働中インスタンスがResetされてはいけない");
            h2.Return();

            // 3. 型消去 Stock 直接経路
            var eh1 = Piece.Handle.Rent<HandleableNode>();
            eh1.Return();
            var eh2 = Piece.Handle.Rent<HandleableNode>();
            eh2.Get<HandleableNode>().Value = 66;
            eh1.Return();
            Assert.IsTrue(eh2.IsValid);
            Assert.AreEqual(66, eh2.Get<HandleableNode>().Value);
            eh2.Return();

            // 4. BodyPool 経路
            var bh1 = Piece.Handle<CleanableBox>.Rent();
            bh1.Return();
            var bh2 = Piece.Handle<CleanableBox>.Rent();
            bh2.Get().Value = 77;
            bh1.Return();
            Assert.IsTrue(bh2.IsValid);
            Assert.AreEqual(77, bh2.Get().Value);
            bh2.Return();

            // 5. Ref.Handle (MonoNode 経路 & Pool 経路)
            var rh1 = Piece.Ref.Handle<RefStructData>.Alloc();
            rh1.Free();
            var rh2 = Piece.Ref.Handle<RefStructData>.Alloc();
            rh2.Get() = new RefStructData { Text = "active", Number = 88 };
            rh1.Free();
            Assert.IsTrue(rh2.IsValid);
            Assert.AreEqual("active", rh2.Get().Text);
            rh2.Free();
        }

        [Test]
        public void RefHandle_純粋値型および参照を含む構造体の型消去Handleで世代管理と再利用が機能すること()
        {
            using (Piece.Ref.Handle<int>.Alloc()) { }
            using (Piece.Ref.Handle.Alloc<int>()) { }
            using (Piece.Ref.Handle.Alloc<RefStructData>()) { }

            bool h1ValidAfterFree, h1ValidAfterReuse;
            bool eh1ValidAfterFree, eh1ValidAfterReuse;
            bool erh1ValidAfterFree, erh1ValidAfterReuse;
            int h2Val, eh2Val;
            RefStructData erh2Val;

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                // 1. 純粋値型の型付き Ref.Handle<int>
                var h1 = Piece.Ref.Handle<int>.Alloc();
                h1.Get() = 123;
                h1.Free();
                h1ValidAfterFree = h1.IsValid;

                var h2 = Piece.Ref.Handle<int>.Alloc();
                h1ValidAfterReuse = h1.IsValid;
                h2Val = h2.Get();
                h2.Free();

                // 2. 純粋値型の型消去 Ref.Handle
                var eh1 = Piece.Ref.Handle.Alloc<int>();
                eh1.Get<int>() = 456;
                eh1.Free();
                eh1ValidAfterFree = eh1.IsValid;

                var eh2 = Piece.Ref.Handle.Alloc<int>();
                eh1ValidAfterReuse = eh1.IsValid;
                eh2Val = eh2.Get<int>();
                eh2.Free();

                // 3. 参照を含む構造体の型消去 Ref.Handle
                var erh1 = Piece.Ref.Handle.Alloc<RefStructData>();
                erh1.Get<RefStructData>() = new RefStructData { Text = "erased", Number = 9 };
                erh1.Free();
                erh1ValidAfterFree = erh1.IsValid;

                var erh2 = Piece.Ref.Handle.Alloc<RefStructData>();
                erh1ValidAfterReuse = erh1.IsValid;
                erh2Val = erh2.Get<RefStructData>();
                erh2.Free();
            }
            Utils.LogGCAlloc();

            Assert.IsFalse(h1ValidAfterFree);
            Assert.IsFalse(h1ValidAfterReuse);
            Assert.AreEqual(0, h2Val, "Free後はdefaultクリアされているべき");

            Assert.IsFalse(eh1ValidAfterFree);
            Assert.IsFalse(eh1ValidAfterReuse);
            Assert.AreEqual(0, eh2Val);

            Assert.IsFalse(erh1ValidAfterFree);
            Assert.IsFalse(erh1ValidAfterReuse);
            Assert.IsNull(erh2Val.Text);
            Assert.AreEqual(0, erh2Val.Number);
        }

        sealed class NotStockableBox { }

        sealed class DoubleReturnNode : Piece.IStockable<DoubleReturnNode>
        {
            public DoubleReturnNode Next { get; set; }
        }

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG && !OMOCHAYA_FULL_TUNE
        [Test]
        public void Stock_二重返却およびIStockable未実装型でアサートが発生すること()
        {
            var notStockableMsg = System.Text.RegularExpressions.Regex.Escape(
                string.Format(Messages.Exceptions.NotStockable, typeof(NotStockableBox)));

            Utils.ExpectAssert(notStockableMsg, () =>
            {
                Piece.Stock<NotStockableBox>.Rent();
            });

            var node = Piece.Stock<DoubleReturnNode>.Rent();
            Piece.Stock<DoubleReturnNode>.Return(node);

            Utils.ExpectAssert(Messages.Exceptions.DoubleReturn, () =>
            {
                Piece.Stock<DoubleReturnNode>.Return(node);
            });
        }
#endif

        [Test]
        public void FormatMemorySize_int上限を超えるlong値でも負数にならずGB表示になること()
        {
            long overIntMax = (long)int.MaxValue + 1L; // 2 GB
            var text = Dev.FormatMemorySize(overIntMax).ToString();
            Assert.IsFalse(text.StartsWith("-"), $"負数にオーバーフローしてはいけない: {text}");
            Assert.AreEqual("2.00 GB", text);
        }
    }
}