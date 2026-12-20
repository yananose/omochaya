# Omochaya Piece

**Omochaya Piece** (`com.omochaya.piece`) は、Unity での GC Alloc（ガベージコレクションによるメモリ割り当て）を最小化するために設計された、データ共有およびインスタンス再利用ライブラリです。

構造体を ID やインデックス経由でクラス参照のように共有する **Pool**、自作クラスのインスタンスを最小コストで使い回す **Stock**、`using` スコープ管理や外部クラス再利用・型消去に対応した統合ハンドル（**Piece Handle**）の 3 つの仕組みを備えています。

---

## 主な特徴

* **GC Alloc を最小化する 3 つのアプローチ:** 自作クラスの再利用には `Stock`、構造体の共有参照には `Pool`、スコープ管理や外部クラスの再利用・安全な世代管理には `Handle` / `Ref.Handle` と、目的に応じて最適な手段を選べます。
* **定常状態でのゼロアロケーション:** 必要な容量やインスタンスが確保された後は、確保（`Alloc` / `Rent`）と解放（`Free` / `Return`）でヒープアロケーションが発生しません。
* **世代管理による安全なアクセス:** `Pool<T>` や `Handle` 系 API では世代番号（`Age`）を管理し、「解放後に再利用された別データへの誤アクセス（ABA問題）」や二重解放を防止します。検証を省いて速度を優先した `Unsafe` 系 API も選択可能です。
* **Hot / Cool 分離によるキャッシュ最適化:** `Pool<HOT, COOL>` により、高頻度アクセスデータと低頻度データを別配列に分けて同じ ID で管理できます。
* **エディタでの稼働監視とリーク検出:** 専用ウィンドウ（`Piece Monitor`）やログダンプ機能により、現在の使用数・最大同時使用数・未解放リークをリアルタイムに把握できます。

---

## 動作環境

* **Tested on:** Unity 6.3
* **Language:** C# 9.0 以上

> **Note:**
> C# 9.0 の言語機能および `System.Runtime.CompilerServices.Unsafe` を使用しているため、**Unity 2022.3 LTS 以降** で動作します。

---

## インストール

Unity Package Manager（`Window > Package Manager`）左上の `+` ボタンから **Add package from git URL...** を選び、以下の URL を登録してください。

```text
https://github.com/yananose/omochaya.git?path=/Omochaya/Piece#piece/2.0.0
```

---

## 基本的な使い方

すべての API は `Omochaya` 名前空間の `Piece` クラス配下にまとまっています。

```csharp
using Omochaya;
```

### どれを使うべきか？（Pool / Stock / Handle の選び方と条件）

自作のデータは最初からクラスとして設計して `Stock`（または `Handle`）で再利用するのが基本となるため、`Pool` を直接使うケースは限定的です。それぞれの役割と条件は以下の通りです。

