namespace OmochayaTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Omochaya;

    public class StoryCompStockTests : StoryTestBase
    {
        abstract class StockItemBase : Story.Behaviour
        {
            public int Age { get; set; }
            public GameObject GameObject { get; set; }
            public Transform Transform { get; set; }
            public int ResetCount;

            public void Reset() => this.ResetCount++;
        }

        sealed class BasicStockItem : StockItemBase, Story.ICompStockable<BasicStockItem>, Piece.IResettable
        {
            public BasicStockItem Next { get; set; }
        }

        sealed class FallbackStockItem : StockItemBase, Story.ICompStockable<FallbackStockItem>
        {
            public FallbackStockItem Next { get; set; }
        }

        sealed class AutoAttachStockItem : StockItemBase, Story.ICompStockable<AutoAttachStockItem>
        {
            public AutoAttachStockItem Next { get; set; }
        }

        sealed class OrphanedStockItem : StockItemBase, Story.ICompStockable<OrphanedStockItem>
        {
            public OrphanedStockItem Next { get; set; }
        }

        sealed class LifecycleStockItem : StockItemBase, Story.ICompStockable<LifecycleStockItem>
        {
            public LifecycleStockItem Next { get; set; }
        }

        sealed class CancelStockItem : StockItemBase, Story.ICompStockable<CancelStockItem>
        {
            public CancelStockItem Next { get; set; }
        }

        GameObject stockRootObj;
        GameObject activeParentObj;
        readonly System.Collections.Generic.List<GameObject> tempPrefabs = new();

        public override void Setup()
        {
            base.Setup();

            // 待機用ルートは非アクティブ状態で Prepare に渡す
            this.stockRootObj = new GameObject("CompStockRoot");
            this.stockRootObj.SetActive(false);
            Story.CompStock.Prepare(this.stockRootObj.transform);

            this.activeParentObj = new GameObject("CompStockActiveParent");
        }

        public override IEnumerator Teardown()
        {
            Story.CompStock.Clear<BasicStockItem>();
            Story.CompStock.Clear<FallbackStockItem>();
            Story.CompStock.Clear<AutoAttachStockItem>();
            Story.CompStock.Clear<OrphanedStockItem>();
            Story.CompStock.Clear<LifecycleStockItem>();
            Story.CompStock.Clear<CancelStockItem>();
            Story.CompStock.Clear<OnEnableTaskStockItem>();

            foreach (var prefab in this.tempPrefabs)
            {
                if (prefab != null) { Object.DestroyImmediate(prefab); }
            }
            this.tempPrefabs.Clear();

            if (this.activeParentObj != null)
            {
                Object.DestroyImmediate(this.activeParentObj);
                this.activeParentObj = null;
            }
            if (this.stockRootObj != null)
            {
                Object.DestroyImmediate(this.stockRootObj);
                this.stockRootObj = null;
            }

            return base.Teardown();
        }

        GameObject CreateInactivePrefab<T>(string name, bool attachComponent = true)
            where T : Component
        {
            var go = new GameObject(name);
            go.SetActive(false);
            if (attachComponent) { go.AddComponent<T>(); }
            this.tempPrefabs.Add(go);
            return go;
        }

        // ------------------------------------------------------------------------
        // 基本サイクル・Existence（世代生存チェック）・定常ゼロアロケーション
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator CompStock_非同期補充されたインスタンスの貸出と返却およびExistence世代管理が機能すること()
        {
            var prefab = CreateInactivePrefab<BasicStockItem>("BasicPrefab");
            Story.CompStock.Init<BasicStockItem>(this.owner, prefab, stock: 3);

            // InstantiateAsync による初期ストック完了まで待機
            BasicStockItem first = null;
            var waitStart = Time.realtimeSinceStartup;
            while (!Story.CompStock.TryRent(out first, this.activeParentObj.transform))
            {
                yield return null;
                if (Time.realtimeSinceStartup - waitStart > 2.0f) { Assert.Fail("InstantiateAsync による補充がタイムアウトしました"); }
            }

            Assert.IsNotNull(first);
            Assert.IsTrue(first.gameObject.activeSelf, "Rentされたインスタンスはアクティブ化されているべき");
            Assert.AreSame(this.activeParentObj.transform, first.Transform.parent);
            Assert.IsFalse(first.IsDestroyed);

            // Existence ハンドルによる生存確認
            var existence = new Story.Existence(first);
            Assert.IsFalse(existence.IsEmpty);
            Assert.IsTrue(existence.IsAlive);
            Assert.IsTrue(existence.TryGet<BasicStockItem>(out var aliveRef));
            Assert.AreSame(first, aliveRef);

            // 返却：非アクティブ化・Reset()・Age更新により Existence が無効化されること
            Story.CompStock.Return(first);
            Assert.IsFalse(first.gameObject.activeSelf, "Returnされたインスタンスは非アクティブ化されるべき");
            Assert.AreEqual(1, first.ResetCount, "Return時にIResettable.Resetが呼ばれるべき");
            Assert.IsFalse(existence.IsAlive, "Return後はExistence.IsAliveがfalseになるべき");
            Assert.IsNull(existence.Get<BasicStockItem>());

            // ストックに残っている2体も消化して補充を走らせた後、定常状態での貸出・返却が 0 B であること
            Assert.IsTrue(Story.CompStock.TryRent<BasicStockItem>(out var second, this.activeParentObj.transform));
            Assert.IsTrue(Story.CompStock.TryRent<BasicStockItem>(out var third, this.activeParentObj.transform));
            // LIFO順のため third → second の順で返却すると、再貸出時に first と同一インスタンスが返る
            Story.CompStock.Return(third);
            Story.CompStock.Return(second);

            // 再貸出後も旧世代の Existence は復活しないこと
            var reused = Story.CompStock.Rent<BasicStockItem>(this.activeParentObj.transform);
            Assert.AreSame(first, reused, "同一インスタンスが再貸出されていること");
            Assert.IsFalse(existence.IsAlive, "再貸出された同一インスタンスに対しても旧Existenceは無効のままであるべき");

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                Story.CompStock.Return(reused);
                var steady = Story.CompStock.Rent<BasicStockItem>(this.activeParentObj.transform);
                Story.CompStock.Return(steady);
            }
            Utils.LogGCAlloc();
        }

        // ------------------------------------------------------------------------
        // 在庫切れ時の同期フォールバックとコンポーネント自動追加
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator CompStock_在庫空時のTryRent失敗とRent同期フォールバックおよび自動AddComponentが機能すること()
        {
            // 1. 在庫空時の TryRent と同期フォールバック
            var prefab = CreateInactivePrefab<FallbackStockItem>("FallbackPrefab");
            Story.CompStock.Init<FallbackStockItem>(this.owner, prefab, stock: 1);

            // Init 直後（InstantiateAsync 完了前）は TryRent が false を返す
            Assert.IsFalse(Story.CompStock.TryRent<FallbackStockItem>(out var emptyRent));
            Assert.IsNull(emptyRent);

            // Rent は同期 Instantiate にフォールバックして即座に有効インスタンスを返す
            var syncItem = Story.CompStock.Rent<FallbackStockItem>(this.activeParentObj.transform);
            Assert.IsNotNull(syncItem);
            Assert.IsTrue(syncItem.gameObject.activeSelf);
            Story.CompStock.Return(syncItem);

            // 2. 対象コンポーネントが付いていないプレハブでも自動 AddComponent されること
            var rawPrefab = CreateInactivePrefab<AutoAttachStockItem>("RawPrefab", attachComponent: false);
            Story.CompStock.Init<AutoAttachStockItem>(this.owner, rawPrefab, stock: 1);

            var attachedItem = Story.CompStock.Rent<AutoAttachStockItem>(this.activeParentObj.transform);
            Assert.IsNotNull(attachedItem, "対象コンポーネント未アタッチのプレハブでも自動追加して返却されるべき");
            Story.CompStock.Return(attachedItem);

            yield return null;
        }

        // ------------------------------------------------------------------------
        // 貸出先親の破棄に伴うストック内無効個体のスキップ＆再補充
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator CompStock_返却済み個体が親ごとDestroyされてもスキップして再補充されること()
        {
            var prefab = CreateInactivePrefab<OrphanedStockItem>("OrphanPrefab");
            Story.CompStock.Init<OrphanedStockItem>(this.owner, prefab, stock: 2);

            var tempParent = new GameObject("TempStageParent");
            var rented = Story.CompStock.Rent<OrphanedStockItem>(tempParent.transform);
            Story.CompStock.Return(rented);

            // ストックに返却済みの非アクティブ個体ごと親 GameObject を破棄
            Object.DestroyImmediate(tempParent);

            // 破棄済み個体は自動スキップされ、補充された健全な個体のみが貸し出されること
            OrphanedStockItem healthy = null;
            var waitStart = Time.realtimeSinceStartup;
            while (!Story.CompStock.TryRent(out healthy, this.activeParentObj.transform))
            {
                yield return null;
                if (Time.realtimeSinceStartup - waitStart > 2.0f) { Assert.Fail("無効個体スキップ後の再補充がタイムアウトしました"); }
            }

            Assert.IsNotNull(healthy);
            Assert.IsTrue(healthy != null, "破棄済み個体ではなく有効な新規個体が貸し出されるべき");
            Story.CompStock.Return(healthy);
        }

        // ------------------------------------------------------------------------
        // Stop / Restore / Clear のライフサイクル制御と非同期生成中のキャンセル耐性
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator CompStock_Stopで補充停止しRestoreで再開しClearで全在庫破棄されること()
        {
            var prefab = CreateInactivePrefab<LifecycleStockItem>("LifecyclePrefab");
            Story.CompStock.Init<LifecycleStockItem>(this.owner, prefab, stock: 2);

            // 在庫が2体補充されるまで待機
            LifecycleStockItem a = null;
            var waitStart = Time.realtimeSinceStartup;
            while (!Story.CompStock.TryRent(out a))
            {
                yield return null;
                if (Time.realtimeSinceStartup - waitStart > 2.0f) { Assert.Fail("初期補充がタイムアウトしました"); }
            }
            Story.CompStock.Return(a);
            yield return null;

            // Stop：補充タスクだけ停止し、既存ストックはそのまま貸出可能であること
            Story.CompStock.Stop<LifecycleStockItem>();
            Assert.IsTrue(Story.CompStock.TryRent(out a));
            Assert.IsTrue(Story.CompStock.TryRent<LifecycleStockItem>(out var b));
            Assert.IsFalse(Story.CompStock.TryRent<LifecycleStockItem>(out _), "Stop中は在庫が0になっても補充されないべき");

            // Restore：別オーナーで補充を再開すると再び在庫が補充されること
            var subOwnerObj = new GameObject("RestoreOwner");
            var subOwner = subOwnerObj.AddComponent<Story.Behaviour>();
            Story.CompStock.Restore<LifecycleStockItem>(subOwner);

            LifecycleStockItem restored = null;
            waitStart = Time.realtimeSinceStartup;
            while (!Story.CompStock.TryRent(out restored))
            {
                yield return null;
                if (Time.realtimeSinceStartup - waitStart > 2.0f) { Assert.Fail("Restore後の再補充がタイムアウトしました"); }
            }
            Assert.IsNotNull(restored);

            Story.CompStock.Return(a);
            Story.CompStock.Return(b);
            Story.CompStock.Return(restored);

            // Clear：全ストック個体が Destroy され在庫が空になること
            Story.CompStock.Clear<LifecycleStockItem>();
            Assert.IsFalse(Story.CompStock.TryRent<LifecycleStockItem>(out _), "Clear後はストックが空になっているべき");
            Assert.IsTrue(a != null && b != null && restored != null, "ここではまだDestroyは完了していない");
            yield return null;
            Assert.IsTrue(a == null && b == null && restored == null, "Clear時にストック内の全GameObjectがDestroyされるべき");

            Object.DestroyImmediate(subOwnerObj);
        }

        [UnityTest]
        public IEnumerator CompStock_InstantiateAsync実行中にオーナー破棄またはClearされても安全に中断されること()
        {
            var prefab = CreateInactivePrefab<CancelStockItem>("CancelPrefab");
            var tempOwnerObj = new GameObject("TempCompStockOwner");
            var tempOwner = tempOwnerObj.AddComponent<Story.Behaviour>();

            // 大量生成を走らせて InstantiateAsync 進行中にオーナー破棄 → Clear を実行
            Story.CompStock.Init<CancelStockItem>(tempOwner, prefab, stock: 32);
            Object.Destroy(tempOwnerObj);
            yield return null;

            Story.CompStock.Clear<CancelStockItem>();
            yield return null;

            Assert.IsFalse(Story.CompStock.TryRent<CancelStockItem>(out _), "キャンセル・Clear後はストックが空のままであるべき");
        }

        sealed class OnEnableTaskStockItem : StockItemBase, Story.ICompStockable<OnEnableTaskStockItem>
        {
            public OnEnableTaskStockItem Next { get; set; }
            public bool StartedInOnEnabled;
            public bool CompletedInOnEnabled;

            protected override void OnEnabled()
            {
                this.CompletedInOnEnabled = false;
                this.StartedInOnEnabled = SelfTask().Start(this);
            }

            async Story.Task SelfTask()
            {
                await Story.Yield;
                this.CompletedInOnEnabled = true;
            }
        }

        [UnityTest]
        public IEnumerator CompStock_Rent時のOnEnabledから起動したタスクが即キャンセルされず完走すること()
        {
            var prefab = CreateInactivePrefab<OnEnableTaskStockItem>("OnEnableTaskPrefab");
            Story.CompStock.Init<OnEnableTaskStockItem>(this.owner, prefab, stock: 2);

            OnEnableTaskStockItem item = null;
            var waitStart = Time.realtimeSinceStartup;
            while (!Story.CompStock.TryRent(out item, this.activeParentObj.transform))
            {
                yield return null;
                if (Time.realtimeSinceStartup - waitStart > 2.0f) { Assert.Fail("InstantiateAsync による補充がタイムアウトしました"); }
            }

            Assert.IsTrue(item.StartedInOnEnabled, "Rent直後のOnEnabled内でStartしたタスクが即キャンセルされてはいけない");
            yield return null;
            Assert.IsTrue(item.CompletedInOnEnabled, "OnEnabled内で起動したタスクが完走しているべき");

            // 返却→再貸出時にも同様に完走すること
            Story.CompStock.Return(item);
            Assert.IsTrue(Story.CompStock.TryRent(out OnEnableTaskStockItem reused, this.activeParentObj.transform));
            Assert.IsTrue(reused.StartedInOnEnabled);
            yield return null;
            Assert.IsTrue(reused.CompletedInOnEnabled);

            Story.CompStock.Return(reused);
        }
    }
}