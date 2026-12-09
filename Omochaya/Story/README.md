# Omochaya Story

「Coroutineは好きだ。でもGCは嫌いだ。」

**Omochaya Story** は、そんなUnityエンジニアのためのライブラリです。
Unityの標準コルーチン（`IEnumerator`）を完全に置き換えるために設計された、**ゲームロジック・シーケンス制御特化型**の非同期タスク＆Tweenエンジンです。

---

## 📖 開発の背景とコンセプト (Why Story?)

Coroutineはゲームシーケンスを自然に記述できる非常に優れた仕組みですが、実行のたびにヒープにゴミ（GCアロケーション）をまき散らす問題がありました。
一方、モダンな非同期処理のデファクトスタンダードである **UniTask** は非常に強力ですが、「手動で `MoveNext()` をゴリゴリ回す」「タスクを変数として保持して細かく進行をコントロールする」といった、コルーチン特有の泥臭いシーケンス制御には少しハードルがありました。

Storyは、**「Coroutineの実行モデルを維持したまま、ステートマシンを徹底的にプーリング・再利用して定常アロケーションをゼロにする」** というアプローチで開発されました。
目的は「`async/await` を使うこと」ではなく、**「Coroutineをより軽量・高速・安全に実行すること」** です。

---

## 🆚 UniTaskやCoroutineとの違い

Storyは、汎用非同期処理ライブラリである **UniTask の代替ではありません。** あくまで **Coroutine(Unity)の代替** に特化しています。

| 項目 | Omochaya Story | UniTask | Coroutine(Unity) |
|------|:---:|:---:|:---:|
| Coroutine(Unity)の置換 | **◎ 最適** | ○ | - |
| 手動の進行制御 (`MoveNext`等) | **◎ 最適** | △ | ○ |
| ネットワーク通信 / ファイルI/O | **△ (要ポーリング)** | ◎ | △ (要ポーリング) |
| マルチスレッド | **×** | ◎ | × |
| ゼロアロケーションへの特化 | **◎** | ○ | × |
| 安全な後始末 (`finally` / モード選択) | **◎** | ○ | × |

**⭕ 向いているケース**
RPGイベント / 会話システム / ターン制バトル / カットシーン / UIシーケンス など、**メインスレッドで完結するフレームベースのゲームロジック**において最高のパフォーマンスを発揮します。

---

## ✨ 特徴 (Features)

**「コルーチンにできることは全部できる。コルーチンにできないことも async だからできる」**
Storyは単なる非同期ライブラリではなく、シーケンス制御におけるコルーチンの完全な上位互換を目指して設計されています。

### 1. 【Storyでも】コルーチンにできることは全部できる
* **コルーチンと同じメンタルモデル:** サブタスクの待機、`foreach` や `MoveNext()` を用いた手動進行制御、タスクを変数に保持した任意タイミングでの起動・停止などが、**そのまま同じメンタルモデルで** `async/await` を使って記述できます。
* **直感的なコンテキストスイッチ:** `await Story.YieldFixed` や `await Story.YieldLate` を呼ぶだけで、実行タイミング（Update層）を即座かつシームレスに移動できます（子タスクで移動した実行層は、子タスク完了後もそのまま維持されます）。
* **脱・トークンバケツリレー:** `CancellationToken` を引き回す必要はなく、紐づけたオーナーコンポーネントの破棄や `Stop()` メソッドで直感的にキャンセルを制御できます。

### 2. 【Storyだから】コルーチンにできないこともできる
* **ハイブリッドプールによる定常ゼロアロケーション & 高速実行:**
  ステートマシンの構造を自動判別し、純粋な値型タスクは連続配列プール（`Pool`）、参照を含むタスクは超軽量フリーリスト（`Stock`）で管理。世代管理付きIDと Hot/Cool データ分割によりCPUキャッシュ効率を高め、定常状態でのGCアロケートを完全に排除します（※キャンセル例外スロー時とデバッグ時を除く）。
* **戻り値が受け取れる:** `async/await` ベースのため、`Story.Task<T>` でサブタスクからの戻り値を自然に受け取れます。
* **コルーチンの弱点を克服した「選べるキャンセル制御」:**
  標準のコルーチンはオブジェクト破棄時に `finally` が呼ばれず強制終了する弱点がありますが、Storyは以下の3モードをタスク単位で使い分けられます。
  * **`Safe`（デフォルト）:** キャンセル例外により `finally` ブロックの実行を確実に保証します。
  * **`DontThrow`:** 例外を投げずに `Story.IsCanceled` フラグで軽量に分岐・終了処理を行えます。
  * **`Drop`:** finally をスキップしてそのままタスクを消失させ、コルーチンと同等の軽さで即座に破棄します。