| 仕組み | こういう時に使う（用途） | 使うための条件・注意点 |
| :--- | :--- | :--- |
| **`Piece.Stock`**<br>(`Stock<T>`) | ・**ユーザ定義（自作）クラスのインスタンスを再利用したい時**（もっとも基本的な選択肢）<br>・管理用の内部配列すら確保せず、最小メモリで使い回したい時 | ・**`class, new()` かつ `Piece.IStockable<T>` の実装が必須**（`Piece.IResettable` の実装も推奨）<br>・`Piece.IExistable` を追加実装するだけで世代番号付きの貸出（`Rent(out int age)`）や型付き `Handle<T>` との直接高速連携が可能<br>・※`Stock` 単体では ABA 問題やリリースビルドでの二重返却は防げません（安全性を求める場合は `Handle<T>` を使用） |
| **`Piece.Pool`**<br>(`Pool<T>`, `UnsafePool<T>` など) | ・**構造体（`struct`）をクラスのように、`Piece.Id` や `index` を介して複数箇所から共通参照したい時**<br>・主に `Vector3` や `Matrix4x4` などの**システム定義の構造体**を共有したい場合や、メモリ配置の都合でどうしてもクラスではなく構造体にする必要がある場合 | ・原則として **参照型フィールドを含まない値型（`struct`）** が対象（※参照を含む型も格納自体は可能ですが、`List<T>` 等と同様に GC 走査対象になる配列が残り続けます）<br>・`Alloc()` 呼び出しをまたいで `ref` 戻り値をローカル変数に保持してはいけません |
| **`Piece` ハンドル**<br>(`Handle<T>`, `Ref.Handle<T>` など) | ・`List<T>` 等の外部クラスを再利用したい時<br>・ABA 問題や二重解放を安全に防ぎたい時<br>・`using` ステートメントでスコープ終了時に自動解放・返却したい時<br>・型消去ハンドル（`Piece.Handle` / `Piece.Ref.Handle`）で異なる型を統一管理したい時 | ・**クラス用 (`Handle<T>` / `Rent`・`Return`):** `class, new()` であること。`IList` / `IDictionary` / `StringBuilder` 以外の一般クラスは `IResettable` 実装または `Piece.Cleaner<T>.Register(...)` が必要（自作クラスは `IStockable<T>` ＋ `IExistable` 等の最小実装で内部配列を介さない直接 `Stock` 経路になり高速に動作します）<br>・**構造体・値型用 (`Ref.Handle<T>` / `Alloc`・`Free`):** 制約なし（参照を含む場合は自動で内部ラッパー経由の `Stock` に振り分けられ、GC負荷を最小化します） |

---

### 1. Pool：構造体を ID / インデックスで共有参照するデータプール

値型である構造体を配列スロット上に配置し、オブジェクト参照の代わりに軽量な `Piece.Id`（インデックス＋世代番号）または生の `int` インデックスを使って複数箇所から共通のデータにアクセスするための仕組みです。

ユーザ定義の型であれば最初からクラスとして作成し `Stock` を使う方が自然なケースが多いため、`Pool` は主に **システム定義の構造体を複数箇所から参照・更新したい場合** や、**キャッシュ効率等の理由でどうしても構造体として定義したいデータがある場合** に使用します。

#### 使うための条件・注意点
* 対象は主にプリミティブ型や、参照を含まない `struct` です。
* **参照保持の禁止:** `Get(id)` や `UnsafeGet(index)` で取得した `ref T` をローカル変数に保持したまま、同じプールに対して `Alloc()` を呼ばないでください。容量不足による配列拡張（`Array.Resize`）が起きた際、保持していた `ref` が古い配列を指したままになり不整合の原因になります。

```csharp
// 例：システム定義の構造体（Matrix4x4）を複数箇所から ID で共有参照する
var pool = Piece.Pool<Matrix4x4>.Shared;

// 1. 事前確保（任意：あらかじめ想定数を確保しておくと自動拡張を防げます）
pool.Expand(64);

// 2. スロットの確保と値の書き込み
Piece.Id id = pool.Alloc();
pool.Get(id) = Matrix4x4.identity;

// 3. ID を持ち回って別箇所から共通データを参照・更新
if (pool.IsValid(id))
{
    ref Matrix4x4 matrix = ref pool.Get(id);
    matrix.m03 = 10.0f;
}

// 4. 解放（スロットが default クリアされ、世代が進んで古い id は無効化されます）
pool.Free(id);
```

#### バリエーション
* **Hot / Cool 分離 (`Piece.Pool<HOT, COOL>`):** アクセス頻度の高い構造体を `Get(id)`、低い構造体を `Get2(id)` で別配列に分けて同じ ID で共有できます。
* **世代チェック省略版 (`Piece.UnsafePool<T>`):** `Piece.Id` の代わりに生の `int` インデックスでアクセスします。寿命や ABA 問題を呼び出し側で完全に制御できる場合の高速な選択肢です。

---

### 2. Stock：ユーザ定義クラスのインスタンス再利用

