#region Copyright & License Information
/*
 * CheatMenyoo - RA2 Mod cheat panel
 *
 * Toggle/cash cheats issue the real Dev* order strings so they go through
 * DeveloperMode.ResolveOrder — the standard sync-safe path the engine uses.
 * The "Cheat used" notification is suppressed by the mod-level FTL override.
 *
 * Nuke and Storm still use CheatSuperweaponPower because the engine has no
 * built-in order for firing superweapons at an arbitrary map position.
 */
#endregion

using System.Reflection;
using OpenRA.Mods.Common.Traits;
using OpenRA.Mods.Common.Widgets;
using OpenRA.Mods.RA2.Orders;
using OpenRA.Mods.RA2.Traits;
using OpenRA.Traits;
using OpenRA.Widgets;

namespace OpenRA.Mods.RA2.Widgets.Logic
{
	public class CheatMenyooLogic : ChromeLogic
	{
		// Reflection handles — read-only, used only for IsChecked display (UI only, not game state).
		// We read the private backing fields directly because the public properties gate on
		// DeveloperMode.Enabled, which may be false on the opponent's machine; using the raw
		// fields gives us the true toggle state for display purposes.
		static readonly FieldInfo FieldFastCharge     = typeof(DeveloperMode).GetField("fastCharge",     BindingFlags.Instance | BindingFlags.NonPublic);
		static readonly FieldInfo FieldFastBuild      = typeof(DeveloperMode).GetField("fastBuild",      BindingFlags.Instance | BindingFlags.NonPublic);
		static readonly FieldInfo FieldAllTech        = typeof(DeveloperMode).GetField("allTech",        BindingFlags.Instance | BindingFlags.NonPublic);
		static readonly FieldInfo FieldUnlimitedPower = typeof(DeveloperMode).GetField("unlimitedPower", BindingFlags.Instance | BindingFlags.NonPublic);
		static readonly FieldInfo FieldDisableShroud  = typeof(DeveloperMode).GetField("disableShroud",  BindingFlags.Instance | BindingFlags.NonPublic);

		[ObjectCreator.UseCtor]
		public CheatMenyooLogic(Widget widget, World world)
		{
			var playerActor = world.LocalPlayer.PlayerActor;
			var devTrait    = playerActor.Trait<DeveloperMode>();

			// Helper: issue a no-target synced order to our player actor
			void Issue(string orderString, uint extraData = 0) =>
				world.IssueOrder(new Order(orderString, playerActor, false) { ExtraData = extraData });

			// ── Give $200,000 ─────────────────────────────────────────────
			var give200k = widget.GetOrNull<ButtonWidget>("CM_GIVE_200K");
			if (give200k != null)
				give200k.OnClick = () => Issue("DevGiveCash", 200000);

			// ── Unlimited Power ───────────────────────────────────────────
			var unlimitedPower = widget.GetOrNull<CheckboxWidget>("CM_UNLIMITED_POWER");
			if (unlimitedPower != null)
			{
				unlimitedPower.IsChecked = () => ReadBool(devTrait, FieldUnlimitedPower);
				unlimitedPower.OnClick   = () => Issue("DevUnlimitedPower");
			}

			// ── Instant Charge ────────────────────────────────────────────
			var instantCharge = widget.GetOrNull<CheckboxWidget>("CM_INSTANT_CHARGE");
			if (instantCharge != null)
			{
				instantCharge.IsChecked = () => ReadBool(devTrait, FieldFastCharge);
				instantCharge.OnClick   = () => Issue("DevFastCharge");
			}

			// ── Instant Build ─────────────────────────────────────────────
			var instantBuild = widget.GetOrNull<CheckboxWidget>("CM_INSTANT_BUILD");
			if (instantBuild != null)
			{
				instantBuild.IsChecked = () => ReadBool(devTrait, FieldFastBuild);
				instantBuild.OnClick   = () => Issue("DevFastBuild");
			}

			// ── Build Everything ──────────────────────────────────────────
			var allTech = widget.GetOrNull<CheckboxWidget>("CM_ALL_TECH");
			if (allTech != null)
			{
				allTech.IsChecked = () => ReadBool(devTrait, FieldAllTech);
				allTech.OnClick   = () => Issue("DevEnableTech");
			}

			// ── Reveal Fog ────────────────────────────────────────────────
			var revealFog = widget.GetOrNull<CheckboxWidget>("CM_REVEAL_FOG");
			if (revealFog != null)
			{
				revealFog.IsChecked = () => ReadBool(devTrait, FieldDisableShroud);
				revealFog.OnClick   = () => Issue("DevVisibility");
			}

			// ── Explore Full Map ──────────────────────────────────────────
			var clearShroud = widget.GetOrNull<ButtonWidget>("CM_CLEAR_SHROUD");
			if (clearShroud != null)
				clearShroud.OnClick = () => Issue("DevGiveExploration");

			// ── Superweapon targeting ─────────────────────────────────────
			bool nukeTargeting  = false;
			bool stormTargeting = false;

			void IssueAtPos(string orderString, WPos pos) =>
				world.IssueOrder(new Order(orderString, playerActor,
					Target.FromPos(pos), false));

			// ── Send Nuclear Bomb ─────────────────────────────────────────
			var sendNuke = widget.GetOrNull<ButtonWidget>("CM_SEND_NUKE");
			if (sendNuke != null)
			{
				sendNuke.IsHighlighted = () => nukeTargeting;
				sendNuke.OnClick = () =>
				{
					if (nukeTargeting) { world.CancelInputMode(); nukeTargeting = false; return; }
					nukeTargeting  = true;
					stormTargeting = false;
					world.OrderGenerator = new CheatTargetOrderGenerator(
						"nuke",
						pos => { nukeTargeting = false; IssueAtPos(CheatSuperweaponPower.NukeOrderString, pos); },
						() => nukeTargeting = false);
				};
			}

			// ── Send Weather Storm ────────────────────────────────────────
			var sendStorm = widget.GetOrNull<ButtonWidget>("CM_SEND_STORM");
			if (sendStorm != null)
			{
				sendStorm.IsHighlighted = () => stormTargeting;
				sendStorm.OnClick = () =>
				{
					if (stormTargeting) { world.CancelInputMode(); stormTargeting = false; return; }
					stormTargeting = true;
					nukeTargeting  = false;
					world.OrderGenerator = new CheatTargetOrderGenerator(
						"weatherstorm",
						pos => { stormTargeting = false; IssueAtPos(CheatSuperweaponPower.StormOrderString, pos); },
						() => stormTargeting = false);
				};
			}
		}

		// Read a private bool field for display only — does NOT modify game state
		static bool ReadBool(DeveloperMode devTrait, FieldInfo field)
			=> field != null && (bool)field.GetValue(devTrait);
	}
}
