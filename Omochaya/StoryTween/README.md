# Omochaya Story Tween

**Omochaya Story Tween** (`com.omochaya.story.tween`) は、`Omochaya Story` 上に構築された**完全構造体ベース・定常ゼロアロケーションの Tween エンジン**です。

Tween オブジェクトをヒープに確保せず、値型のキャリア（`Carrier`）・マッパー（`Mapper`）・イージング構造体（`IEase`）をインライン展開して `Story.Task` として駆動するため、大量の UI やオブジェクトを同時にアニメーションさせても定常状態では GC アロケーションが発生しません。

---

## 主な特徴

- **定常ゼロアロケーション設計:** Tween プラン・ステッパー・イージングのすべてが `readonly struct` / `struct` で構成され、必要なステートマシンがストックされた後の実行中メモリ確保がゼロです。
- **部分成分の独立並列アニメーション:** `Vector3` の `x` 軸だけ、`Color` の `a`（アルファ）だけ、といった特定成分のみを指定して補間できるため、別軸のアニメーション同士が競合せず並列動作します。
- **時間指定 (`Interval`) と速度指定 (`Speed`) の両対応:** 所要時間（秒）による補間だけでなく、移動速度・回転角速度（ユニット/秒、度/秒）からの自動時間算出に対応します。
- **シームレスな連続スケジュール (`ref start`):** `double` 精度の開始時刻参照（`ref start`）を渡すことで、フレーム落ちによる累積誤差のない厳密な連続アニメーションを予約できます。
- **合成可能な構造体イージング (`StoryTween.Ease`):** 22種の基本イージングに加え、`.Stitch()` による複数段階の継ぎ目なし連結（直列で4段階、ペア結合で8段階まで推奨）、`.Reverse()`、`.Fix()`、`.FromTo()`、`AnimationCurve` 変換をゼロアロケーションで組み合わせられます。
- **UnscaledTime 対応:** `Time.timeScale = 0` のポーズ画面や UI 演出でも動作する `UnscaledInterval` / `UnscaledSpeed` / `CreateUnscaled` を標準搭載しています。

---

## 動作環境

* **Tested on:** Unity 6.3
* **Language:** C# 9.0 以上
* **Dependencies:**
  * `com.omochaya.piece` (`2.0.0` 以上)
  * `com.omochaya.story` (`2.0.0` 以上)
  * `UnityEngine.UI` / `Unity.TextMeshPro` *(※UI・TMP モジュール / パッケージ参照)*

> **Note:**
> 本フレームワークは C# 9.0 の機能や `System.Runtime.CompilerServices.Unsafe` などを利用しています。依存先の `com.omochaya.story`（`GameObject.InstantiateAsync` 使用）と合わせて、**Unity 2022.3 LTS (2022.3.20f1) 以降** で動作します。

---

## インストール

Unity Package Manager（`Window > Package Manager`）の `+` ボタンから **Add package from git URL...** を選択し、依存パッケージの順に以下の URL を追加してください。

1. **Omochaya Piece**
   ```text
   https://github.com/yananose/omochaya.git?path=/Omochaya/Piece#piece/2.0.0
   ```
2. **Omochaya Story**
   ```text
   https://github.com/yananose/omochaya.git?path=/Omochaya/Story#story/2.0.0
   ```
3. **Omochaya Story Tween**
   ```text
   https://github.com/yananose/omochaya.git?path=/Omochaya/StoryTween#story.tween/2.0.0
   ```

*(※ 使用前に `Omochaya Story` 側のセットアップとして毎フレーム `Story.Update()` が呼ばれている必要があります)*

---

## 基本的な使い方

公開 API はすべて `Omochaya` 名前空間に定義されています。

```csharp
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Omochaya;
```

### 1. 基本の Tween 実行とオーナー指定

生成された Tween は `Story.Task` を返します。**必ず `.Start(owner)` または `.At(owner)` でライフサイクル管理用のオーナーコンポーネントを指定して実行してください。**

```csharp
public sealed class TweenSample : Story.Behaviour
{
    [SerializeField] RectTransform panel;
    [SerializeField] CanvasGroup canvasGroup;

    void Start()
    {
        // 単独起動（Start でオーナーを指定して自動実行）
        canvasGroup.TweenAlpha().To(1f).Interval(0.3f, StoryTween.Ease.QuadDec).Start(this);

        // タスク内での連続実行
        AnimateSequence().Start(this);
    }

    async Story.Task AnimateSequence()
    {
        // To: 絶対値への補間（時間指定）
        await panel.TweenAnchoredPosition()
            .To(new Vector2(0f, 100f))
            .Interval(0.5f, StoryTween.Ease.BackDec)
            .At(this);

        // By: 現在値からの相対加算（速度指定）
        await panel.TweenLocalPosition()
            .By(x: 200f)
            .Speed(400f, StoryTween.Ease.SineAcc)
            .At(this);

        // Set: 即時反映
        canvasGroup.TweenAlpha().Set(0.5f);
    }
}
```

