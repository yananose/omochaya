# Omochaya Piece

**Omochaya Piece** (`com.omochaya.piece`) は、Unity 向けに設計された**定常ゼロアロケーション・世代管理付きの高性能オブジェクトプール＆侵入型ストックライブラリ**です。

GC（ガベージコレクション）スパイクを徹底的に排除しつつ、世代管理（Generation Age）によって「解放済みスロットへの誤アクセス（ABA問題）」を安全に検出します。

---

## 主な特徴

- **定常ゼロアロケーション:** 事前確保および自動拡張後は、割り当て（`Alloc` / `Rent`）と解放（`Free` / `Return`）でヒープアロケーションが一切発生しません。
- **世代管理による安全性 (`Piece.Id`):** プール内のスロットごとに世代番号（`Age`）を保持し、解放済みIDに対する二重解放や不正アクセスを防止します。
- **Hot / Cool データ分離プール (`Piece.Pool<HOT, COOL>`):** 頻繁にアクセスするデータ（Hot）と低頻度データ（Cool）を別配列に分離し、CPUキャッシュ効率を最大化します。
- **侵入型リンクリストストック (`Piece.Stock<T>`):** クラスインスタンスを配列に格納せず、オブジェクト自身の `Next` プロパティを繋ぐことで管理用メモリゼロの高速プールを実現します。
- **型を問わない統合ハンドル (`Piece.Handle` / `Piece.Ref.Handle`):** 値型・参照を含む構造体・クラスインスタンスを同じ `using` スコープや型消去ハンドルで統一的に扱えます。
- **リアルタイムメモリ＆リーク監視 (`Piece Monitor`):** エディタ上で各プールの使用数・ピーク数（Worst）・確保バイト数をリアルタイム可視化し、Play終了時のリーク検出も行えます。

---

## 動作環境

* **Tested on:** Unity 6.3
* **Language:** C# 9.0 以上

> **Note:**
> 本フレームワークは C# 9.0 の機能や `System.Runtime.CompilerServices.Unsafe` などを利用しているため、理論上は **Unity 2022.3 LTS 以降** で動作します。

---

## インストール

Unity Package Manager（`Window > Package Manager`）の `+` ボタンから **Add package from git URL...** を選択し、以下の URL を入力してください。

```text
https://github.com/yananose/omochaya.git?path=/Omochaya/Piece#piece/2.0.0
```

---

## 基本的な使い方

公開 API はすべて `Omochaya` 名前空間に定義されています。

```csharp
using Omochaya;
```

### 1. 構造体プール (`Piece.Pool<T>` / `Piece.Pool<HOT, COOL>`)

参照を含まない構造体は `Piece.Pool<T>.Shared` を使用します。

```csharp
public struct BulletData
{
    public Vector3 Position;
    public Vector3 Velocity;
}

// 初期容量の事前確保（任意）
Piece.Pool<BulletData>.Shared.Expand(256);

// 割り当てとデータ書き込み
var pool = Piece.Pool<BulletData>.Shared;
Piece.Id id = pool.Alloc();
pool.Get(id) = new BulletData { Position = Vector3.zero, Velocity = Vector3.forward };

// 有効性チェックと参照取得
if (pool.IsValid(id))
{
    ref var bullet = ref pool.Get(id);
    bullet.Position += bullet.Velocity * Time.deltaTime;
}

// 解放（世代が進行し、元の id.IsValid は false になります）
pool.Free(id);
```

頻繁にアクセスするデータとそうでないデータを分けたい場合は `Piece.Pool<HOT, COOL>` を使用します。

```csharp
var pool = Piece.Pool<TransformHotData, MetadataCoolData>.Shared;
Piece.Id id = pool.Alloc();
pool.Get(id) = hotData;   // Hot 配列へアクセス
pool.Get2(id) = coolData; // Cool 配列へアクセス
pool.Free(id);
```

> **⚠️ 重要：配列拡張時の参照無効化リスク**
> `pool.Get(id)` や `pool.UnsafeGet(index)` で取得した `ref` 変数をローカル変数に保持したまま、同じプールに対して `Alloc()` を呼ばないでください。プール容量が自動拡張（`Array.Resize`）された場合、保持していた参照が古い配列を指したままになりデータの不整合を引き起こします。

---

### 2. 侵入型ストック (`Piece.Stock<T>`)

