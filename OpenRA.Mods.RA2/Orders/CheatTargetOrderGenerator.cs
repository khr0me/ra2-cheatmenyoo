#region Copyright & License Information
/*
 * CheatMenyoo – mouse-targeting order generator.
 * When active, turns the cursor into the given cursor string and fires
 * the provided callback with the clicked WPos. Right-click cancels.
 */
#endregion

using System;
using System.Collections.Generic;
using OpenRA.Graphics;
using OpenRA.Mods.Common.Orders;
using OpenRA.Orders;

namespace OpenRA.Mods.RA2.Orders
{
	public class CheatTargetOrderGenerator : OrderGenerator
	{
		readonly string cursor;
		readonly Action<WPos> onTarget;
		readonly Action onCancel;

		public CheatTargetOrderGenerator(string cursor, Action<WPos> onTarget, Action onCancel = null)
		{
			this.cursor   = cursor;
			this.onTarget = onTarget;
			this.onCancel = onCancel;
		}

		protected override IEnumerable<Order> OrderInner(World world, CPos cell, int2 worldPixel, MouseInput mi)
		{
			if (mi.Button == MouseButton.Left && world.Map.Contains(cell))
			{
				onTarget(world.Map.CenterOfCell(cell));
				// Stay in targeting mode — let the player keep clicking
			}
			else if (mi.Button == MouseButton.Right)
			{
				world.CancelInputMode();
				onCancel?.Invoke();
			}

			yield break;
		}

		protected override void Tick(World world) { }

		protected override IEnumerable<IRenderable> Render(WorldRenderer wr, World world)
		{ yield break; }

		protected override IEnumerable<IRenderable> RenderAboveShroud(WorldRenderer wr, World world)
		{ yield break; }

		protected override IEnumerable<IRenderable> RenderAnnotations(WorldRenderer wr, World world)
		{ yield break; }

		protected override string GetCursor(World world, CPos cell, int2 worldPixel, MouseInput mi)
			=> world.Map.Contains(cell) ? cursor : "generic-blocked";
	}
}
