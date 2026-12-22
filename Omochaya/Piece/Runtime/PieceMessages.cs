// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PieceMessages.cs" company="Omochaya">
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

namespace Omochaya.HiddenPiece
{
    internal static class Messages
    {
#if true
        // ------------------------------------------------------------------------
        // エラー・アサート・例外メッセージ (Exceptions & Assertions)
        // ------------------------------------------------------------------------
        internal static class Exceptions
        {
            internal const string NotStockable = "{0} は IStockable を実装していません";
            internal const string DoubleReturn = "二重返却または不正なReturnです";
            internal const string AgeModifiedInReset = "Reset() 内で Age を変更しないでください";
        }

        // ------------------------------------------------------------------------
        // 警告ログ (Warnings)
        // ------------------------------------------------------------------------
        internal static class Warnings
        {
            internal const string ExpandOnly = "プールは拡張のみ可能です({0} -> {1})";
            internal const string ArrayExpanded = "配列が拡張されました: {0} -> {1}({2}) [{3}]";
            internal const string CleanerNotRegistered = "[Piece] {0} にはリセット処理が未設定のまま再利用されます。";
            internal const string LeakedDetected = "Leaked !!!\n{0}";
        }

        // ------------------------------------------------------------------------
        // エディタUI・メニュー (Editor UI)
        // ------------------------------------------------------------------------
        internal static class EditorUI
        {
            internal const string PieceMonitor_PlayModeOnly = "Playモードに入ると、生成されたプールのリアルタイム状況が表示されます。";
            internal const string PieceMonitor_ColActive = "Active";
            internal const string PieceMonitor_ColWorst = "Worst";
            internal const string PieceMonitor_ColCapacity = "Capacity";
            internal const string PieceMonitor_ColMemory = "Total Memory";
            internal const string PieceMonitor_ColName = "Name";
            internal const string PieceMonitor_StatCount = "Pool Count: {0}";
            internal const string PieceMonitor_StatUsage = "Memory Usage: {0:P}";
            internal const string PieceMonitor_StatMemory = "Total Memory: {0}";
        }

        // ------------------------------------------------------------------------
        // デバッグテキスト・ToStringフォーマット (Debug Info)
        // ------------------------------------------------------------------------
        internal static class DebugInfo
        {
            internal const string TypeUnknown = "Unknown";
            internal const string NoLeaked = "No leaks.";
        }
#else
        // ------------------------------------------------------------------------
        // Exceptions & Assertions
        // ------------------------------------------------------------------------
        internal static class Exceptions
        {
            internal const string NotStockable = "{0} does not implement IStockable.";
            internal const string DoubleReturn = "Double return or invalid Return detected.";
            internal const string AgeModifiedInReset = "Do not modify Age inside Reset().";
        }

        // ------------------------------------------------------------------------
        // Warnings
        // ------------------------------------------------------------------------
        internal static class Warnings
        {
            internal const string ExpandOnly = "Expand() can only increase pool capacity ({0} -> {1}).";
            internal const string ArrayExpanded = "Array expanded: {0} -> {1}({2}) [{3}]";
            internal const string CleanerNotRegistered = "[Piece] {0} is being reused without a registered reset action.";
            internal const string LeakedDetected = "Leaked !!!\n{0}";
        }

        // ------------------------------------------------------------------------
        // Editor UI
        // ------------------------------------------------------------------------
        internal static class EditorUI
        {
            internal const string PieceMonitor_PlayModeOnly = "Real-time pool status will be displayed when entering Play Mode.";
            internal const string PieceMonitor_ColActive = "Active";
            internal const string PieceMonitor_ColWorst = "Worst";
            internal const string PieceMonitor_ColCapacity = "Capacity";
            internal const string PieceMonitor_ColMemory = "Total Memory";
            internal const string PieceMonitor_ColName = "Name";
            internal const string PieceMonitor_StatCount = "Pool Count: {0}";
            internal const string PieceMonitor_StatUsage = "Memory Usage: {0:P}";
            internal const string PieceMonitor_StatMemory = "Total Memory: {0}";
        }

        // ------------------------------------------------------------------------
        // Debug Info
        // ------------------------------------------------------------------------
        internal static class DebugInfo
        {
            internal const string TypeUnknown = "Unknown";
            internal const string NoLeaked = "No leaks.";
        }
#endif
    }
}