### 3. ゲーム制作に便利な追加機能
* **ゲーム特化コンビネータ:** 一部がキャンセルされても他を道連れにしない `With`（並行待機）、勝者が決まった瞬間に敗者を自動キャンセルする `Until`（競争待機・戻り値対応）、時間制限をかける `Timeout`、直列に繋ぐ `Then` を搭載しています。
* **Tween アニメーション:** タスクシステムに統合されたTween機能。TransformやUIコンポーネントの移動・回転・フェードなどを、直感的なメソッドチェーンで記述できます。

### 4. デバッグツール標準搭載
リアルタイムにタスクの実行状態を可視化する「Story Monitor」、プール・ストックの使用状況とメモリを追跡する「Piece Monitor」の2つの専用EditorWindowを完備しています。Task Monitorではコールスタック表示やコードジャンプ機能もサポートしています。

---

## ⚙️ 動作要件 (Requirements)

* **Tested on:** Unity 6.3
* **Language:** C# 9.0 以上

> **Note:**
> 本フレームワークは C# 9.0 の機能や `System.Runtime.CompilerServices.Unsafe` などを利用しているため、理論上は **Unity 2022.3 LTS 以降** で動作します。

---

## 📦 インストール方法 (Installation)

Unity Package Manager (UPM) を使用してインストールします。

1. Unityエディタのメニューから `Window` > `Package Manager` を開きます。
2. 左上の `+` ボタンをクリックし、`Add package from git URL...` を選択します。
3. 以下のURLを入力して `Add` をクリックします。

```text
https://github.com/yananose/omochaya.git?path=/Omochaya/Story#story/1.3.0
```

> **💡 バージョン指定について**
> 上記のURLはバージョン `1.3.0` で固定されています。最新版や別のバージョンを利用したい場合は、URL末尾の `#story/1.3.0` を任意のバージョンタグに変更するか、`#` 以降を削除して `main` ブランチの最新を取得してください。

> **💡 テストコードの導入**
> インストール後、Package Managerの Story のページから `Samples` にあるテストサンプルをプロジェクトにインポートできます。生きたリファレンスとしてご活用ください。

---

## 🚀 基本的な使い方 (Getting Started)

### 1. マネージャーの更新設定
タスクを駆動するため、プロジェクトのメインループ等で各実行タイミングの Update を呼び出してください。

```csharp
using UnityEngine;
using Omochaya;

public class StoryManager : MonoBehaviour
{
    void Awake()
    {
        // 〜任意〜 デフォルトのキャンセルモード指定（未指定時は Safe。最初のタスク生成前に設定）
        // 後始末不要なタスクが大半の場合は Drop にし、必要なタスクだけ個別に Safe にすることも可能です
        Story.DefaultCancelMode = Story.CancelMode.Safe;

        // 〜任意〜 同時に稼働するおおよその総タスク数（管理テーブル）の事前確保
        Story.Warmup(256);

        // 〜任意〜 参照を含まない純粋値型タスク（Pool管理）のステートマシン配列の事前確保
        using (Story.WarmupMode())
        {
            Story.WaitTime(0f).Warmup(32);
            PureStaticTask(0).Warmup(); // 引数省略時は規定サイズ(16)で確保
        }
    }

    // 【必須】通常フレームの更新
    void Update() { Story.Update(); }

    // 〜任意〜 LateUpdate / FixedUpdate バンドを使用する場合に呼び出し
    void LateUpdate() { Story.LateUpdate(); }
    void FixedUpdate() { Story.FixedUpdate(); }

    static async Story.Task PureStaticTask(int count)
    {
        for (int i = 0; i < count; i++) { await Story.Yield; }
    }
}
```

