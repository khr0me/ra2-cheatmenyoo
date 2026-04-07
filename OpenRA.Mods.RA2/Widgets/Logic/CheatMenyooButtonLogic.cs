#region Copyright & License Information
/*
 * CheatMenyoo – sidebar button logic.
 * Opens/closes the CHEATMENYOO_PANEL when the Cheats button is clicked.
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
		public CheatMenyooButtonLogic(Widget widget, World world)
		{
			var menuRoot = Ui.Root.Get("MENU_ROOT");

			var button = widget.GetOrNull<ButtonWidget>("CHEATMENYOO_BUTTON");
			if (button == null)
				return;

			button.IsHighlighted = () => currentPanel != null;

			button.OnClick = () =>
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
			};
		}
	}
}
