# Omochaya Unity Libraries

Unity での GC Alloc（ガベージコレクションによるメモリ割り当て）を極限まで抑え、高速・安全に動作する自作ライブラリ群のリポジトリです。  
すべてのパッケージは外部のサードパーティ製ライブラリへの依存がなく、`unsafe` コード許可（`allowUnsafeCode`）を有効にせずそのまま利用できます。

## 📦 収録ライブラリ (Packages)

| ライブラリ | パッケージ名 | 依存先 | 概要 | ドキュメント |
| :--- | :--- | :--- | :--- | :--- |
| **Piece** | `com.omochaya.piece` | なし | GC Alloc を最小化するデータ共有プールおよび侵入型インスタンス再利用ライブラリ | [README](./Omochaya/Piece/README.md) |
| **Story** | `com.omochaya.story` | `Piece` | コルーチンを置き換える定常ゼロアロケーション非同期タスクエンジン | [README](./Omochaya/Story/README.md) |
| **StoryTween** | `com.omochaya.story.tween` | `Piece`, `Story` | 完全構造体ベース・定常ゼロアロケーションの Tween エンジン | [README](./Omochaya/StoryTween/README.md) |

## 🚀 インストール方法

Unity Package Manager（`Window > Package Manager`）左上の `+` ボタンから **Add package from git URL...** を選び、使用するパッケージの URL を登録してください。

> **Note:** Git URL から導入する場合、依存パッケージは自動インストールされません。表の上（依存先）から順に追加してください。

```text
https://github.com/yananose/omochaya.git?path=/Omochaya/Piece#piece/2.0.0
https://github.com/yananose/omochaya.git?path=/Omochaya/Story#story/2.0.0
https://github.com/yananose/omochaya.git?path=/Omochaya/StoryTween#story.tween/2.0.0
```

詳しい使い方やサンプルについては、各ライブラリの README をご覧ください。

## 🛠 動作環境

* **Tested on:** Unity 6.3
* **Language:** C# 9.0 以上

> **Note:**
> 本フレームワークは C# 9.0 の機能や `System.Runtime.CompilerServices.Unsafe`、`GameObject.InstantiateAsync` などを利用しているため、**Unity 2022.3 LTS (2022.3.20f1) 以降** で動作します。

## 📄 ライセンス

[MIT License](./LICENSE)
