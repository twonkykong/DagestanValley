using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DagestanValley.UI
{
	public sealed class ValleyMiniResult:MonoBehaviour
	{
		public TMP_Text title,description,score,buttonLabel;
		public Button next,exit;
		public Image[] stars;
		public RectTransform card;
		private Action callback,close;
		private float age;
		public void Show(bool won,string body,string tally,Action continuation)
		{
			callback=continuation;gameObject.SetActive(true);transform.SetAsLastSibling();age=0;
			title.text=won?"Отличная работа!":"Ещё одна попытка?";
			description.text=body;score.text=tally;
			buttonLabel.text=won?"Продолжить":"Повторить";
			foreach(var star in stars)star.color=won?new Color(1,.84f,.40f):new Color(.68f,.65f,.58f);
			next.onClick.RemoveAllListeners();next.onClick.AddListener(()=>{next.interactable=false;callback?.Invoke();});
			next.interactable=true;exit.gameObject.SetActive(!won);
		}
		public void BindExit(Action action){close=action;exit.onClick.AddListener(()=>close?.Invoke());}
		public void Hide(){gameObject.SetActive(false);}
		private void Update()
		{
			age+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(age/.30f);card.localScale=Vector3.one*(.84f+.16f*(1-Mathf.Pow(1-t,3))+.05f*Mathf.Sin(t*Mathf.PI));
			for(int i=0;i<stars.Length;i++){float u=Mathf.Clamp01((age-.12f-i*.12f)/.22f);stars[i].rectTransform.localScale=Vector3.one*(u+.25f*Mathf.Sin(u*Mathf.PI));}
		}
	}
}
