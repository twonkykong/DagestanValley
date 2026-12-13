using DagestanValley.Economy;
using UnityEngine;

namespace DagestanValley.Data
{
	[CreateAssetMenu(menuName = "Dagestan Valley/Data/Order")]
	public sealed class OrderDefinition : ScriptableObject
	{
		public string id;
		public string customerName;
		[Min(1)] public int unlockQuest = 1;
		public bool story;
		public ItemAmount[] requirements;
		[Min(1)] public int coinReward;
	}
}
