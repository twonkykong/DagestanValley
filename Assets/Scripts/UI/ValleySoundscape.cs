using System;
using UnityEngine;
using DagestanValley.Core;

namespace DagestanValley.UI
{
	public sealed class ValleySoundscape : MonoBehaviour
	{
		public GameManager game;
		public ValleyHUD hud;
		public AudioSource musicA,musicB,ambientA,ambientB,fx;
		public AudioClip[] tracks,ambiences,effects;
		public string[] effectNames;
		public bool menu;
		private int track=-1,environment=-1,revision=-1,quest=-1,level=-1;
		private bool musicFlip,ambientFlip;
		private float blend=1,ambientBlend=1;
		private string screen="";
		private float nextNature;
		public static float MusicPreview=-1,SoundPreview=-1,AmbiencePreview=-1;
		public static void ClearPreview(){MusicPreview=SoundPreview=AmbiencePreview=-1;}
		private float Music=>MusicPreview>=0?MusicPreview:game!=null&&game.CurrentSettings!=null?game.CurrentSettings.music:PlayerPrefs.GetFloat("Valley.Music",.8f);
		private float Sound=>SoundPreview>=0?SoundPreview:game!=null&&game.CurrentSettings!=null?game.CurrentSettings.sound:PlayerPrefs.GetFloat("Valley.Sound",.8f);
		private float Ambience=>AmbiencePreview>=0?AmbiencePreview:PlayerPrefs.GetFloat("Valley.Ambience",.65f);
		private void Start(){ClearPreview();nextNature=Time.unscaledTime+3;}
		private void Update()
		{
			if(!menu&&(game==null||!game.IsReady))return;
			string page=menu?"menu":hud.CurrentScreen;
			int zone=menu?0:(int)game.CurrentZone;
			int desired=menu?0:page=="match"||page=="reaction"||page=="merge"||page=="fishing"?4:game.Complete?5:1+zone;
			if(desired!=track)
			{
				track=desired;musicFlip=!musicFlip;var source=musicFlip?musicA:musicB;
				source.clip=tracks[Mathf.Clamp(track,0,tracks.Length-1)];source.volume=0;source.Play();blend=0;
			}
			if(zone!=environment)
			{
				environment=zone;ambientFlip=!ambientFlip;var source=ambientFlip?ambientA:ambientB;
				source.clip=ambiences[Mathf.Clamp(zone,0,ambiences.Length-1)];source.volume=0;source.Play();ambientBlend=0;
				if(!menu&&quest>=0)Cue("Travel");
			}
			blend=Mathf.MoveTowards(blend,1,Time.unscaledDeltaTime/1.8f);
			ambientBlend=Mathf.MoveTowards(ambientBlend,1,Time.unscaledDeltaTime/1.3f);
			float mv=Mathf.Clamp01(Music)*.55f,av=Mathf.Clamp01(Ambience)*.35f;
			musicA.volume=mv*(musicFlip?blend:1-blend);musicB.volume=mv*(musicFlip?1-blend:blend);
			ambientA.volume=av*(ambientFlip?ambientBlend:1-ambientBlend);ambientB.volume=av*(ambientFlip?1-ambientBlend:ambientBlend);
			if(blend>=1){var old=musicFlip?musicB:musicA;if(old.isPlaying)old.Stop();}
			if(ambientBlend>=1){var old=ambientFlip?ambientB:ambientA;if(old.isPlaying)old.Stop();}
			if(page!=screen){if(screen!="")Cue(page==""?"Close":"Open");screen=page;}
			if(!menu)
			{
				if(revision!=game.NoticeRevision)
				{
					revision=game.NoticeRevision;string n=game.Notice;
					if(n.StartsWith("Готово:"))Cue("Ready");
					else if(n.StartsWith("Полив:"))Cue("Water");
					else if(n.StartsWith("Забота:"))Cue("Feed");
					else if(n.Contains("посажены"))Cue("Plant");
					else if(n.Contains("Урожай собран"))Cue("Harvest");
					else if(n.Contains("Кормление"))Cue("Feed");
					else if(n.Contains("Продукция собрана"))Cue("Collect");
					else if(n.Contains("Полено собрано"))Cue("Wood");
					else if(n.Contains("Сыр готовится"))Cue("Craft");
					else if(n.Contains("Сыр собран"))Cue("Cheese");
					else if(n.Contains("Покупка выполнена"))Cue(n.Contains("гряд")?"Upgrade":"Build");
					else if(n.Contains("Заказ выполнен")||n.Contains("Поручение выполнено"))Cue("Order");
				}
				if(quest>=0&&game.Quest>quest)Cue("Quest");
				if(level>=0&&game.FarmLevel>level)Cue("Level");
				quest=game.Quest;level=game.FarmLevel;
			}
			if(Time.unscaledTime>=nextNature)
			{
				nextNature=Time.unscaledTime+UnityEngine.Random.Range(9f,18f);
				if(menu||page=="")
				{
					string[] sounds=zone==0?new[]{"Bird","Chicken","Wind","Cow"}:zone==1?new[]{"Bird","Rustle","Sheep","Wind"}:new[]{"Stream","Bird","Wind"};
					Cue(sounds[UnityEngine.Random.Range(0,sounds.Length)],.28f*Ambience);
				}
			}
		}
		public void Cue(string key,float amount=1)
		{
			if(fx==null||effectNames==null)return;
			int index=Array.IndexOf(effectNames,key);
			if(index<0||index>=effects.Length||effects[index]==null)return;
			fx.pitch=UnityEngine.Random.Range(.96f,1.04f);
			fx.PlayOneShot(effects[index],Mathf.Clamp01(Sound*amount*.65f));
		}
		private void OnDisable(){ClearPreview();}
	}
}