> **💡 メモリ管理（`Pool` と `Stock`）と `Warmup` について**
> * **参照を含まないタスク**（値型のみを扱う `static` メソッド等）は連続配列（`Pool`）で管理され、`WarmupMode()` やタスク先頭の `await Story.WarmupByAwait(count)` で配列サイズを事前確定させることで実行中の配列拡張を防げます。
> * **参照を含むタスク**（`MonoBehaviour` のインスタンスメソッドなど暗黙に `this` を持つタスク、クラス引数をとるタスク、Tween等）は単方向リスト（`Stock`）で自動管理されます。`Stock` は配列再確保のスパイクや破棄ゴミが発生しないため事前確保を行わず、同時実行のピーク数に応じた最小限のノードだけを初回オンデマンドで確保し、2回目以降はすべてゼロアロケーションで再利用します。

### 2. タスクの定義と実行
`Story.Task`（または `Story.Task<R>`）を戻り値とする `async` メソッドを定義し、`Component`（`MonoBehaviour` 等）をオーナーとして `Start` します。

```csharp
using UnityEngine;
using Omochaya;

public class Actor : MonoBehaviour
{
    Story.Task currentTask;

    void Start()
    {
        // 自身(this)をライフサイクルのオーナーとしてタスクを起動
        // （GameObjectやコンポーネントが破棄されると、自動的にキャンセル・解放されます）
        this.currentTask = ActionSequence();
        this.currentTask.Start(this);

        // ※ 既存の currentTask を Stop してから新しいタスクへ安全に差し替える場合は以下も便利です
        // this.currentTask.Start(this, ActionSequence());
    }

    async Story.Task ActionSequence()
    {
        // 1. 条件を満たすまで毎フレーム待機
        while (!Input.GetKeyDown(KeyCode.Space)) { await Story.Yield; }

        // 2. 指定した時間・フレーム数・条件だけ待機
        await Story.WaitTime(1.0f);          // Unscaled版: Story.WaitTimeUnscaled(1.0f)
        await Story.WaitFrame(5);
        await Story.WaitUntil(this, static self => self.isActiveAndEnabled); // staticラムダでゼロアロケ

        // 3. 実行タイミング（バンド）の切り替え
        await Story.YieldLate;               // 以降は LateUpdate で進行
        await Story.YieldFixed;              // 以降は FixedUpdate で進行
        await Story.Yield;                   // Update に戻る（現在地を維持するなら Story.YieldSame）

        // 4. サブタスクの待機と戻り値・成否の取得
        var result = await SubSequence();
        if (Story.HasValidResult())          // 直前の await がキャンセルされず正常完走したか確認
        {
            Debug.Log($"サブタスク完了: {result}");
        }
    }

    async Story.Task<int> SubSequence()
    {
        await Story.Yield;
        return 100;
    }
}
```

### 3. コンビネータと手動進行制御
並行・競争・直列の組み立てや、コルーチンのような手動ステップ実行も直感的に記述できます。

```csharp
// 【With】並行待機（片方がキャンセルされても、もう片方は道連れにせず完了まで待つ）
await TaskA().With(TaskB(), TaskC());

// 【Until】競争待機（最初に正常完了した勝者の結果を採用し、敗者は即座に Stop される）
int winnerValue = await CandidateA().Until(CandidateB());

// 【Timeout / Then】タイムアウト制限と直列チェイン
await LongTask().Timeout(3.0f);
await FirstTask().Then(SecondTask()).Then(this, static self => self.OnSequenceEnd());

// 【手動進行】foreach（途中で break すると Dispose 経由で即座に Stop され finally も走ります）
foreach (var _ in SubTask().At(this))
{
    if (shouldAbort) { break; }
    await Story.Yield;
}
```

> **💡 タスク外で生成したタスクの保持について**
> タスクの実行外（通常のメソッド内など）で生成したタスクは、オーナー未設定のまま放置するとリーク防止のため次フレームに自動破棄されます。フレームをまたいで保持してから後で起動・手動実行したい場合は、`task.At(owner)` でオーナーを紐づけるか、`task.Keep()` で保護してください（`Keep()` したタスクは利用側で責任を持って `Start` / `Stop` 等を行ってください）。

---

## 🛡️ キャンセル制御と安全な後始末 (Cancellation)

### キャンセルモードの切り替えと自己中断 (`Cancel` / `Break`)
タスク実行中に `Story.TaskCancelMode` を設定することで、そのタスク固有のキャンセル挙動を指定できます。また、タスク内部から自ら中断する場合は `await Story.Cancel` または `await Story.Break` を使用します。

