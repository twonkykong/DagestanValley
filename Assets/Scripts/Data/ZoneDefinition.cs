using DagestanValley.Core;
using UnityEngine;

namespace DagestanValley.Data
{
	[CreateAssetMenu(menuName = "Dagestan Valley/Data/Zone")]
	public sealed class ZoneDefinition : ScriptableObject
	{
		public ZoneId id;
		public string displayName;
		[TextArea] public string description;
		public Sprite preview;
	}
}
