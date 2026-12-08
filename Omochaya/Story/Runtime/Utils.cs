// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Utils.cs" company="Omochaya">
//   Copyright (c) 2026 Omochaya. All rights reserved.
//   Licensed under the MIT License. See LICENSE in the project root for license information.
// </copyright>
// <summary>
// 
// 
// </summary>
// --------------------------------------------------------------------------------------------------------------------
namespace Omochaya
{
    using System.Collections.Generic;
    using Omochaya.HiddenStory;

    public static partial class Utils
    {

        public static class DomainReloadResetter
        {
#if UNITY_EDITOR
            static readonly List<System.Action> resetActions = new();

            internal static void Register(System.Action resetAction) => resetActions.Add(resetAction);

#if STORY_NO_RUNTIME_INIT
#else
            [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
#endif
            public static void ResetAll()
            {
#if (STORY_DEBUG || UNITY_EDITOR) && !STORY_NO_DEBUG
                IPieceMonitorForDebug.Monitors.Clear();
#endif
                var count = resetActions.Count; // action中に追加されてもいいように
                for (var i=0; i<count; ++i) { resetActions[i](); }
            }
#else
            [System.Diagnostics.Conditional("DUMMY")] public static void ResetAll() { }
            [System.Diagnostics.Conditional("DUMMY")] internal static void Register(System.Action _) { }
#endif
        }

    }
}
