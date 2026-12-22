// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryTweenDebug.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
//   Defines internal diagnostic tools, validation utilities, and custom assertion systems
//   for the zero-allocation tweening engine.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// #define OMOCHAYA_NO_DEBUG
// ↑ここのコメントアウトを外すと簡易的にエディタ上でも Omochaya をある程度製品版のロジックで動作させることができます
// が、Omochaya を完全に製品版ロジックで動作させるには Scripting Define Symbols に OMOCHAYA_NO_DEBUG を追加してください

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStoryTween
{
    internal static class StoryTweenDev
    {

#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

#else // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

#endif // (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG

    }
}
