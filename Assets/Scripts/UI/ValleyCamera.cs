using DagestanValley.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DagestanValley.UI
{
	[RequireComponent(typeof(Camera))]
	public sealed class ValleyCamera : MonoBehaviour
	{
		[SerializeField] private GameManager game;
		[SerializeField] private Vector3 offset=new Vector3(3.2f,16.3f,-20.4f);
		[SerializeField] private Vector3 lookOffset=new Vector3(0,.65f,1.2f);
		[SerializeField] private float minZoom=7f,maxZoom=10.8f;
		private Camera cam;
		private Vector3 pan;
		private Vector3 target;
		private bool dragging;
		private Vector2 last;
		private bool touchPan;

		private void Start()
		{
			cam=GetComponent<Camera>();
			game.ZoneChanged+=Recenter;
			Recenter();
			transform.position=target;
		}
		private void OnDestroy() { if(game!=null) game.ZoneChanged-=Recenter; }
		private void Recenter()
		{
			pan=Vector3.zero;
			target=game.ZoneOrigin()+offset;
			transform.rotation=Quaternion.LookRotation(lookOffset-offset,Vector3.up);
			if(cam!=null) cam.orthographicSize=8.6f;
		}
		private bool OverUi(int id=-1) => EventSystem.current!=null &&
			(id<0?EventSystem.current.IsPointerOverGameObject():EventSystem.current.IsPointerOverGameObject(id));
		private void LateUpdate()
		{
			if(cam==null||!game.IsReady) return;
			float dt=Time.unscaledDeltaTime;
			if(Time.timeScale>0)
			{
				if(Input.touchCount==2)
				{
					var a=Input.GetTouch(0);var b=Input.GetTouch(1);
					if(!OverUi(a.fingerId)&&!OverUi(b.fingerId))
					{
						float now=(a.position-b.position).magnitude;
						float before=(a.position-a.deltaPosition-b.position+b.deltaPosition).magnitude;
						cam.orthographicSize=Mathf.Clamp(cam.orthographicSize-(now-before)*0.018f,minZoom,maxZoom);
						Pan((a.deltaPosition+b.deltaPosition)*0.5f);
					}
					touchPan=false;
				}
				else if(Input.touchCount==1)
				{
					var t=Input.GetTouch(0);
					if(t.phase==TouchPhase.Began) touchPan=!OverUi(t.fingerId);
					if(t.phase==TouchPhase.Moved&&touchPan) Pan(t.deltaPosition);
				}
				else
				{
					if(!OverUi()) cam.orthographicSize=Mathf.Clamp(cam.orthographicSize-Input.mouseScrollDelta.y*0.8f,minZoom,maxZoom);
					if(Input.GetMouseButtonDown(2)) { dragging=!OverUi();last=Input.mousePosition; }
					if(Input.GetMouseButtonUp(2)) dragging=false;
					if(dragging&&Input.GetMouseButton(2)) { Vector2 current=Input.mousePosition;Pan(current-last);last=current; }
					float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
					float z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
					pan+=new Vector3(x,0,z)*dt*5f;
				}
			}
			pan.x=Mathf.Clamp(pan.x,-3.6f,3.6f);pan.z=Mathf.Clamp(pan.z,-2.8f,2.8f);
			target=game.ZoneOrigin()+offset+pan;
			transform.position=Vector3.Lerp(transform.position,target,1-Mathf.Exp(-dt*12f));
		}
		private void Pan(Vector2 delta)
		{
			float unit=cam.orthographicSize*2/Mathf.Max(1,Screen.height);
			Vector3 right=transform.right;right.y=0;right.Normalize();
			Vector3 forward=transform.forward;forward.y=0;forward.Normalize();
			pan-=(right*delta.x+forward*delta.y)*unit;
		}
	}
}
