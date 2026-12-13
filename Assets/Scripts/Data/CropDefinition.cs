using DagestanValley.Core;
using DagestanValley.Economy;
using UnityEngine;

namespace DagestanValley.Data
{
	[CreateAssetMenu(menuName = "Dagestan Valley/Data/Crop")]
	public sealed class CropDefinition : ScriptableObject
	{
		public CropId id;
		public string displayName;
		public ZoneId unlockZone;
		public ItemId product;
		[Min(1)] public float growthSeconds = 22;
		[Min(1)] public int harvestAmount = 2;
		public Sprite icon;
	}
}