`Piece.IStockable<T>` を実装したクラスは、`Piece.Stock<T>` によって追加の配列やラッパーなしで再利用できます。`Piece.IResettable` をあわせて実装すると、返却時に自動で `Reset()` が呼ばれます。

```csharp
public sealed class EffectNode : Piece.IStockable<EffectNode>, Piece.IResettable
{
    public EffectNode Next { get; set; }
    public int EffectId;

    public void Reset()
    {
        EffectId = 0;
    }
}

// 貸出と返却
var node = Piece.Stock<EffectNode>.Rent();
node.EffectId = 101;
Piece.Stock<EffectNode>.Return(node);
```

---

### 3. 統合ハンドル (`Piece.Ref.Handle<T>` / `Piece.Handle<T>`)

`using` ブロックによる自動解放や、型消去（`Piece.Ref.Handle` / `Piece.Handle`）が必要な場合は統合ハンドルを使用します。参照を含む構造体や一般クラスも内部で自動的に `Stock` または `BodyPool` へ振り分けられます。

```csharp
// 構造体・値型用ハンドル（参照を含む構造体にも対応）
using (var handle = Piece.Ref.Handle<MyStruct>.Alloc())
{
    handle.Get().Value = 42;
} // スコープを抜けると自動で Free()

// 任意のクラスインスタンス用ハンドル
Piece.Cleaner<List<int>>.Register(static list => list.Clear()); // 独自リセット処理の登録（IList / IDictionary / StringBuilder は標準対応済み）

using (var listHandle = Piece.Handle<List<int>>.Alloc())
{
    listHandle.Get().Add(100);
}
```

---

## エディタ機能・デバッグ

### Piece Monitor

Unity メニューの **`Window > Omochaya > Piece Monitor`** から、Play モード中に稼働している全プール・ストックの状態をリアルタイムで確認できます。

| カラム | 内容 |
| :--- | :--- |
| **Active** | 現在貸出中（使用中）の要素数 |
| **Worst** | Play 開始以降に記録した最大同時使用数（事前確保サイズの目安） |
| **Capacity** | 現在確保されている配列容量 |
| **Total Memory** | 確保しているメモリ概算サイズ（参照型インスタンスの場合は `(ref)`） |
| **Name** | 種別と型名 |

### リーク検出とダンプ出力

```csharp
// 現在の全プールの使用状況を Console に出力
Piece.Dump();

// Play 終了時にクリーンアップ処理を実行し、未解放の要素があれば警告ログを出力
Piece.SetCleanUpForFinish(() =>
{
    MySystem.DisposeAll();
});
```

### Reload Domain OFF への対応

Project Settings の Enter Play Mode Settings で **Reload Domain を無効** にしている場合でも、`Piece` 内部の全 `static` プールは Play 開始時（`SubsystemRegistration`）に自動リセットされます。

自作の `static` キャッシュを同様のタイミングでリセットしたい場合は、以下で登録できます。

```csharp
Piece.DomainReloadResetter.Register(() =>
{
    myStaticCache.Clear();
});
```

---

## Scripting Define Symbols

プロジェクトの `Project Settings > Player > Scripting Define Symbols` に以下のシンボルを設定することで、ビルド構成に応じたデバッグ・最適化の切り替えが可能です。

| シンボル | 説明 |
| :--- | :--- |
| `OMOCHAYA_DEBUG` | 実機ビルド（非エディタ環境）でも `Piece Monitor` 用の計測やアサートを有効化します。 |
| `OMOCHAYA_NO_DEBUG` | エディタ上でもデバッグ計測やアサートをすべて無効化し、製品版と同等の挙動・ゼロアロケーション計測を行います。 |
| `OMOCHAYA_FULL_TUNE` | リリースビルド時の `RuntimeAssert` や `LogException` も完全に除去し、実行速度を最優先にします。 |
| `OMOCHAYA_NO_RUNTIME_INIT` | `DomainReloadResetter` の自動登録（`[RuntimeInitializeOnLoadMethod]`）を無効化します。定義した場合は、ゲームの初期化処理の冒頭で手動で `Piece.DomainReloadResetter.ResetAll();` を呼び出してください。 |

---

## サンプル・テスト

Package Manager の `Omochaya Piece` ページにある **Samples** タブから **Framework Validation & Allocation Tests** をインポートすると、Unity Test Framework（Test Runner）で各種プール・ハンドルの動作検証およびゼロアロケーションテストを実行できます。

---

## ライセンス

[MIT License](LICENSE)
