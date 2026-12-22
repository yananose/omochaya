# Omochaya Story

**Omochaya Story** (`com.omochaya.story`) は、Unity のコルーチン（`IEnumerator`）を完全に置き換えるために設計された、**定常ゼロアロケーションの高性能 `async/await` 非同期タスクフレームワーク**です。

独自の `AsyncMethodBuilder` と侵入型ステートマシンプールにより、タスクの生成・待機・合成・キャンセルのすべてをメインスレッド上で定常ゼロアロケーションで実行します。

---

## 主な特徴

- **定常ゼロアロケーション:** ステートマシンを構造体プールおよび侵入型ストックで再利用し、実行中のヒープアロケーションをゼロに抑えます。
- **遅延起動と柔軟な実行制御:** `async Story.Task` メソッドは呼び出し時点では起動せず、`.Start(owner)` による自動バンド実行のほか、`.MoveNext()` や `foreach` による手動ステップ実行に対応します。
- **オーナー紐付けと自動一時停止 (`Story.Behaviour` / `Story.IOwner`):** 指定したコンポーネントの破棄を検知して自動キャンセルし、`GameObject` やコンポーネントの有効／無効（`OnEnable` / `OnDisable`）に応じてタスクを自動一時停止・再開します。
- **3段階のキャンセルモード (`Safe` / `DontThrow` / `Drop`):** `finally` ブロックの確実な実行（`Safe`）、例外を投げないフラグ分岐（`DontThrow`）、即座の破棄（`Drop`）をタスク単位で切り替えられます。
- **ゼロアロケーションなタスク合成 (`With` / `Until` / `Timeout` / `Then`):** 並行待機、競争待機（勝者決定時の敗者自動キャンセル）、タイムアウト、直列連結をアロケーションなしで記述できます。
- **非同期プレハブストック (`Story.CompStock`):** `GameObject.InstantiateAsync` をバックグラウンドで駆動し、プール在庫を自動補充するコンポーネントストック機構を備えています。
- **リアルタイム監視ウィンドウ (`Story Monitor`):** エディタ上で実行中・待機中タスクの親子チェーン、オーナー、生成時のスタックトレースをリアルタイムに追跡できます。

---

## 動作環境

* **Tested on:** Unity 6.3
* **Language:** C# 9.0 以上
* **Dependencies:**
  * `com.omochaya.piece` (`2.0.0` 以上)

> **Note:**
> 本フレームワークは C# 9.0 の機能や `System.Runtime.CompilerServices.Unsafe`、`GameObject.InstantiateAsync` などを利用しているため、**Unity 2022.3 LTS (2022.3.20f1) 以降** で動作します。

---

## インストール

Unity Package Manager（`Window > Package Manager`）の `+` ボタンから **Add package from git URL...** を選択し、依存パッケージの順に以下の URL を追加してください。

1. **Omochaya Piece**（先にインストールしてください）
   ```text
   https://github.com/yananose/omochaya.git?path=/Omochaya/Piece#piece/2.0.0
   ```
2. **Omochaya Story**
   ```text
   https://github.com/yananose/omochaya.git?path=/Omochaya/Story#story/2.0.0
   ```

---

## セットアップ（必須）

`Story` はメインスレッドの更新ループから手動で駆動します。ゲームのエントリーポイントとなる `MonoBehaviour`（1箇所のみ）から毎フレーム更新メソッドを呼び出してください。

```csharp
using UnityEngine;
using Omochaya;

public sealed class StoryRunner : MonoBehaviour
{
    void Awake()
    {
        // 【任意】デフォルトのキャンセル挙動を指定（既定値は CancelMode.Safe）
        Story.DefaultCancelMode = Story.CancelMode.Safe;

        // 【任意】タスク管理配列とプールの初期容量を事前確保（既定値は 1024）
        Story.Warmup(1024);

        // 【任意】並列実行数の多いタスクのステートマシンプールを事前確保
        using (Story.WarmupMode())
        {
            Story.WaitTime(0f).Warmup(64);
        }
    }

    void Update() => Story.Update();
    void LateUpdate() => Story.LateUpdate();
    void FixedUpdate() => Story.FixedUpdate();
}
```

---

## 基本的な使い方

公開 API はすべて `Omochaya` 名前空間に定義されています。

```csharp
using UnityEngine;
using Omochaya;
```

### 1. タスクの定義と起動・オーナー紐付け

`Story.Behaviour` を継承したコンポーネント（または任意の `Component`）をオーナーに指定して `.Start(owner)` で起動します。

