// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StoryTweenDebug.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
// 
// 
// </summary>
// --------------------------------------------------------------------------------------------------------------------

// #define STORY_NO_DEBUG
// ↑ここのコメントアウトを外すと簡易的にエディタ上でも Story をある程度製品版のロジックで動作させることができます
// が、Story を完全に製品版ロジックで動作させるには Scripting Define Symbols に STORY_NO_DEBUG を追加してください

// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
// これ以降は間接的に使用されます。利用者が直接使用することは想定していません
// 〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜〜
namespace Omochaya.HiddenStoryTween
{
    internal static class StoryTweenDev
    {

#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG

#else // (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG

#endif // (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG

    }
}
