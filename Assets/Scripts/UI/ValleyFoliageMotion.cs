using UnityEngine;

namespace DagestanValley.UI
{
	/// <summary>Subtle canopy motion; roots and collision geometry never move.</summary>
	public sealed class ValleyFoliageMotion:MonoBehaviour
	{
		public float amplitude=.8f;
		public float phase;
		private Quaternion initial;
		private void Awake(){initial=transform.localRotation;}
		private void Update()
		{
			float t=Time.time*.7f+phase;
			transform.localRotation=initial*Quaternion.Euler(Mathf.Sin(t)*amplitude,0,Mathf.Sin(t*.83f+1)*amplitude);
		}
	}
}
