using DagestanValley.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DagestanValley.UI
{
	[RequireComponent(typeof(Camera))]
	public sealed class ValleyCamera:MonoBehaviour
	{
		[SerializeField] private GameManager game;
		[SerializeField] private Vector3 offset=new Vector3(2.2f,16.7f,-19.8f);
		[SerializeField] private Vector3 lookOffset=new Vector3(0,.8f,2.4f);
		[SerializeField] private float minZoom=6.9f,maxZoom=13.8f;
		private Camera cam;
		private ValleyHUD hud;
		private Vector3 pan,velocity,target;
		private float zoom,zoomVelocity;
		private Vector2 last,start;
		private int mouseButton=-1,touchId=-1;
		private bool dragged,pinch;
		public bool GestureActive=>dragged||pinch;

		private void Start()
		{
			cam=GetComponent<Camera>();hud=FindObjectOfType<ValleyHUD>();
			game.ZoneChanged+=Recenter;
			Recenter();
		}
		private void OnDestroy(){if(game!=null)game.ZoneChanged-=Recenter;}
		private void Recenter()
		{
			pan=Vector3.zero;velocity=Vector3.zero;zoomVelocity=0;zoom=9.2f;
			transform.rotation=Quaternion.LookRotation(lookOffset-offset,Vector3.up);
			target=game.ZoneOrigin()+offset;
			transform.position=target;
			if(cam!=null)cam.orthographicSize=zoom;
			CancelGesture();
		}
		public void Center(){pan=Vector3.zero;zoom=9.2f;}
		public void ZoomBy(float amount){zoom=Mathf.Clamp(zoom+amount,minZoom,maxZoom);}
		public void Focus(Vector3 point)
		{
			pan=point-game.ZoneOrigin()-lookOffset;pan.y=0;
			zoom=Mathf.Min(zoom,9.2f);ClampPan();
		}
		private bool OverUi(int id=-1)=>EventSystem.current!=null&&(id<0?EventSystem.current.IsPointerOverGameObject():EventSystem.current.IsPointerOverGameObject(id));
		private void CancelGesture(){mouseButton=-1;touchId=-1;dragged=false;pinch=false;}
		private void LateUpdate()
		{
			if(cam==null||game==null||!game.IsReady)return;
			float dt=Time.unscaledDeltaTime;
			bool canMove=Time.timeScale>0&&(hud==null||hud.WorldInputAllowed||hud.DecorationInputAllowed);
			if(canMove)
			{
				if(Input.touchCount>=2)
				{
					var a=Input.GetTouch(0);var b=Input.GetTouch(1);
					if(!pinch){pinch=!OverUi(a.fingerId)&&!OverUi(b.fingerId)&&(touchId>=0||a.phase==TouchPhase.Began&&b.phase==TouchPhase.Began);touchId=-1;}
					if(pinch)
					{
						float now=(a.position-b.position).magnitude,before=(a.position-a.deltaPosition-b.position+b.deltaPosition).magnitude;
						ZoomBy(-(now-before)*zoom/Mathf.Max(1,Screen.height)*1.8f);
						Pan((a.deltaPosition+b.deltaPosition)*.5f);
					}
				}
				else if(Input.touchCount==1)
				{
					var t=Input.GetTouch(0);
					if(t.phase==TouchPhase.Began){pinch=false;dragged=false;touchId=OverUi(t.fingerId)?-1:t.fingerId;start=last=t.position;}
					if(touchId==t.fingerId&&t.phase==TouchPhase.Moved)
					{
						if(!dragged&&(t.position-start).sqrMagnitude>Threshold()*Threshold())dragged=true;
						if(dragged)Pan(t.position-last);last=t.position;
					}
					if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)touchId=-1;
				}
				else
				{
					pinch=false;touchId=-1;
					if(!OverUi())ZoomBy(-Input.mouseScrollDelta.y*.85f);
					for(int b=0;b<3;b++)if(Input.GetMouseButtonDown(b)&&!OverUi()){mouseButton=b;start=last=Input.mousePosition;dragged=b!=0;}
					if(mouseButton>=0&&Input.GetMouseButton(mouseButton))
					{
						Vector2 p=Input.mousePosition;
						if(!dragged&&(p-start).sqrMagnitude>Threshold()*Threshold())dragged=true;
						if(dragged)Pan(p-last);last=p;
					}
					if(mouseButton>=0&&Input.GetMouseButtonUp(mouseButton))mouseButton=-1;
					if(mouseButton<0)dragged=false;
					float x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
					float z=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
					var movement=new Vector3(x,0,z);pan+=Vector3.ClampMagnitude(movement,1)*dt*zoom*.88f;
					if(Input.GetKeyDown(KeyCode.Home))Center();
				}
			}
			else CancelGesture();
			ClampPan();
			target=game.ZoneOrigin()+offset+pan;
			transform.position=Vector3.SmoothDamp(transform.position,target,ref velocity,.13f,100,dt);
			cam.orthographicSize=Mathf.SmoothDamp(cam.orthographicSize,zoom,ref zoomVelocity,.16f,100,dt);
		}
		private static float Threshold()=>Mathf.Max(9,Screen.height*.012f);
		private void ClampPan(){pan.x=Mathf.Clamp(pan.x,-13,13);pan.z=Mathf.Clamp(pan.z,-10,11);}
		private void Pan(Vector2 delta)
		{
			float unit=cam.orthographicSize*2/Mathf.Max(1,Screen.height);
			Vector3 right=transform.right;right.y=0;right.Normalize();
			Vector3 forward=transform.forward;forward.y=0;forward.Normalize();
			pan-=(right*delta.x+forward*delta.y)*unit;
		}
	}
}
