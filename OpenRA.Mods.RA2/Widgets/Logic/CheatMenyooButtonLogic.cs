#region Copyright & License Information
/*
 * CheatMenyoo – hidden hotkey logic.
 * Opens/closes the CHEATMENYOO_PANEL when the ToggleCheatPanel hotkey is pressed.
 * No visible button – the panel is only accessible via keyboard shortcut.
 */
#endregion

using OpenRA.Mods.Common.Widgets;
using OpenRA.Widgets;

namespace OpenRA.Mods.RA2.Widgets.Logic
{
	public class CheatMenyooButtonLogic : ChromeLogic
	{
		Widget currentPanel;

		[ObjectCreator.UseCtor]
		public CheatMenyooButtonLogic(Widget widget, ModData modData, World world)
		{
			var menuRoot = Ui.Root.Get("MENU_ROOT");
			var hotkey = modData.Hotkeys["ToggleCheatPanel"];

			var keyHandler = widget.Get<LogicKeyListenerWidget>("CHEATMENYOO_KEYHANDLER");
			keyHandler.AddHandler(e =>
			{
				if (e.Event != KeyInputEvent.Down || !hotkey.IsActivatedBy(e))
					return false;

				TogglePanel(world, menuRoot);
				return true;
			});
		}

		void TogglePanel(World world, Widget menuRoot)
		{
			if (currentPanel != null)
			{
				menuRoot.RemoveChild(currentPanel);
				currentPanel = null;
				return;
			}

			currentPanel = Game.LoadWidget(world, "CHEATMENYOO_PANEL", menuRoot, new WidgetArgs
			{
				{
					"onExit", (System.Action)(() =>
					{
						if (currentPanel != null)
						{
							menuRoot.RemoveChild(currentPanel);
							currentPanel = null;
						}
					})
				}
			});
		}
	}
}
