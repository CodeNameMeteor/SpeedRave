using HarmonyLib;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedRave.Patches
{
    static class AutoSplitterPatchs
    {
        [HarmonyPatch(typeof(SceneManager), "LoadScene", new Type[] { typeof(string) })]
        [HarmonyPrefix]
        static void SceneManagerLoadScenePatch(string sceneName)
        {
            if (sceneName != "TitleScreen")
            {
                Autosplitter.NotifyLoadingStarted();
            }
        }

        [HarmonyPatch(typeof(DoorBehavior), "OnTriggerEnter")]
        [HarmonyPrefix]
        static bool DoorBehaviorOnTriggerEnterPatch(Collider other)
        {
            if (other != null && other.CompareTag("Player"))
            {
                Autosplitter.NotifyLoadingStarted();
            }
            return true;
        }

        [HarmonyPatch(typeof(EndingTeleporter), "OnTriggerEnter")]
        [HarmonyPrefix]
        static bool EndingTeleporterOnTriggerEnterPatch(Collider other)
        {
            if (other != null && other.CompareTag("Player"))
            {
                Autosplitter.NotifyLoadingStarted();
            }
            return true;
        }

        [HarmonyPatch(typeof(DoorBehavior), "Start")]
        [HarmonyPrefix]
        static bool DoorBehaviorStartPatch()
        {
            Autosplitter.NotifyLoadingFinished();
            return true;
        }
    }
}