```csharp
async Story.Task SafeCleanupTask()
{
    Story.TaskCancelMode = Story.CancelMode.Safe;
    try
    {
        await Story.WaitTime(5.0f);
        if (isFailed)
        {
            // 現在の CancelMode に従って自己キャンセル（Safe なら finally を通って中断、親の HasValidResult() は false）
            await Story.Cancel;

            // ※ CancelMode に関わらず finally もスキップして即座に強制破棄したい場合はこちら
            // await Story.Break;
        }
    }
    catch (System.Exception e) when (!Story.IsCanceledException(e))
    {
        // ⚠️ Safe モードではキャンセル時に専用例外がスローされます。
        // catch (Exception) を使う場合は、必ず Story.IsCanceledException(e) を除外（または再 throw）してください。
        Debug.LogException(e);
    }
    finally
    {
        // ⚠️ オーナー破棄によるキャンセルの可能性があるため、ここでオーナーのコンポーネントを操作しないでください。
        CleanupSyncResources();
    }
}

async Story.Task LightweightDontThrowTask()
{
    // 例外をスローさせず、フラグ分岐で抜けるモード
    Story.TaskCancelMode = Story.CancelMode.DontThrow;

    await Story.WaitTime(5.0f);
    if (Story.IsCanceled) { return; } // 正常な return フローで抜ける（finally があれば実行される）
}
```

### `finally` ブロック等でキャンセル後に非同期処理を行う場合 (`Story.Uncancel`)
キャンセルが発生した状態のタスクからは、安全のため新たな `await task` や `task.MoveNext()` は実行できません。キャンセル後の `finally` 内でフェードアウト待機などの非同期クリーンアップを行いたい場合は、明示的に **`Story.Uncancel()`** を呼び出してください。

```csharp
async Story.Task AsyncCleanupTask()
{
    try
    {
        while (true) { await Story.Yield; }
    }
    finally
    {
        // キャンセル状態とオーナー依存を解除（以降はオーナーが消滅していてもタスクが継続します）
        Story.Uncancel();
        await Story.WaitFrame(5); // 非同期の後始末が可能になる（必ず有限時間で終了させてください）
    }
}
```
> **Note:** `Story.Uncancel()` を呼んでそのままメソッドを完了すると「キャンセルから復帰して完遂した」とみなされ、親の `Story.HasValidResult()` は `true` になります。後始末のあとに親へキャンセル（`false`）として伝えたい場合は、`finally` の最後（または `catch` 内）で `await Story.Cancel;`（または `Break`）を呼んでください。

---

## ⚡ パフォーマンスチューニング (`Story.IOwner` / `Story.Behaviour`)

標準の `MonoBehaviour` をオーナーにしても動作しますが、数千のタスクを回す際のUnityオブジェクト偽装nullチェックのオーバーヘッドを削りたい場合や、非アクティブ時の一時停止機能を使いたい場合は、`Story.Behaviour` を継承（または `Story.IOwner` を実装）してください。

```csharp
public class HeavyActor : Story.Behaviour
{
    void Start() { HeavySequence().Start(this); }

    // ⚠️ Story.Behaviour を継承する場合、OnEnable / OnDisable / OnDestroy の代わりに
    // OnEnabled / OnDisabled / OnDestroyed をオーバーライドしてください（または base メソッドを呼んでください）。
    protected override void OnDestroyed()
    {
        // 破棄時の独自処理
    }

    async Story.Task HeavySequence()
    {
        while (true)
        {
            // このコンポーネントが無効（enabled = false）または GameObject が非アクティブの間、進行は自動的に一時停止します
            await Story.Yield;
        }
    }
}
```

---

## 🎬 Tween Animations

Omochaya Storyは、タスクシステムに統合されたTween（アニメーション）機能を提供しています。
対象コンポーネントの拡張メソッドとして実装されており、対象コンポーネント（同一GameObject上に `Story.IOwner` があればそちら）が自動的にタスクのオーナーとして設定されます。

### 基本的な使い方 (`To` / `By` / `Set`, `Interval` / `Speed`)

目標値は `To()`（絶対値）または `By()`（相対値）で指定し、`Interval()`（所要秒数）または `Speed()`（秒速）でタスク化します（`Time.timeScale` を無視する `UnscaledInterval()` / `UnscaledSpeed()` や、即時反映する `Set()` も利用可能です）。

