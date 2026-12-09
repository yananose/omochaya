// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryTweenMessages.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Centralizes all system messages, warnings, and UI text to facilitate future localization.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜

namespace Omochaya.HiddenStoryTween
{
    internal static class Messages
    {
#if true
        // ------------------------------------------------------------------------
        // エラー・アサート・例外メッセージ (Exceptions & Assertions)
        // ------------------------------------------------------------------------
        internal static class Exceptions
        {
            internal const string CannotNormalizeEase = "始点と終点が近すぎるため正規化できません。";
            internal const string CannotStitchEase = "傾きが相反するイージング関数同士は縫い合わせる（Stitch）ことができません。";
            internal const string TimeCacheInjectionFailed = "[TimeCache] プレイヤーループへの挿入に失敗しました。";
        }

        // ------------------------------------------------------------------------
        // 警告ログ (Warnings)
        // ------------------------------------------------------------------------
        internal static class Warnings
        {
            internal const string TimeRewoundA = "巻き戻ってるので実行しない(A)：{0}";
            internal const string TimeRewoundB = "巻き戻ってるので実行しない(B)：{0}";
            internal const string SkippedUnexecutedFrames = "実行してないフレームがあったので飛ばす：{0}";
            internal const string AdjustedUnexecutedFrames = "1フレーム以上過去の開始時刻が指定されたので補正する：{0}";
            internal const string MovementDurationChanged = "移動期間が変化しました。";
        }

        // ------------------------------------------------------------------------
        // エディタUI・メニュー (Editor UI)
        // ------------------------------------------------------------------------
        internal static class EditorUI
        {
        }

        // ------------------------------------------------------------------------
        // デバッグテキスト・ToStringフォーマット (Debug Info)
        // ------------------------------------------------------------------------
        internal static class DebugInfo
        {
        }
#else
        // ------------------------------------------------------------------------
        // Exceptions & Assertions
        // ------------------------------------------------------------------------
        internal static class Exceptions
        {
            internal const string CannotNormalizeEase = "Cannot normalize because the start and end points are too close.";
            internal const string CannotStitchEase = "Cannot stitch easing functions with opposing slopes.";
            internal const string TimeCacheInjectionFailed = "[TimeCache] Failed to inject into the PlayerLoop.";
        }

        // ------------------------------------------------------------------------
        // Warnings
        // ------------------------------------------------------------------------
        internal static class Warnings
        {
            internal const string TimeRewoundA = "Time has rewound, execution skipped (A): {0}";
            internal const string TimeRewoundB = "Time has rewound, execution skipped (B): {0}";
            internal const string SkippedUnexecutedFrames = "Skipping unexecuted frames: {0}";
            internal const string AdjustedUnexecutedFrames = ": {0}";
            internal const string MovementDurationChanged = "Movement duration has changed.";
        }

        // ------------------------------------------------------------------------
        // Editor UI
        // ------------------------------------------------------------------------
        internal static class EditorUI
        {
        }

        // ------------------------------------------------------------------------
        // Debug Info
        // ------------------------------------------------------------------------
        internal static class DebugInfo
        {
        }
#endif
    }
}
