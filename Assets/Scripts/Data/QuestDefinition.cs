using UnityEngine;

namespace DagestanValley.Data
{
	[CreateAssetMenu(menuName = "Dagestan Valley/Data/Quest")]
	public sealed class QuestDefinition : ScriptableObject
	{
		[Range(1, 16)] public int id;
		[Range(1, 5)] public int chapter;
		public string title;
		[TextArea] public string objective;
	}
}
