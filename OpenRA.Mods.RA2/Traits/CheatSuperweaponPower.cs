#region Copyright & License Information
/*
 * CheatMenyoo – synced cheat trait on the Player actor.
 *
 * Handles the two cheat orders that have no engine equivalent:
 *   CheatNukeOrder  – fires a NukeLaunch effect at the target position
 *   CheatStormOrder – starts a weather-storm loop driven by ITick on this
 *                     player actor, mirroring WeatherControlSupportPower so
 *                     all SharedRandom calls happen inside the actor-tick
 *                     boundary and are hashed correctly by [Sync] fields.
 *
 * All other cheats (toggles, cash, fog, explore) are issued directly as the
 * real Dev* order strings so DeveloperMode.ResolveOrder handles them in the
 * standard sync-safe way.  The "Cheat used" notification is suppressed by the
 * mod-level FTL override in mods/ra2/languages/rules/en.ftl.
 *
 * ResolveOrder must be fully deterministic — no LocalPlayer reads, no UI
 * calls, no random outside of world.SharedRandom.
 */
#endregion

using System.Linq;
using OpenRA.GameRules;
using OpenRA.Mods.Common.Effects;
using OpenRA.Mods.Common.Traits;
using OpenRA.Mods.RA2.Traits.SupportPowers;
using OpenRA.Traits;

namespace OpenRA.Mods.RA2.Traits
{
	public class CheatSuperweaponPowerInfo : TraitInfo
	{
		public override object Create(ActorInitializer init) => new CheatSuperweaponPower(init.Self);
	}

	public class CheatSuperweaponPower : IResolveOrder, ITick
	{
		public const string NukeOrderString  = "CheatNukeOrder";
		public const string StormOrderString = "CheatStormOrder";

		// ── Storm state ────────────────────────────────────────────────────
		bool stormActive;
		int  stormDuration;
		int  stormHitDelay;
		int  stormScatterDelay;
		WPos stormTargetPos;

		WeatherControlSupportPowerInfo stormInfo;   // loaded once, immutable
		Player stormFiredBy;

		public CheatSuperweaponPower(Actor self)
		{
			// Pre-load the storm trait-info so Tick doesn't have to look it up every frame.
			if (self.World.Map.Rules.Actors.TryGetValue("gaweat", out var actorInfo))
				stormInfo = actorInfo.TraitInfoOrDefault<WeatherControlSupportPowerInfo>();
		}

		// ── Order dispatch ─────────────────────────────────────────────────
		public void ResolveOrder(Actor self, Order order)
		{
			switch (order.OrderString)
			{
				case NukeOrderString:
					if (order.Target.Type != TargetType.Invalid)
						FireNuke(self.World, self.Owner, order.Target.CenterPosition);
					break;

				case StormOrderString:
					if (order.Target.Type != TargetType.Invalid)
						StartStorm(self.World, self.Owner, order.Target.CenterPosition);
					break;
			}
		}

		// ── ITick: drive the weather storm ────────────────────────────────
		public void Tick(Actor self)
		{
			if (!stormActive || stormInfo == null)
				return;

			if (--stormDuration < 0)
			{
				stormActive = false;
				return;
			}

			if (--stormHitDelay < 0)
			{
				stormHitDelay = stormInfo.HitDelay;
				var warheadArgs = new WarheadArgs { SourceActor = self };
				stormInfo.WeaponInfo.Impact(Target.FromPos(stormTargetPos), warheadArgs);
			}

			if (--stormScatterDelay < 0)
			{
				stormScatterDelay = stormInfo.ScatterDelay;
				for (var i = 0; i < stormInfo.ScatterCount; i++)
				{
					var x = self.World.SharedRandom.Next(stormInfo.OffsetsX.X, stormInfo.OffsetsX.Y);
					var y = self.World.SharedRandom.Next(stormInfo.OffsetsY.X, stormInfo.OffsetsY.Y);
					var offset = new WVec(x, y, 0);
					var warheadArgs = new WarheadArgs { SourceActor = self };
					stormInfo.WeaponInfo.Impact(Target.FromPos(stormTargetPos + offset), warheadArgs);
				}
			}

			if (stormInfo.WeaponInfo.Report != null && stormInfo.WeaponInfo.Report.Length != 0)
				Game.Sound.Play(SoundType.World, stormInfo.WeaponInfo.Report.Random(self.World.LocalRandom), stormTargetPos);
		}

		// ── Storm activation ───────────────────────────────────────────────
		void StartStorm(World world, Player firedBy, WPos targetPos)
		{
			if (stormInfo == null)
				return;

			stormFiredBy    = firedBy;
			stormTargetPos  = targetPos;
			stormActive     = true;
			stormDuration   = stormInfo.Duration;
			stormHitDelay   = stormInfo.HitDelay;
			stormScatterDelay = stormInfo.ScatterDelay;

			world.AddFrameEndTask(w =>
			{
				if (!string.IsNullOrEmpty(stormInfo.PaletteEffectType))
					foreach (var pe in w.WorldActor.TraitsImplementing<WeatherPaletteEffect>()
						.Where(p => p.Info.Type == stormInfo.PaletteEffectType))
						pe.Enable(-1);

				Game.Sound.Play(SoundType.UI, stormInfo.LaunchSound);
				Game.Sound.PlayNotification(w.Map.Rules, w.LocalPlayer, "Speech",
					stormInfo.LaunchSpeechNotification, w.LocalPlayer.Faction.InternalName);
			});
		}

		// ── Nuke launch ────────────────────────────────────────────────────
		static void FireNuke(World world, Player firedBy, WPos targetPos)
		{
			if (!world.Map.Rules.Actors.TryGetValue("namisl", out var actorInfo))
				return;

			var nukeInfo = actorInfo.TraitInfoOrDefault<NukePowerInfo>();
			if (nukeInfo == null)
				return;

			var palette = nukeInfo.IsPlayerPalette
				? nukeInfo.MissilePalette + firedBy.InternalName
				: nukeInfo.MissilePalette;

			world.AddFrameEndTask(w =>
			{
				w.Add(new NukeLaunch(
					firedBy,
					nukeInfo.MissileImage,
					nukeInfo.WeaponInfo,
					palette,
					nukeInfo.MissileUp,
					nukeInfo.MissileDown,
					WPos.Zero,
					targetPos,
					nukeInfo.DetonationAltitude,
					nukeInfo.RemoveMissileOnDetonation,
					nukeInfo.FlightVelocity,
					nukeInfo.MissileDelay,
					nukeInfo.FlightDelay,
					true,
					nukeInfo.TrailImage,
					nukeInfo.TrailSequences,
					nukeInfo.TrailPalette,
					nukeInfo.TrailUsePlayerPalette,
					nukeInfo.TrailDelay,
					nukeInfo.TrailInterval));

				Game.Sound.Play(SoundType.UI, nukeInfo.LaunchSound);
				Game.Sound.PlayNotification(w.Map.Rules, w.LocalPlayer, "Speech",
					nukeInfo.LaunchSpeechNotification, w.LocalPlayer.Faction.InternalName);
			});
		}
	}
}