---

### 2. 部分成分の並列補間と連続スケジュール (`ref start`)

軸や色成分を個別に指定できるため、X軸とY軸で異なるイージング・異なる時間のアニメーションを同時に走らせることができます。

```csharp
async Story.Task ParallelAndSequenceTask()
{
    // X軸（0.6秒）と Y軸（0.3秒）を別々のイージングで並列実行
    var moveX = transform.TweenLocalPosition().To(x: 5f).Interval(0.6f, StoryTween.Ease.QuadDec);
    var moveY = transform.TweenLocalPosition().To(y: 3f).Interval(0.3f, StoryTween.Ease.SineDec);
    await moveX.With(moveY).At(this);

    // ref start を使った誤差のない連続スケジュール
    // 呼び出しごとに start へ所要時間が自動加算されます
    // ※同一プロパティを連続補間する場合は、開始時点の現在値を正しく反映するため .With() ではなく .Then()（または逐次 await）を使います
    double start = StoryTween.GetStart();
    var step1 = transform.TweenLocalScale().To(1.2f, 1.2f, 1.2f).Interval(0.15f, StoryTween.Ease.QuadDec, ref start);
    var step2 = transform.TweenLocalScale().To(1.0f, 1.0f, 1.0f).Interval(0.15f, StoryTween.Ease.QuadAcc, ref start);
    await step1.Then(step2).At(this);
}
```

---

### 3. 対応コンポーネント・プロパティ一覧

| 対象コンポーネント | 拡張メソッド | 補間型 |
| :--- | :--- | :--- |
| `Transform` | `TweenLocalPosition()` / `TweenPosition()` | `Vector3` (`x`, `y`, `z`, `xy`, `yz`, `xz`) |
| `Transform` | `TweenLocalScale()` | `Vector3` (`x`, `y`, `z`, `xy`, `yz`, `xz`) |
| `Transform` | `TweenLocalEulerAngles()` / `TweenEulerAngles()` | `Vector3` (`x`, `y`, `z`, `xy`, `yz`, `xz`) |
| `Transform` | `TweenLocalRotation()` / `TweenRotation()` | `Quaternion` |
| `RectTransform` | `TweenAnchoredPosition()` / `TweenSizeDelta()` / `TweenPivot()` | `Vector2` (`x`, `y`) |
| `CanvasGroup` | `TweenAlpha()` | `float` |
| `Graphic` (`Image`, `Text` 等) | `TweenColor()` | `Color` (`r`, `g`, `b`, `a`, `rgb` 等) |
| `SpriteRenderer` | `TweenColor()` | `Color` (`r`, `g`, `b`, `a`, `rgb` 等) |
| `Image` | `TweenFillAmount()` | `float` |
| `Slider` | `TweenValue()` | `float` |
| `TMP_Text` | `TweenAlpha()` / `TweenFontSize()` / `TweenMaxVisibleCharacters()` | `float` |
| `Camera` | `TweenFieldOfView()` / `TweenOrthographicSize()` | `float` |
| `Camera` | `TweenBackgroundColor()` | `Color` (`r`, `g`, `b`, `a`, `rgb` 等) |
| `AudioSource` | `TweenVolume()` / `TweenPitch()` | `float` |

---

### 4. イージング (`StoryTween.Ease`) と加工・連結

#### プリセット一覧
`None` / `Reverse` / `SineAcc` / `SineDec` / `QuadAcc` / `QuadDec` / `CubicAcc` / `CubicDec` / `QuartAcc` / `QuartDec` / `SqrtAcc` / `SqrtDec` / `ExpoAcc` / `ExpoDec` / `CircAcc` / `CircDec` / `BackAcc` / `BackDec` / `ElasticAcc` / `ElasticDec` / `BounceAcc` / `BounceDec`

*(※ `Acc` は加速 / EaseIn、`Dec` は減速 / EaseOut を表します)*

#### イージングの合成・カスタム生成

```csharp
// 2つのイージングを継ぎ目（傾き）を合わせて連結（いわゆる EaseInOut）
var easeInOut = StoryTween.Ease.QuadAcc.Stitch(StoryTween.Ease.QuadDec);

// 3段階の均等連結
var threeStage = StoryTween.Ease.SineAcc
    .Stitch(StoryTween.Ease.None)
    .Stitch(StoryTween.Ease.SineDec);

// 4段階以上の連結はペア結合（二分木）を推奨（ネスト階層を抑えて高速に展開されます）
var fourStage = StoryTween.Ease.SineAcc.Stitch(StoryTween.Ease.None)
    .Stitch(StoryTween.Ease.SineDec.Stitch(StoryTween.Ease.BounceDec));

// 任意のべき乗イージング・反転・正規化・AnimationCurve 変換
var customPow  = StoryTween.Ease.PowAcc(3.5f);
var reversed   = StoryTween.Ease.BounceDec.Reverse();
var normalized = StoryTween.Ease.ElasticDec.Fix();
var fromCurve  = myAnimationCurve.ToEase();
```

