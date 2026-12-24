using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DagestanValley.UI
{
	[RequireComponent(typeof(Button))]
	public sealed class ValleyButtonMotion:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
	{
		public ValleyExperience experience;
		internal const float HoverScale = 1.035f;
		internal bool PointerOver => over;
		private Button button;
		private Vector3 initial;
		private bool over,down;
		private void Awake(){button=GetComponent<Button>();initial=transform.localScale;button.onClick.AddListener(Clicked);}
		private void OnDisable(){over=down=false;if(initial.sqrMagnitude>0)transform.localScale=initial;}
		private void OnDestroy(){if(button!=null)button.onClick.RemoveListener(Clicked);}
		private void Clicked(){down=false;if(experience!=null)experience.PlayClick();}
		public void OnPointerEnter(PointerEventData e){over=e.pointerId<0;}
		public void OnPointerExit(PointerEventData e){over=down=false;}
		public void OnPointerDown(PointerEventData e){if(button.interactable)down=true;}
		public void OnPointerUp(PointerEventData e){down=false;}
		private void Update()
		{
			float scale=!button.interactable?1:down?.94f:over?HoverScale:1;
			transform.localScale=Vector3.Lerp(transform.localScale,initial*scale,1-Mathf.Exp(-Time.unscaledDeltaTime*22));
		}
	}
}