自作クラスのインスタンス自身に次の空き要素へのポインタ（`Next`）を持たせる「侵入型（Intrusive）リンクリスト」方式のプールです。管理用の配列を一切確保せず、ポインタの繋ぎ変えだけで高速に貸出・返却を行います。

#### 使うための条件・注意点
1. **必須条件:** 対象が `class` であり、引数なしコンストラクタ（`new()`）を持ち、**`Piece.IStockable<T>`**（`T Next { get; set; }`）を実装していること。
2. **推奨条件 (`Piece.IResettable`):** 返却時にフィールドを初期状態へ戻すため、`IResettable` を実装してください（`Return` 時に自動で `Reset()` が呼ばれます）。
3. **世代管理とハンドル高速連携 (`Piece.IExistable` / `Piece.IFullHandleable<T>`):** `IStockable<T>` に加えて **`Piece.IExistable`**（`int Age { get; set; }`）を実装するだけで、`Stock<T>` 内部で世代管理付きの専用ストック（`ExistableStock`）が有効になります。これにより `Stock<T>.Rent(out int age)` で世代番号を取得できるようになるほか、型付きの `Piece.Handle<T>` から利用した際にも内部配列を介さず直接 `Stock<T>` で効率的に処理されます（型消去版の `Piece.Handle` まで直接 `Stock<T>` 経路に対応させる場合は **`Piece.IFullHandleable<T>`** を実装します）。
4. **安全性に関する制限:** `Stock<T>.Rent()` / `Return()` 単体では貸出先での世代照合が行われないため、**ABA 問題（返却後に別の用途で再貸出されたインスタンスを古い参照から触ってしまうバグ）や二重解放は防げません**（待機リストの先頭または途中にある要素への二重返却は開発ビルドの Assert で検出されますが、末尾要素や再貸出済み個体への二重返却は防げません）。これらを安全に防ぎたい場合は、`IStockable<T>` と `IExistable`（または `IFullHandleable<T>`）を実装した上で後述の `Piece.Handle<T>` 経由で利用してください。

```csharp
// 基本形：IStockable<T>（必須）＋ IResettable（推奨）
// ※Stock<T> のほか、世代検証なしの UnsafeHandle<T> でもそのまま直接 Stock 経路で動作します
public sealed class EffectTask : Piece.IStockable<EffectTask>, Piece.IResettable
{
    public EffectTask Next { get; set; } // 待機リスト連結用

    public Vector3 Position;
    public Transform FollowTarget;

    public void Reset()
    {
        Position = default;
        FollowTarget = null;
    }
}

// 貸出と返却
EffectTask task = Piece.Stock<EffectTask>.Rent();
task.Position = new Vector3(1f, 2f, 3f);

Piece.Stock<EffectTask>.Return(task); // 自動で Reset() が呼ばれストックに戻る
```

```csharp
// 世代管理対応形：IExistable を追加するだけで Stock の世代付き貸出と型付き Handle<T> の直接連携に対応
public sealed class SafeEffectTask : Piece.IStockable<SafeEffectTask>, Piece.IExistable, Piece.IResettable
{
    public SafeEffectTask Next { get; set; }
    public int Age { get; set; }

    public int EffectId;

    public void Reset() => EffectId = 0;
}

// フル対応形：IFullHandleable<T> を実装すると型消去版の Piece.Handle / Piece.UnsafeHandle でも直接 Stock 経路に対応
public sealed class FullEffectTask : Piece.IFullHandleable<FullEffectTask>
{
    public FullEffectTask Next { get; set; }
    public int Age { get; set; }

    public int EffectId;

    public void Reset() => EffectId = 0;
    public bool IsValid(Piece.Id id) => id.Age == Age;
    public void UnsafeFree(int _) => this.UnsafeFree(); // Stock<FullEffectTask>.Return(this) へ返却
}
```

---

### 3. Piece ハンドル (`Handle` / `Ref.Handle`)：型に応じた自動振り分けとスコープ管理

