using LlmQuest.Model;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class ShopScreen
{
	private readonly Shop _shop;
	private readonly AdventureState _state;
	private readonly IReadOnlyDictionary<string, Item> _items;
	private readonly Action _onClose;
	private readonly Action? _onTrade;
	private string _message = string.Empty;

	public ShopScreen(
		Shop shop,
		AdventureState state,
		IReadOnlyDictionary<string, Item> items,
		Action onClose,
		Action? onTrade = null)
	{
		ArgumentNullException.ThrowIfNull(shop);
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(onClose);

		_shop = shop;
		_state = state;
		_items = items;
		_onClose = onClose;
		_onTrade = onTrade;

		BuildUI();
		_buttonClose.MouseCursor = MouseCursorType.Hand;
		_buttonClose.Click += (_, _) => _onClose();
		Refresh();
	}

	private void Refresh()
	{
		_labelTitle.Text = _shop.Name;
		_labelDescription.Text = _shop.Description;
		_labelCoins.Text = $"Coins: {_state.Coins}";
		_labelMessage.Text = _message;

		_panelBuy.Widgets.Clear();
		foreach (var entry in _shop.Stock)
		{
			if (!_items.TryGetValue(entry.ItemId, out var item))
			{
				continue;
			}

			var capturedEntry = entry;
			var row = new HorizontalStackPanel { Spacing = 6 };
			row.Widgets.Add(new Label { Text = $"{item.Name} - {entry.BuyPrice} coins" });
			var button = new Button
			{
				Content = new Label { Text = "Buy" },
				Enabled = ShopService.CanBuy(_shop, entry, _state, _items),
				Tooltip = item.Description,
				MouseCursor = MouseCursorType.Hand,
			};
			button.Click += (_, _) =>
			{
				if (ShopService.TryBuy(_shop, capturedEntry.ItemId, _state, _items, out _message))
				{
					_onTrade?.Invoke();
				}
				Refresh();
			};
			row.Widgets.Add(button);
			_panelBuy.Widgets.Add(row);
		}

		_panelSell.Widgets.Clear();
		if (_state.Inventory.Count == 0)
		{
			_panelSell.Widgets.Add(new Label { Text = "Nothing to sell." });
		}
		else
		{
			foreach (var item in _state.Inventory)
			{
				var entry = ShopService.FindEntry(_shop, item.Id);
				var sellPrice = entry?.SellPrice ?? 0;
				var capturedItem = item;
				var row = new HorizontalStackPanel { Spacing = 6 };
				row.Widgets.Add(new Label
				{
					Text = sellPrice > 0 ? $"{item.Name} - {sellPrice} coins" : $"{item.Name} - Not sellable",
				});
				var button = new Button
				{
					Content = new Label { Text = "Sell" },
					Enabled = ShopService.CanSell(_shop, item.Id, _state),
					Tooltip = item.Description,
					MouseCursor = MouseCursorType.Hand,
				};
				button.Click += (_, _) =>
				{
					if (ShopService.TrySell(_shop, capturedItem.Id, _state, out _message))
					{
						_onTrade?.Invoke();
					}
					Refresh();
				};
				row.Widgets.Add(button);
				_panelSell.Widgets.Add(row);
			}
		}
	}
}
