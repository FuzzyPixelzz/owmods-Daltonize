using System.Reflection;
using System.Collections.Generic;

using UnityEngine;
using HarmonyLib;
using OWML.ModHelper;

namespace SilvaTimes;
public class SilvaTimes : ModBehaviour
{
	private static AudioClip fixedMusic, newMusic;
	private const int EOT  = (int)AudioType.EndOfTime;
	private const int EOTE = (int)AudioType.EndOfTime_Dream;

	private static readonly AccessTools.FieldRef<AudioManager, Dictionary<int, AudioLibrary.AudioEntry>> AudioLibraryRef =
		AccessTools.FieldRefAccess<AudioManager, Dictionary<int, AudioLibrary.AudioEntry>>("_audioLibraryDict");
	
	private void Start()
	{
		if (!fixedMusic)
			fixedMusic = ModHelper.Assets.GetAudio("endtimes.mp3");
		if (!newMusic)
			newMusic = ModHelper.Assets.GetAudio("snowfall.mp3");
		new Harmony("FuzzyPixelzz.SilvaTimes").PatchAll(Assembly.GetExecutingAssembly());
	}

	[HarmonyPatch(typeof(AudioManager), nameof(AudioManager.Awake))]
	private static class AudioManagerPatch
	{
		private static void Postfix(AudioManager __instance)
		{
			if (AudioLibraryRef(__instance) is { } dict)
			{
				if (fixedMusic)
					dict[EOT]  = new(AudioType.EndOfTime, new[] {fixedMusic});
				if (newMusic)
					dict[EOTE] = new(AudioType.EndOfTime_Dream, new[] {newMusic});
			}
		}
	}

	[HarmonyPatch(typeof(AudioLibrary), nameof(AudioLibrary.BuildAudioEntryDictionary))]
	private static class AudioLibraryPatch
	{
		private static void Postfix(ref Dictionary<int, AudioLibrary.AudioEntry> __result)
		{
			if (__result != null)
			{
				if (fixedMusic)
					__result[EOT]  = new(AudioType.EndOfTime, new[] {fixedMusic});
				if (newMusic)
					__result[EOTE] = new(AudioType.EndOfTime_Dream, new[] {newMusic});
			}
		}
	}
}
