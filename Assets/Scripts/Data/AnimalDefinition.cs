using DagestanValley.Core;
using DagestanValley.Economy;
using UnityEngine;

namespace DagestanValley.Data
{
	[CreateAssetMenu(menuName = "Dagestan Valley/Data/Animal")]
	public sealed class AnimalDefinition : ScriptableObject
	{
		public AnimalId id;
		public string displayName;
		public ItemAmount feed;
		public ItemId product;
		[Min(1)] public float productionSeconds = 45;
		public Sprite icon;
	}
}