#### 加工・連結の段数目安とネスト上限の自動検出
イージングの加工（`.Stitch()` / `.Reverse()` / `.Fix()` / `.FromTo()` 等）は構造体のジェネリックネストによって合成され、IL2CPP ビルド時に型専用の高速なコードへ展開されます。IL2CPP のデフォルト特殊化上限（ジェネリック階層深度 `7`）以内で最適に展開される段数の目安は以下の通りです。

* **直列での連結・加工:** 標準イージング同士で **4段階** まで。
* **ペア結合（二分木）での `.Stitch()`:** `(a.Stitch(b)).Stitch(c.Stitch(d))` のようにペア同士を束ねるとネスト階層を節約でき、4段階でも3段階と同じ深さ、さらにペア同士を束ねた **8段階** でも4段階直列と同じ深さに収まります（※ペア同士の `.Stitch(pair)` は継ぎ目を `0.5f` で結合するため、`2+2` や `4+4` など左右同数の連結で自動的に均等配分になります。左右の段数が異なるペアを均等配分で束ねる場合は `.Stitch(seam, pair)` で比率を指定してください）。

なお、加工の重ね掛けによってジェネリックのネスト階層が上限（`7`）を超え、IL2CPP で汎用共有コードへのフォールバック（パフォーマンス低下）が発生しうる組み合わせになった場合は、**エディタ実行時（または `OMOCHAYA_DEBUG` 有効時）に自動で警告ログが出力されます**。警告が出た場合は、ペア結合への書き換えや、`await` / `ref start` を使った複数 Tween タスクへの分割を検討してください。

---

### 5. 任意の値・カスタム更新 (`StoryTween.Create`)

標準の拡張メソッド以外のプロパティやシェーダーパラメータ等を補間したい場合は、`StoryTween.Create`（または `CreateUnscaled`）に引数 `args` と `static` デリゲートを渡すことでゼロアロケーションのまま駆動できます。

```csharp
// 0.0f -> 1.0f の進行度を受け取る形式
await StoryTween.Create(0.5f, targetMaterial, static (mat, t) =>
{
    mat.SetFloat("_Dissolve", t);
}, StoryTween.Ease.SineDec).At(this);

// from -> to を速度指定で補間する形式
await StoryTween.Create(0f, 100f, 200f, scoreText, static (tmp, val) =>
{
    tmp.SetText("{0}", Mathf.RoundToInt(val));
}).At(this);
```

---

## Scripting Define Symbols

プロジェクトの `Project Settings > Player > Scripting Define Symbols` に以下のシンボルを設定することで、コードサイズや実行速度のチューニングが可能です。

| シンボル | 説明 |
| :--- | :--- |
| `OMOCHAYA_DEBUG` | 実機ビルドでもデバッグログやアサートを有効化します。 |
| `OMOCHAYA_NO_DEBUG` | エディタ上でもデバッグ計測・`Assert`・各種ログを無効化し、通常の本番ビルドと同等の挙動で動作させます（`RuntimeAssert` と `LogException` は残ります）。 |
| `OMOCHAYA_FULL_TUNE` | エディタや `OMOCHAYA_DEBUG` 定義時も含め、`Assert` / `RuntimeAssert` / 各種ログ・`LogException` をすべて除去し、実行速度を最優先にします。 |
| `OMOCHAYA_STORY_NO_TIME_CACHE` | `Story.Time` のフレーム時刻キャッシュを無効化し、`UnityEngine.Time` を直接参照します。 |
| `OMOCHAYA_TWEEN_EASE_COMPACT` | イージング実装を `EaseFast`（ジェネリック型別展開・最高速）から `EaseCompact`（`enum` 分岐・IL2CPP コードサイズ削減）へ切り替えます。 |
| `OMOCHAYA_TWEEN_MOVER_FAST` | ベクトル／色／`Rect` マッパーの軸マスク分岐を `enum` スイッチから型特化 `GenericMapper` へ切り替え、最高速化します（コードサイズとトレードオフ）。 |

---

## サンプル・テスト

Package Manager の `Omochaya Story Tween` ページにある **Samples** タブから **Framework Validation & Allocation Tests** をインポートすると、Unity Test Framework（Test Runner）で各種コンポーネント補間・イージング合成・ゼロアロケーションの検証テストを実行できます。

---

## ライセンス

[MIT License](LICENSE)