```csharp
using UnityEngine;
using Omochaya;

public class TweenSample : MonoBehaviour
{
    [SerializeField] RectTransform rectTransform;
    [SerializeField] CanvasGroup canvasGroup;
    public float MyValue;

    public async Story.Task PlayAnimations()
    {
        // 時間（秒）を指定して絶対座標へ移動
        await this.rectTransform.TweenLocalPosition().To(new Vector3(100f, 50f, 0f)).Interval(1.0f);

        // 速度を指定して現在の値から相対的に移動
        await this.rectTransform.TweenAnchoredPosition().By(new Vector3(0f, 50f, 0f)).Speed(200f);

        // Time.timeScale = 0 でも進行する Unscaled フェード
        await this.canvasGroup.TweenAlpha().To(1.0f).UnscaledInterval(0.5f);

        // 任意のパラメータを変化（MyValue を 0 から 100 へ 50/sec の速度で変化。staticラムダでゼロアロケ）
        await Story.Tween(0f, 100f, 50f, this, static (self, value) => self.MyValue = value);
    }
}
```

### イージング (`Story.Ease`) の適用

アニメーションのカーブは `Story.Ease` のプリセットや合成メソッドを引数に渡すことで適用できます。

```csharp
// 減速（Deceleration）しながらスケール変更
await this.rectTransform.TweenLocalScale()
    .To(Vector3.one)
    .Interval(1.0f, Story.Ease.QuadDec);

// AnimationCurve を使用（myCurve.ToEase() でも可）
[SerializeField] AnimationCurve myCurve;
// ...
await this.rectTransform.TweenLocalPosition()
    .To(Vector3.one)
    .Interval(1.0f, Story.Ease.Curve(myCurve));
```

用意している主なイージング・加工メソッドは以下の通りです。

* **加速 (In):** `SineAcc`, `QuadAcc`, `CubicAcc`, `QuartAcc`, `SqrtAcc`, `ExpoAcc`, `CircAcc`, `BackAcc`, `ElasticAcc`, `BounceAcc`, `PowAcc(pow)`
* **減速 (Out):** `SineDec`, `QuadDec`, `CubicDec`, `QuartDec`, `SqrtDec`, `ExpoDec`, `CircDec`, `BackDec`, `ElasticDec`, `BounceDec`, `PowDec(pow)`
* **線形・反転・カスタム:** `None`（デフォルト・線形補間）, `Reverse`（1→0反転、加工用の `.Reverse()` も可）, `Curve(curve)`, `FromTo(a, b)`, `.Fix()`（0〜1正規化）
* **結合 (`Stitch`):** `Story.Ease.SineAcc.Stitch(Story.Ease.SineDec)` のように複数のイージングを滑らかに結合して InOut / OutIn や多段カーブを作成できます。

### 操作対象成分（軸）の個別指定

`To()` / `By()` / `Set()` に名前付き引数を指定することで、特定の成分だけを変化させられます。指定しなかった成分には一切干渉しないため、別タスクや外部スクリプトから同時に別軸を操作できます。

```csharp
async Story.Task PlaySpecificAnimations()
{
    // X座標だけを即座に 0 にセット
    this.rectTransform.TweenLocalPosition().Set(x: 0f);

    // X を加速移動させつつ、Y を減速移動させる（Z は変化しないためタスク外で自由に操作可能）
    var task1 = this.rectTransform.TweenLocalPosition().To(x: 100f).Interval(1.0f, Story.Ease.QuadAcc);
    var task2 = this.rectTransform.TweenLocalPosition().To(y: 50f).Interval(1.0f, Story.Ease.QuadDec);

    await task1.With(task2);
}
```

### 複数Tweenのシームレスな連続再生 (`ref start`)

`ref double start` を引き継ぐことで、複数のTweenをフレーム誤差なく連結スケジュールできます。生成時に所要時間が `start` へ自動加算されるため、フレームレート落ちの影響を受けずに切れ目なく次のアニメーションへ繋がります。

```csharp
async Story.Task PlaySequentialAnimations()
{
    this.rectTransform.localPosition = Vector3.zero;

    // 現在の基準時間を取得（Unscaled の場合は Story.GetUnscaledStart()）
    var start = Story.GetStart();

    // 1つ目のアニメーション（生成時に所要時間が start へ加算される）
    var task1 = this.rectTransform.TweenLocalPosition().To(x: 50f).Speed(100f, Story.Ease.SineAcc, ref start);

    // 2つ目のアニメーション（task1 の終了予定時刻がそのまま開始時刻になる）
    var task2 = this.rectTransform.TweenLocalPosition().By(x: 50f).Speed(100f, Story.Ease.SineDec, ref start);

    await task1.With(task2);
}
```