```csharp
public sealed class SampleActor : Story.Behaviour
{
    Story.Task actionTask;

    void Start()
    {
        // 遅延起動：Start(this) を呼ぶまで実行されません
        actionTask = MoveSequenceTask();
        actionTask.Start(this);
    }

    async Story.Task MoveSequenceTask()
    {
        // 1フレーム待機（Update バンド）
        await Story.Yield;

        // 秒数待機・フレーム数待機
        await Story.WaitTime(1.5f);
        await Story.WaitFrame(10);

        // 実行タイミング（バンド）の切り替え
        await Story.YieldLate;  // 以降の処理は LateUpdate で実行
        await Story.YieldFixed; // 以降の処理は FixedUpdate で実行
        await Story.Yield;      // Update に戻す

        // 戻り値ありタスクの待機
        int score = await CalculateScoreTask();
        if (Story.HasValidResult())
        {
            Debug.Log($"Score: {score}");
        }
    }

    async Story.Task<int> CalculateScoreTask()
    {
        await Story.WaitTimeUnscaled(0.5f);
        return 100;
    }
}
```

> **💡 ヒント：待機ハンドルの直接利用**
> タスク内でループ待機する場合は、`Story.WaitTime(sec)` を `await` する代わりに `Story.WaitTimeHandle` などの構造体ハンドルを直接使うと、子タスクの割り当てすら不要になり最速で動作します。
> ```csharp
> var wait = new Story.WaitTimeHandle(1.5f);
> while (wait.IsBusy()) { await Story.Yield; }
> ```

---

### 2. 条件待機とタスク合成（クロージャ回避設計）

ラムダ式による外部変数キャプチャ（ヒープアロケーション）を防ぐため、判定対象やコールバック引数は第1引数 `args` 経由で渡します。

```csharp
// 条件待機（WaitUntil / WaitWhile）
await Story.WaitUntil(this, static self => self.isReady);

// 並行待機（With）：両方完了するまで待機（片方が Stop されても他方は道連れにしません）
await TaskA().With(TaskB());

// 競争待機（Until）：どちらか一方が正常完了した瞬間に、敗者側を自動で Stop() して終了
await TaskA().Until(TaskB());

// 戻り値あり競争待機（Until<R>）：先に完了したタスクの結果を取得
string winner = await FetchFromServerA().Until(FetchFromServerB());

// タイムアウト（Timeout / TimeoutUnscaled）
await LongTask().Timeout(3.0f);
if (!Story.HasValidResult())
{
    Debug.Log("タイムアウトまたはキャンセルされました");
}
```

---

### 3. キャンセル制御と `finally` クリーンアップ

タスクは `.Stop()` の呼び出し、オーナーの `Destroy`、`await Story.Cancel` / `await Story.Break` によってキャンセルされます。

```csharp
async Story.Task SafeWorkTask()
{
    // Safe（既定）: キャンセル時に例外を投げて finally を確実に実行
    // DontThrow: 例外を投げず Story.IsCanceled フラグで手動分岐
    // Drop: finally を実行せず即座にタスクを破棄
    Story.TaskCancelMode = Story.CancelMode.Safe;

    try
    {
        while (true)
        {
            await Story.Yield;
        }
    }
    finally
    {
        // キャンセル時も必ずここを通ります（※オーナー破棄時はオーナーを参照しないでください）
        CleanupResources();

        // finally 内でさらに非同期処理を await したい場合は Uncancel() でキャンセル状態を解除します
        Story.Uncancel();
        await Story.WaitFrame(5);

        // Uncancel() するとタスクは成功扱いになります。失敗扱いにしたいときは Break あるいは Cancel し直してください
        await Story.Break;
    }
}
```

> **⚠️ `try-catch` 使用時の注意**
> タスク内で `catch (Exception e)` を使う場合は、必ず `if (Story.IsCanceledException(e)) { throw; }` でキャンセル例外を再スローしてください。握りつぶすとキャンセル処理が中断されます。

---

### 4. 手動実行 (`MoveNext` / `foreach`) と寿命維持 (`Keep` / `By`)

`.Start()` を呼ばずに生成したタスクは手動タスクとして扱われ、毎フレーム手動でステップ実行できます。

