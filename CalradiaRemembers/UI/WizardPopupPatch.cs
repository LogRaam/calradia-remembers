// Code written by Gabriel Mailhot, 29/11/2026.
// Gabriel (29/11/2026): "pour que la liste deroulante soit plus longue il suffit d'elargir la fenetre de setup", then "notre
// propre fenetre": the setup guides' choice windows show their explanation above the choices, and the game's own window
// (Native MultiSelectionQueryPopup, 512 x 645) squeezed the list to a row or two. Only the guides' windows change: every other
// choice window of the game and of other mods stays the game's.
//
// The game shows a choice window through GauntletQueryManager.CreateMultiSelectionQuery (decompiled from the installed 1.5.7
// TaleWorlds.MountAndBlade.GauntletUI, 29/11/2026): when no window is open it loads the movie "MultiSelectionQueryPopup" on its
// own layer with its own view model, then focuses the layer and pauses as asked. This prefix does exactly that for a window the
// guides marked, with the movie "CR_WizardQueryPopup" (a copy of the game's prefab, wider and taller). Everything else stays the
// game's: the queue when a window is already open (it calls this method again when its turn comes), focus, pause, hotkeys, the
// close. Any failure falls back to the game's own window.

#region

using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using CalradiaRemembers.Foundation;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.UI
{
   /// <summary>Shows the setup guides' choice windows in a wider window of the mod's own.</summary>
   [HarmonyPatch]
   public static class WizardPopupPatch
   {
      /// <summary>The mod's prefab: the game's MultiSelectionQueryPopup, wider and taller.</summary>
      public const string Movie = "CR_WizardQueryPopup";

      private static readonly ConditionalWeakTable<MultiSelectionInquiryData, object> Ours = new();

      /// <summary>Marks a choice window as a setup guide's, so it opens in the wider window.</summary>
      internal static MultiSelectionInquiryData Mark(MultiSelectionInquiryData data)
      {
         if (data != null) Ours.GetValue(data, _ => new object());

         return data;
      }

      /// <summary>The game's query manager's CreateMultiSelectionQuery, or null when this build does not have it.</summary>
      internal static MethodBase TargetMethod()
         => AccessTools.Method(AccessTools.TypeByName("TaleWorlds.MountAndBlade.GauntletUI.GauntletQueryManager"), "CreateMultiSelectionQuery");

      /// <summary>Skips the patch cleanly when the target does not exist in this game build.</summary>
      private static bool Prepare()
      {
         bool found = TargetMethod() != null;
         if (!found) ModLog.Error("[SETUP] GauntletQueryManager.CreateMultiSelectionQuery not found; the setup guides use the game's own window.");

         return found;
      }

      private static bool Prefix(object __instance, MultiSelectionInquiryData data, bool pauseGameActiveState)
      {
         if (data == null || !Ours.TryGetValue(data, out _)) return true;

         try
         {
            Type manager = __instance.GetType();
            // A window already open: the game queues this one and calls this method again when its turn comes.
            if (AccessTools.Field(manager, "_activeDataSource")?.GetValue(null) != null) return true;

            object vm = AccessTools.Field(manager, "_multiSelectionQueryPopUpVM").GetValue(__instance);
            var layer = (GauntletLayer) AccessTools.Field(manager, "_gauntletLayer").GetValue(__instance);
            AccessTools.Method(vm.GetType(), "SetData").Invoke(vm, new object[] {data});
            object movie = layer.LoadMovie(Movie, (ViewModel) vm);

            AccessTools.Field(manager, "_movie").SetValue(__instance, movie);
            AccessTools.Field(manager, "_activeDataSource").SetValue(null, vm);
            AccessTools.Field(manager, "_activeQueryData").SetValue(null, data);
            AccessTools.Method(manager, "HandleQueryCreated").Invoke(__instance, new object[] {data.SoundEventPath, pauseGameActiveState});

            return false;
         }
         catch (Exception ex)
         {
            ModLog.Error($"[SETUP] the wide guide window could not open, the game's own is used: {ex.GetType().Name}: {ex.Message}");

            return true;
         }
      }
   }
}

namespace CalradiaRemembers.UI
{
   /// <summary>
   ///   Shows the setup guides' text windows (an explanation, and the picture CrWizardImageWidget names) in a wider window of the
   ///   mod's own, the same way WizardPopupPatch does for their choice windows: GauntletQueryManager.CreateQuery loads the movie
   ///   "SingleQueryPopup"; for a window the guides marked it loads "CR_WizardInfoPopup" (the game's prefab, wider, with a
   ///   picture slot). Everything else stays the game's; any failure falls back to the game's window.
   /// </summary>
   [HarmonyPatch]
   public static class WizardInfoPopupPatch
   {
      /// <summary>The mod's prefab: the game's SingleQueryPopup, wider, with a picture above the text.</summary>
      public const string Movie = "CR_WizardInfoPopup";

      private static readonly ConditionalWeakTable<InquiryData, object> Ours = new();

      /// <summary>Marks a text window as a setup guide's, so it opens in the wider window.</summary>
      internal static InquiryData Mark(InquiryData data)
      {
         if (data != null) Ours.GetValue(data, _ => new object());

         return data;
      }

      /// <summary>The game's query manager's CreateQuery, or null when this build does not have it.</summary>
      internal static MethodBase TargetMethod()
         => AccessTools.Method(AccessTools.TypeByName("TaleWorlds.MountAndBlade.GauntletUI.GauntletQueryManager"), "CreateQuery",
                               new[] {typeof(InquiryData), typeof(bool), typeof(bool)});

      private static bool Prepare()
      {
         bool found = TargetMethod() != null;
         if (!found) ModLog.Error("[SETUP] GauntletQueryManager.CreateQuery not found; the setup guides' text windows use the game's own.");

         return found;
      }

      private static bool Prefix(object __instance, InquiryData data, bool pauseGameActiveState)
      {
         if (data == null || !Ours.TryGetValue(data, out _)) return true;

         try
         {
            Type manager = __instance.GetType();
            if (AccessTools.Field(manager, "_activeDataSource")?.GetValue(null) != null) return true;

            object vm = AccessTools.Field(manager, "_singleQueryPopupVM").GetValue(__instance);
            var layer = (GauntletLayer) AccessTools.Field(manager, "_gauntletLayer").GetValue(__instance);
            AccessTools.Method(vm.GetType(), "SetData").Invoke(vm, new object[] {data});
            object movie = layer.LoadMovie(Movie, (ViewModel) vm);

            AccessTools.Field(manager, "_movie").SetValue(__instance, movie);
            AccessTools.Field(manager, "_activeDataSource").SetValue(null, vm);
            AccessTools.Field(manager, "_activeQueryData").SetValue(null, data);
            AccessTools.Method(manager, "HandleQueryCreated").Invoke(__instance, new object[] {data.SoundEventPath, pauseGameActiveState});

            return false;
         }
         catch (Exception ex)
         {
            ModLog.Error($"[SETUP] the wide guide text window could not open, the game's own is used: {ex.GetType().Name}: {ex.Message}");

            return true;
         }
      }
   }
}
