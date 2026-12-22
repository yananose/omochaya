# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-15

### Added
- **Initial Package Release (`com.omochaya.piece`):**
  - `Omochaya Story` (`1.3.0`) のメモリプール基盤から独立し、汎用オブジェクトプール＆侵入型ストックパッケージとして新規リリース。
- **Pooling & Intrusive Stock:**
  - 世代管理ID（`Piece.Id`）によるABA問題検出付きの構造体プール（`Piece.Pool<T>`, `Piece.Pool<HOT, COOL>`）および高速アンセーフプール（`Piece.UnsafePool<T>`）を提供。
  - 追加配列不要の侵入型リンクリストストックおよび最小構成から段階的に実装できるライフサイクルインターフェース（`Piece.Stock<T>`, `Piece.IStockable<T>`, `Piece.IExistable`, `Piece.IResettable`, `Piece.INode`, `Piece.IUnsafeNode`, `Piece.IFullHandleable<T>`）を提供。
  - 値型・参照含有構造体・一般クラスを統一的に扱う統合ハンドル（`Piece.Handle<T>`, `Piece.Handle`, `Piece.UnsafeHandle<T>`, `Piece.UnsafeHandle`, `Piece.Ref.Handle<T>`, `Piece.Ref.Handle`, `Piece.Ref.UnsafeHandle<T>`, `Piece.Ref.UnsafeHandle`）および再利用時クリーナー登録（`Piece.Cleaner<T>`）を提供。
- **Editor & Diagnostics:**
  - リアルタイムでプール使用状況・ピーク数・確保メモリを可視化するエディタ拡張「Piece Monitor」（`Window > Omochaya > Piece Monitor`）を提供。
  - Play 終了時のリーク検出・ダンプ機能（`Piece.Dump`, `Piece.SetCleanUpForFinish`）を提供。
  - Reload Domain 無効環境に対応するためのリセット機構（`Piece.DomainReloadResetter`）を提供。
- **Scripting Define Symbols & Samples:**
  - `OMOCHAYA_DEBUG`, `OMOCHAYA_NO_DEBUG`, `OMOCHAYA_FULL_TUNE`, `OMOCHAYA_NO_RUNTIME_INIT` によるビルド最適化に対応。
  - UPM からインポート可能な動作検証およびゼロアロケーションテスト一式（`Framework Validation & Allocation Tests`）を同梱。