### 標準対応コンポーネントとプロパティ

* **Transform**: `TweenLocalPosition()`, `TweenPosition()`, `TweenLocalScale()`, `TweenLocalRotation()`, `TweenRotation()`, `TweenLocalEulerAngles()`, `TweenEulerAngles()`
* **RectTransform**: `TweenAnchoredPosition()`, `TweenSizeDelta()`, `TweenPivot()`
* **CanvasGroup / TMP_Text**: `TweenAlpha()`
* **TMP_Text**: `TweenFontSize()`, `TweenMaxVisibleCharacters()`
* **Image**: `TweenFillAmount()`
* **Graphic / SpriteRenderer**: `TweenColor()`
* **Slider**: `TweenValue()`
* **Camera**: `TweenFieldOfView()`, `TweenOrthographicSize()`, `TweenBackgroundColor()`
* **AudioSource**: `TweenVolume()`, `TweenPitch()`

---

## 🔧 Scripting Define Symbols

### Core (Story Task)
* `OMOCHAYA_NO_DEBUG` : エディタ上でもリリースビルド同等の最適化ロジックで動作させます。モニター類への記録は停止しますが、エディタ上で定常ゼロアロケーションの検証テストを行う際に有用です（※ビルド後の実機では未指定でも自動的に最適化されます）。
* `OMOCHAYA_DEBUG` : 実機ビルドでもエディタ実行と同等の検証・モニター処理を有効化します。実機デバッグ専用とし、**製品版では必ず無効にしてください。**
* `OMOCHAYA_FULL_TUNE` : リリースビルド時に Story が出力する安全用のランタイムエラー・例外ログも完全に無効化し、限界までオーバーヘッドを削ります（Crashlytics 等でのエラー検知も無効になります）。

### Tween (Story Tween)
* `OMOCHAYA_STORY_NO_TIME_CACHE` : `PlayerLoop`（`EarlyUpdate` 末尾）への時刻キャッシュ注入を無効化し、毎回 `UnityEngine.Time` を直接参照します。カスタムループと競合する場合に使用してください（実行速度はわずかに低下します）。
* `OMOCHAYA_TWEEN_EASE_COMPACT` : `Story.Ease` の内部表現を共通化し、コンパイル時間とバイナリサイズを節約します（トレードオフとして評価速度がわずかに低下します）。
* `OMOCHAYA_TWEEN_MOVER_FAST` : Tween の軸マッパーを型レベルで細分化し、実行速度をさらに向上させます（トレードオフとしてコンパイル時間とバイナリサイズが増加します）。

---

## ⚠️ 制約事項 (Limitations)

`async` 構文を採用していますが、Story特有の以下の制約があります。

* **メインスレッド限定:** マルチスレッドには対応していません。
* **複数箇所からの同時 await 禁止 / 開始済み・完了済みタスクの await 禁止:** 1つのタスクを複数箇所から await したり、`Start` 済み・完了済みのタスクを await することはできません（完了をポーリングしたい場合は `while (task.IsValid) { await Story.Yield; }` を使用してください）。
* **外部非同期タスクとの混在不可:** `Story.Task` 内で標準の `System.Threading.Tasks.Task` や `UniTask` 等を await することはできません（逆も不可）。await できるのは `Story.Task`、`Story.Yield*`、`Story.Cancel`、`Story.Break`、`Story.WarmupByAwait`、`Story.Void` のみです。
* **プール拡張とメモリサイズ:** `Pool` 管理のタスクの初期サイズは 16 です。同時実行数が多くなることが予想される場合は `Story.WarmupMode()` で初期サイズを調整してください。
* **キャンセルモード変更時の注意:** `DontThrow` 指定時は各 `await` 直後に `if (Story.IsCanceled) { return; }` による手動脱出が必要です。また、`Drop` 指定時は `finally` ブロックが一切実行されないため、リソース解放などの後始末が必要なタスクには使用しないでください。

---

## 📄 ライセンス (License)

MIT License

> **注意:** 本ライブラリは個人開発のため、不具合対応や機能追加に時間がかかる場合、または更新が停止する場合があります。ご利用の際は自己責任でお願いいたします。
