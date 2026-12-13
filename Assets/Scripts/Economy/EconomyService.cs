using System;
using System.Collections.Generic;

namespace DagestanValley.Economy
{
	public enum ItemId
	{
		Wheat = 0, Carrot = 1, Berry = 2, Egg = 3,
		Wool = 4, Milk = 5, Cheese = 6, Wood = 7
	}

	[Serializable]
	public struct ItemAmount
	{
		public ItemId item;
		public int amount;

		public ItemAmount(ItemId item, int amount)
		{
			this.item = item;
			this.amount = amount;
		}
	}

	/// <summary>Single-threaded economy domain; call from Unity's main thread.
	/// Order IDs are unique per delivery, and must be persisted with the save.</summary>
	public sealed class EconomyService
	{
		private readonly int[] inventory = new int[8];
		private readonly HashSet<string> deliveredOrders = new HashSet<string>();
		public int Coins { get; private set; }

		public EconomyService(int initialCoins = 150)
		{
			if (initialCoins < 0) throw new ArgumentOutOfRangeException(nameof(initialCoins));
			Coins = initialCoins;
		}

		public void Restore(int coins, ItemAmount[] items, string[] orders)
		{
			if (coins < 0 || items == null || orders == null)
				throw new ArgumentException("Invalid economy data.");
			var next = new int[inventory.Length];
			foreach (var entry in items)
			{
				int index = (int)entry.item;
				if (index < 0 || index >= next.Length || entry.amount < 0)
					throw new ArgumentException("Invalid inventory data.");
				next[index] = checked(next[index] + entry.amount);
			}
			Array.Copy(next, inventory, next.Length);
			Coins = coins;
			deliveredOrders.Clear();
			foreach (string id in orders)
				if (!string.IsNullOrWhiteSpace(id)) deliveredOrders.Add(id);
		}

		public int Count(ItemId item) => inventory[(int)item];
		public bool CanAfford(int coins) => coins >= 0 && Coins >= coins;

		public bool TrySpend(int coins)
		{
			return TryTransaction(coins, Array.Empty<ItemAmount>(), 0);
		}

		public void AddCoins(int amount)
		{
			if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
			Coins = checked(Coins + amount);
		}

		public void AddItem(ItemId item, int amount)
		{
			if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
			inventory[(int)item] = checked(Count(item) + amount);
		}

		public bool TryConsumeItems(params ItemAmount[] cost)
		{
			return TryTransaction(0, cost, 0);
		}

		public bool TryDeliver(string orderId, int reward, params ItemAmount[] cost)
		{
			if (string.IsNullOrWhiteSpace(orderId) || reward <= 0 ||
				deliveredOrders.Contains(orderId)) return false;
			if (!TryTransaction(0, cost, reward)) return false;
			deliveredOrders.Add(orderId);
			return true;
		}

		// Aggregate duplicate item requirements before modifying anything.
		public bool TryTransaction(int coinCost, ItemAmount[] cost, int coinReward = 0)
		{
			if (!CanAfford(coinCost) || cost == null || coinReward < 0) return false;
			long nextCoins = (long)Coins - coinCost + coinReward;
			if (nextCoins > int.MaxValue) return false;

			var totals = new long[inventory.Length];
			foreach (var line in cost)
			{
				int index = (int)line.item;
				if (index < 0 || index >= totals.Length || line.amount <= 0) return false;
				totals[index] += line.amount;
				if (totals[index] > inventory[index]) return false;
			}

			for (int i = 0; i < totals.Length; i++)
				inventory[i] -= (int)totals[i];
			Coins = (int)nextCoins;
			return true;
		}

		public ItemAmount[] InventorySnapshot()
		{
			var result = new ItemAmount[inventory.Length];
			for (int i = 0; i < inventory.Length; i++)
				result[i] = new ItemAmount((ItemId)i, inventory[i]);
			return result;
		}

		public string[] DeliveredOrderSnapshot()
		{
			var result = new string[deliveredOrders.Count];
			deliveredOrders.CopyTo(result);
			return result;
		}
	}
}