`IDisposable` を実装した 16 Byte の軽量なハンドル構造体です。`using` による自動解放・返却と世代管理（ABA 問題・二重解放の防止）に対応しており、渡された型の性質を見て内部で最適なプール（`Pool` / `Stock` / クラス用内部プール）へ自動的に振り分けます。

なお、スロットを扱う値型用の `Ref.Handle` 系は **`Alloc` / `Free`**、インスタンスを貸し出すクラス用の `Handle` 系は **`Rent` / `Return`** で操作します（どちらも `using` スコープ終了時の自動 `Dispose()` に対応しています）。

#### A. 値型・構造体を扱う場合：`Piece.Ref.Handle<T>`
* **どういう時に使うか:** 構造体を `using` スコープで一時確保・共有したい時や、`string`・配列などの**参照型フィールドを含む構造体**を安全にプールしたい時。
* **使うための条件:** 特別なインターフェース実装は不要です（参照を含まない構造体は `Pool<T>`、参照を含む構造体は内部ラッパー経由で `Stock` に自動ルーティングされます）。

```csharp
public struct MessagePayload
{
    public string Text; // 参照を含む構造体でもそのまま扱えます
    public int Code;
}

using (var handle = Piece.Ref.Handle<MessagePayload>.Alloc())
{
    ref var data = ref handle.Get();
    data.Text = "Ready";
    data.Code = 200;
} // スコープを抜けると自動で Free() され、参照もクリアされます
```

#### B. クラスインスタンスを扱う場合：`Piece.Handle<T>`
* **どういう時に使うか:** `List<T>` や `StringBuilder` などの標準クラス、または `IStockable<T>` を実装できない外部クラスを再利用したい時。あるいは、`IStockable<T>` と `IExistable` を実装した自作クラスで ABA 問題や二重返却を確実に防ぎたい時。
* **使うための条件:** `class, new()` であること。さらに、返却時のデータ初期化について以下のルールがあります。
  * **`IList` / `IDictionary` / `StringBuilder`:** 標準で自動 `Clear()` されるため、**事前準備なしですぐ使えます**。
  * **一般クラス:** `Piece.IResettable` を実装するか、事前に一度 `Piece.Cleaner<T>.Register(...)` でリセット処理を登録してください（未登録のまま返却すると開発ビルドでは警告ログが出力されます）。
  * **高速化オプション（直接 `Stock<T>` 経路）:** 自作クラスに以下の最小インターフェースを実装すると、内部配列（`BodyPool`）を経由せず `Stock<T>` から直接貸し出される最速経路に切り替わります（不足しているインターフェースがある場合でも、自動的に内部配列プールへフォールバックして安全に動作します）。
    * 型付き `Piece.UnsafeHandle<T>`: **`IStockable<T>`** のみ
    * 型付き `Piece.Handle<T>`: **`IStockable<T>` + `IExistable`**
    * 型消去 `Piece.UnsafeHandle`: **`IStockable<T>` + `IUnsafeNode`**
    * 型消去 `Piece.Handle`: **`IStockable<T>` + `IExistable` + `INode`**（`IFullHandleable<T>` で一括実装可能）

```csharp
// 標準コレクションは準備不要でそのまま using 利用可能（返却時に自動 Clear）
using (var listHandle = Piece.Handle<List<int>>.Rent())
{
    List<int> list = listHandle.Get();
    list.Add(10);
    list.Add(20);
}

// 外部クラスや一般クラスは Cleaner を一度登録しておけば自動リセットされます
public class PathBuffer { public int Count; }

Piece.Cleaner<PathBuffer>.Register(static buf => buf.Count = 0);

using (var bufHandle = Piece.Handle<PathBuffer>.Rent())
{
    bufHandle.Get().Count = 5;
}
```

