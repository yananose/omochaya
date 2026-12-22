# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-09

### Added
- **Initial Package Release (`com.omochaya.story.tween`):**
  - `Omochaya Story` (`1.3.0`) の Tween 機能から独立し、専用パッケージとして新規リリース。
- **Zero-Allocation Tween Engine:**
  - 構造体ベースの汎用 Tween 生成（`StoryTween.Create`, `StoryTween.CreateUnscaled`, `StoryTween.IUpdater`）および連続スケジュール用の時刻取得（`StoryTween.GetStart`, `StoryTween.GetUnscaledStart`）を提供。
  - 構造体イージング（`StoryTween.Ease`, `EaseFast`, `EaseCompact`, `Curve`, `PowAcc`, `PowDec`, `Stitch`, `Reverse`, `Fix`, `FromTo`, `ToEase`）を提供。
  - Unity 主要コンポーネント（`Transform`, `RectTransform`, `CanvasGroup`, `Graphic`, `SpriteRenderer`, `Image`, `Slider`, `TMP_Text`, `Camera`, `AudioSource`）向けのゼロアロケーション補間拡張（`Tween*` / `To` / `By` / `Set` / `Interval` / `Speed` / `UnscaledInterval` / `UnscaledSpeed`）を提供。
- **Scripting Define Symbols & Samples:**
  - コードサイズ・実行速度チューニング用シンボル（`OMOCHAYA_TWEEN_EASE_COMPACT`, `OMOCHAYA_TWEEN_MOVER_FAST`）および共通最適化シンボルに対応。
  - UPM からインポート可能な動作検証およびゼロアロケーションテスト一式（`Framework Validation & Allocation Tests`）を同梱。

### Changed *(from `com.omochaya.story` 1.3.0)*
- **公開 API の独立:**
  - エントリーポイントを `Story` から `StoryTween` クラスへ変更（`Story.Tween()` → `StoryTween.Create()`、`Story.Ease` → `StoryTween.Ease`、`Story.GetStart()` → `StoryTween.GetStart()`）。
- **オーナー指定方式の統一と高速化:**
  - キャリア生成時のコンポーネント自動取得・オーナー自動設定を廃止し、`Story` 本体と同様に `.Start(owner)` または `.At(owner)` でオーナーコンポーネントを明示指定する仕様へ統一。
- **時刻キャッシュの統一:**
  - フレーム時刻キャッシュの参照先を `Story.Time` へ統一。
- **その他:**
  - コンポーネント操作系 Tween における対象コンポーネント破棄時の安全停止処理を追加。

