using System.Collections;
using DagestanValley.Data;
using DagestanValley.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DagestanValley.UI
{
	public sealed class ValleyMainMenu:MonoBehaviour
	{
		private static bool newGame;
		public static bool MenuInBuild=>Application.CanStreamedLevelBeLoaded("MainMenu");
		public static bool ConsumeNewGame(){bool value=newGame;newGame=false;return value;}
		public SaveService saves;
		public Camera scenicCamera;
		public Button resume,start,settings,about,quit,confirm, cancel,back,apply,quality;
		public GameObject main,confirmation,options,credits,loading;
		public Slider music,sound,ambience;
		public TMP_Text musicValue,soundValue,ambienceValue,qualityValue,loadingText,summary;
		public Image loadingFill;
		public RectTransform safeArea;
		public ValleySoundscape audio;
		private Vector3 cameraOrigin;
		private int qualityIndex;
		private bool busy;
		private void Start()
		{
			Time.timeScale=1;cameraOrigin=scenicCamera.transform.position;
			var data=saves!=null?saves.Load():null;
			bool exists=data!=null;
			if(exists&&data.settings!=null)
			{
				if(!PlayerPrefs.HasKey("Valley.Music"))PlayerPrefs.SetFloat("Valley.Music",data.settings.music);
				if(!PlayerPrefs.HasKey("Valley.Sound"))PlayerPrefs.SetFloat("Valley.Sound",data.settings.sound);
			}
			resume.interactable=exists;summary.text=exists?"Ваше хозяйство ждёт вас":"Начните историю своего хозяйства";
			resume.onClick.AddListener(()=>Launch(false));
			start.onClick.AddListener(()=>{if(exists)Show(confirmation);else Launch(true);});
			confirm.onClick.AddListener(()=>Launch(true));cancel.onClick.AddListener(()=>Show(main));
			settings.onClick.AddListener(OpenSettings);about.onClick.AddListener(()=>Show(credits));quit.onClick.AddListener(Application.Quit);
			back.onClick.AddListener(()=>{ValleySoundscape.ClearPreview();Show(main);});
			apply.onClick.AddListener(Apply);
			quality.onClick.AddListener(()=>{qualityIndex=(qualityIndex+1)%Mathf.Max(1,QualitySettings.names.Length);RefreshLabels();});
			music.onValueChanged.AddListener(_=>Preview());sound.onValueChanged.AddListener(_=>Preview());ambience.onValueChanged.AddListener(_=>Preview());
			Show(main);
		}
		public void Show(GameObject page)
		{
			foreach(var p in new[]{main,confirmation,options,credits,loading})p.SetActive(p==page);
			if(audio!=null)audio.Cue("Open");
		}
		private void OpenSettings()
		{
			music.SetValueWithoutNotify(PlayerPrefs.GetFloat("Valley.Music",.8f));sound.SetValueWithoutNotify(PlayerPrefs.GetFloat("Valley.Sound",.8f));
			ambience.SetValueWithoutNotify(PlayerPrefs.GetFloat("Valley.Ambience",.65f));qualityIndex=QualitySettings.GetQualityLevel();RefreshLabels();Show(options);
		}
		private void Preview()
		{
			ValleySoundscape.MusicPreview=music.value;ValleySoundscape.SoundPreview=sound.value;ValleySoundscape.AmbiencePreview=ambience.value;
			RefreshLabels();
		}
		private void RefreshLabels()
		{
			musicValue.text=Mathf.RoundToInt(music.value*100)+"%";soundValue.text=Mathf.RoundToInt(sound.value*100)+"%";ambienceValue.text=Mathf.RoundToInt(ambience.value*100)+"%";
			qualityValue.text=QualitySettings.names.Length>qualityIndex?QualitySettings.names[qualityIndex]:"Стандарт";
		}
		private void Apply()
		{
			PlayerPrefs.SetFloat("Valley.Music",music.value);PlayerPrefs.SetFloat("Valley.Sound",sound.value);PlayerPrefs.SetFloat("Valley.Ambience",ambience.value);
			PlayerPrefs.SetInt("Valley.Quality",qualityIndex);PlayerPrefs.Save();QualitySettings.SetQualityLevel(qualityIndex,true);
			ValleySoundscape.ClearPreview();Show(main);
		}
		private void Launch(bool restart)
		{
			if(busy)return;busy=true;newGame=restart;Show(loading);StartCoroutine(LoadFarm());
		}
		private IEnumerator LoadFarm()
		{
			var op=SceneManager.LoadSceneAsync("FarmWorld");if(op==null){busy=false;newGame=false;Show(main);yield break;}
			op.allowSceneActivation=false;float age=0;
			while(op.progress<.9f||age<.55f)
			{
				age+=Time.unscaledDeltaTime;float p=Mathf.Clamp01(op.progress/.9f);loadingFill.fillAmount=p;loadingText.text="Подготовка долины · "+Mathf.RoundToInt(p*100)+"%";yield return null;
			}
			loadingFill.fillAmount=1;op.allowSceneActivation=true;
		}
		private void Update()
		{
			scenicCamera.transform.position=cameraOrigin+new Vector3(Mathf.Sin(Time.unscaledTime*.10f)*1.1f,Mathf.Sin(Time.unscaledTime*.12f)*.24f,0);
			if(Screen.width>0&&Screen.height>0){var a=Screen.safeArea;safeArea.anchorMin=new Vector2(a.xMin/Screen.width,a.yMin/Screen.height);safeArea.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);}
			if(!busy&&Input.GetKeyDown(KeyCode.Escape)){ValleySoundscape.ClearPreview();Show(main);}
		}
	}
}