#### C. 型消去版と Unsafe 版
* **型消去ハンドル (`Piece.Handle` / `Piece.Ref.Handle`):** 型パラメータを持たないハンドルです。異なる型のハンドルを同じ `List<Piece.Handle>` や `List<Piece.Ref.Handle>` などにまとめて保持し、一括で `Return()` / `Free()`（または `Dispose()`）したい場面で使えます（値を取り出す時は `handle.Get<T>()` を呼びます）。
* **世代検証なし (`Piece.UnsafeHandle<T>` / `Piece.Ref.UnsafeHandle<T>` など):** 世代番号の照合を省いてオーバーヘッドを極限まで削ったハンドルです（自作クラスの場合、型付き `UnsafeHandle<T>` は `IStockable<T>` のみ、型消去 `UnsafeHandle` は `IStockable<T>` + `IUnsafeNode` の実装で直接 `Stock<T>` 経路になります）。

---

## エディタ機能・デバッグ

### Piece Monitor

Unity メニューの **`Window > Omochaya > Piece Monitor`** を開くと、Play モード中に使用されているすべての `Pool` / `Stock` / `Handle` の稼働状況をリアルタイムに監視できます。

| カラム | 表示内容 |
| :--- | :--- |
| **Active** | 現在貸出中（未解放）の要素数 |
| **Worst** | Play 開始からの最大同時使用数（事前 `Expand` サイズを決める目安になります） |
| **Capacity** | 現在確保されているスロット容量 |
| **Total Memory** | 確保配列の概算メモリサイズ（クラスインスタンス配列管理の場合は `(ref)` 表示） |
| **Name** | プールの種別と対象型名 |

### リーク検出とログ出力

コードから任意のタイミングで使用状況を出力したり、Play モード終了時のリークチェックを仕込むことができます。

```csharp
// 全プールの稼働状況を Console に出力（forLeak: true にすると未解放があるプールのみ警告出力）
Piece.Dump(forLeak: false);

// Play 終了時に指定の破棄処理を走らせたあと、解放漏れが残っていれば警告ログを出す
Piece.SetCleanUpForFinish(() =>
{
    MyGameManager.DisposeAll();
});
```

### Reload Domain OFF への対応

Project Settings（`Editor > Enter Play Mode Settings`）で **Reload Domain を無効** にしている環境でも、`Piece` 内の全プールは Play 開始時（`SubsystemRegistration`）に自動で初期化されます（`Cleaner<T>` の登録内容は維持されます）。

アプリ側の独自 `static` 変数を同じタイミングでリセットしたい場合は、以下のメソッドに登録できます。

```csharp
Piece.DomainReloadResetter.Register(() =>
{
    myStaticCache.Clear();
});
```

---

## Scripting Define Symbols

`Project Settings > Player > Scripting Define Symbols` に以下のシンボルを追加することで、ビルド用途に応じた挙動を切り替えられます。

| シンボル | 効果 |
| :--- | :--- |
| `OMOCHAYA_DEBUG` | 実機ビルドでも `Piece Monitor` 用の統計計測・リーク検出・アサートを有効にします。 |
| `OMOCHAYA_NO_DEBUG` | Unity エディタ上でもデバッグ計測・`Assert`・各種ログ出力を無効化し、通常の本番ビルドと同等の挙動にします（`RuntimeAssert` と `LogException` は残ります）。 |
| `OMOCHAYA_FULL_TUNE` | エディタや `OMOCHAYA_DEBUG` 定義時も含め、`Assert` / `RuntimeAssert` / 各種ログ・`LogException` をすべて除去し、実行速度を最優先にします（エディタ上の `Piece Monitor` 統計計測自体は残ります）。 |
| `OMOCHAYA_NO_RUNTIME_INIT` | `DomainReloadResetter` の自動実行（`[RuntimeInitializeOnLoadMethod]`）を無効化します（エディタ実行時のみ有効）。定義した場合は、Reload Domain 無効の Play 開始時などに手動で `Piece.DomainReloadResetter.ResetAll()` を呼んでください。 |

---

## サンプル・テスト

Package Manager の `Omochaya Piece` 詳細画面にある **Samples** タブから **Framework Validation & Allocation Tests** をインポートすると、Unity Test Runner 上で全機能の動作検証およびゼロアロケーション検証テストを実行できます。

---

## ライセンス

[MIT License](LICENSE)
