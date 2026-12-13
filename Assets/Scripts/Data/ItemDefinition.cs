using DagestanValley.Economy;
using UnityEngine;

namespace DagestanValley.Data
{
	[CreateAssetMenu(menuName = "Dagestan Valley/Data/Resource")]
	public sealed class ItemDefinition : ScriptableObject
	{
		public ItemId id;
		public string displayName;
		public Sprite icon;
		[Min(0)] public int salePrice;
	}
}
