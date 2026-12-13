using UnityEngine;

namespace DagestanValley.UI
{
	[RequireComponent(typeof(CanvasGroup))]
	public sealed class ValleyModalMotion:MonoBehaviour
	{
		private CanvasGroup group;
		private float age;
		private bool playing;
		private void OnEnable()=>Replay();
		public void Replay()
		{
			if(group==null)group=GetComponent<CanvasGroup>();
			age=0;playing=true;group.alpha=0;transform.localScale=Vector3.one*.94f;
		}
		private void Update()
		{
			if(!playing)return;
			age+=Time.unscaledDeltaTime;
			float t=Mathf.Clamp01(age/.19f),ease=1-Mathf.Pow(1-t,3);
			group.alpha=ease;transform.localScale=Vector3.one*(.94f+.06f*ease+.018f*Mathf.Sin(t*Mathf.PI));
			if(t>=1){playing=false;group.alpha=1;transform.localScale=Vector3.one;}
		}
		private void OnDisable(){if(group!=null)group.alpha=1;transform.localScale=Vector3.one;playing=false;}
	}
}