```csharp
// タスク外で手動タスクを保持する場合は Keep() を呼びます（呼ばないと次フレームに自動破棄されます）
// タスク内で生成したタスクは、外側のタスクが終了するまで保持されます
var manualTask = StepByStepTask();
manualTask.Keep();

// 1ステップずつ進行
while (manualTask.MoveNext())
{
    // ...
}

// foreach での列挙（途中で break すると Dispose() 経由で自動 Stop() されます）
foreach (var _ in StepByStepTask().At(this))
{
    if (shouldAbort) { break; }
    await Story.Yield;
}
```

---

### 5. 非同期プレハブストック (`Story.CompStock`)

`Story.ICompStockable<T>` を実装したコンポーネントをプレハブから非同期生成（`GameObject.InstantiateAsync`）し、在庫が減るとバックグラウンドで自動補充します。

```csharp
public sealed class Bullet : Story.Behaviour, Story.ICompStockable<Bullet>, Piece.IResettable
{
    public Bullet Next { get; set; }
    public int Age { get; set; }
    public GameObject GameObject { get; set; }
    public Transform Transform { get; set; }

    public void Reset() { /* 返却時の初期化 */ }
}

// 1. 待機用ルートオブジェクトの登録（非アクティブな Transform を指定）
Story.CompStock.Prepare(poolRootTransform);

// 2. プレハブと目標ストック数の登録（バックグラウンド補充タスクが開始されます）
// ※ runnerOwner が破棄されると補充が停止します（再開には Story.CompStock.Restore<Bullet>(newOwner) を呼びます）
Story.CompStock.Init<Bullet>(runnerOwner, bulletPrefab, stock: 16);

// 3. 貸出と返却
var bullet = Story.CompStock.Rent<Bullet>(parentTransform);
var handle = new Story.Existence(bullet); // 世代付き生存チェック用ハンドル

if (handle.IsAlive)
{
    Story.CompStock.Return(bullet);
}
```

---

## エディタ機能・デバッグ

### Story Monitor

Unity メニューの **`Window > Omochaya > Story Monitor`** から、Play モード中の全タスクをリアルタイムに監視できます。

- **タスク一覧表示:** 所属バンド（`Auto` / `Manual` / `Late` / `Fixed`）および `await` / `MoveNext` による親子関係などの情報を一覧表示します。
- **生成元スタックトレース追跡:** ツールバーの **Enable Tracking** を有効にすると、タスク選択時に生成時のスタックトレースと該当ソース行へのジャンプリンクが表示されます。
- **コンテキストメニュー:** 行を右クリックしてオーナーオブジェクトの検索（Ping）やタスクの強制終了（Stop）が行えます。

---

## Scripting Define Symbols

プロジェクトの `Project Settings > Player > Scripting Define Symbols` に以下のシンボルを設定することで、ビルド構成に応じた最適化・機能切り替えが可能です。

| シンボル | 説明 |
| :--- | :--- |
| `OMOCHAYA_DEBUG` | 実機ビルドでも `Story Monitor` 用のデバッグ情報やアサートを有効化します。 |
| `OMOCHAYA_NO_DEBUG` | エディタ上でもデバッグ計測・`Assert`・各種ログ・トレースを無効化し、通常の本番ビルドと同等の挙動で動作させます（`RuntimeAssert` と `LogException` は残ります）。 |
| `OMOCHAYA_FULL_TUNE` | エディタや `OMOCHAYA_DEBUG` 定義時も含め、`Assert` / `RuntimeAssert` / 各種ログ・`LogException` をすべて除去し、実行速度を最優先にします（未処理タスク例外のログ出力も無音になります）。 |
| `OMOCHAYA_NO_RUNTIME_INIT` | `Story.Time.RegisterTimeCache()` および依存先の `Piece.DomainReloadResetter` の自動実行（`[RuntimeInitializeOnLoadMethod]`）を無効化します。定義した場合は、`OMOCHAYA_STORY_NO_TIME_CACHE` 未定義時に初期化処理で手動で `Story.Time.RegisterTimeCache();` を呼び出してください（エディタで Reload Domain 無効時は `Piece.DomainReloadResetter.ResetAll()` も手動実行）。 |
| `OMOCHAYA_STORY_NO_TIME_CACHE` | `EarlyUpdate` での `Story.Time` フレーム時刻キャッシュを無効化し、`UnityEngine.Time` を直接参照します。 |

---

## サンプル・テスト

Package Manager の `Omochaya Story` ページにある **Samples** タブから **Framework Validation & Allocation Tests** をインポートすると、Unity Test Framework（Test Runner）でタスクライフサイクル・キャンセル・合成処理のゼロアロケーションテストを実行できます。

---

## ライセンス

[MIT License](LICENSE)
