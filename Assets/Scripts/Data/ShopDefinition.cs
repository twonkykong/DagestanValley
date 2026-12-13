using DagestanValley.Core;
using DagestanValley.Economy;
using UnityEngine;

namespace DagestanValley.Data
{
	[CreateAssetMenu(menuName = "Dagestan Valley/Data/Shop Item")]
	public sealed class ShopDefinition : ScriptableObject
	{
		public PurchaseId id;
		public string displayName;
		[Min(0)] public int coinPrice;
		[Min(1)] public int unlockQuest = 1;
		public ItemAmount[] materialCost;
		public Sprite icon;
	}
}
