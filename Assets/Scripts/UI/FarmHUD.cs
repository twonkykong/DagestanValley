using DagestanValley.Animals;
using DagestanValley.Core;
using DagestanValley.Economy;
using DagestanValley.Farming;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DagestanValley.UI
{
	/// <summary>All widgets are serialized scene references, never created at runtime.</summary>
	public sealed class FarmHUD : MonoBehaviour
	{
		[SerializeField] private GameManager game;
		[SerializeField] private Camera worldCamera;
		[SerializeField] private TMP_Text questLabel;
		[SerializeField] private TMP_Text inventoryLabel;
		[SerializeField] private TMP_Text selectionLabel;
		[SerializeField] private TMP_Text noticeLabel;
		[SerializeField] private TMP_Text orderLabel;
		[SerializeField] private TMP_Text actionLabel;
		[SerializeField] private TMP_Text wellLabel;
		[SerializeField] private Button actionButton;
		[SerializeField] private Button orderButton;
		[SerializeField] private Button wellButton;

		private CropPlot selectedPlot;
		private AnimalPen selectedAnimal;
		private float nextRefresh;
		private Vector2 pointerStart;
		private bool pointerTracking;

		private void OnEnable()
		{
			actionButton.onClick.AddListener(Act);
			orderButton.onClick.AddListener(game.DeliverOrder);
			wellButton.onClick.AddListener(game.BuyWell);
		}

		private void OnDisable()
		{
			actionButton.onClick.RemoveListener(Act);
			orderButton.onClick.RemoveListener(game.DeliverOrder);
			wellButton.onClick.RemoveListener(game.BuyWell);
		}

		private void Update()
		{
			if (!game.IsReady) return;
			if (Input.touchCount == 1)
			{
				Touch t = Input.GetTouch(0);
				if (t.phase == TouchPhase.Began) BeginPointer(t.position, t.fingerId);
				if (t.phase == TouchPhase.Ended) EndPointer(t.position);
				if (t.phase == TouchPhase.Canceled) pointerTracking = false;
			}
			else if (Input.touchCount > 1) pointerTracking = false;
			else
			{
				if (Input.GetMouseButtonDown(0)) BeginPointer(Input.mousePosition, -1);
				if (Input.GetMouseButtonUp(0)) EndPointer(Input.mousePosition);
			}
			if (Input.GetKeyDown(KeyCode.Escape))
			{
				selectedPlot = null;
				selectedAnimal = null;
			}
			if (Time.unscaledTime >= nextRefresh)
			{
				nextRefresh = Time.unscaledTime + 0.15f;
				Refresh();
			}
		}

		private void BeginPointer(Vector2 position, int pointerId)
		{
			pointerTracking = EventSystem.current == null ||
				!(pointerId < 0 ? EventSystem.current.IsPointerOverGameObject() :
					EventSystem.current.IsPointerOverGameObject(pointerId));
			pointerStart = position;
		}

		private void EndPointer(Vector2 position)
		{
			if (!pointerTracking) return;
			pointerTracking = false;
			if ((position - pointerStart).sqrMagnitude > 400f) return;
			if (!Physics.Raycast(worldCamera.ScreenPointToRay(position), out RaycastHit hit, 100f)) return;
			var plot = hit.collider.GetComponentInParent<CropPlot>();
			var animal = hit.collider.GetComponentInParent<AnimalPen>();
			if (plot == null && animal == null) return;
			selectedPlot = plot;
			selectedAnimal = animal;
			Refresh();
		}

		private void Act()
		{
			if (selectedPlot != null) game.ActOnPlot(selectedPlot);
			else if (selectedAnimal != null) game.ActOnAnimal(selectedAnimal);
			Refresh();
		}

		private void Refresh()
		{
			if (!game.IsReady) return;
			var economy = game.Economy;
			questLabel.text = game.QuestText();
			inventoryLabel.text = "Монеты: " + economy.Coins + "    Пшеница: " +
				economy.Count(ItemId.Wheat) + "    Яйца: " + economy.Count(ItemId.Egg);
			noticeLabel.text = game.Notice;
			orderLabel.text = game.Orders == 0 ? "Заказ: 4 пш. + 2 яйца → 230" : "Заказ: 4 пш. → 60";
			orderButton.interactable = game.Quest >= 4;
			wellLabel.text = game.HasWell ? "Колодец построен" : "Колодец • 220";
			wellButton.interactable = game.Quest >= 5 && !game.HasWell;
			actionButton.interactable = false;
			actionLabel.text = "Выберите объект";
			selectionLabel.text = "Нажмите на грядку или курятник";
			if (selectedPlot != null)
			{
				selectionLabel.text = "Террасная грядка";
				switch (selectedPlot.State)
				{
					case PlotState.Empty:
						actionLabel.text = "Посадить пшеницу"; actionButton.interactable = true; break;
					case PlotState.Ready:
						actionLabel.text = "Собрать урожай"; actionButton.interactable = true; break;
					case PlotState.Growing:
						actionLabel.text = "Рост: " + Mathf.CeilToInt(selectedPlot.Remaining) + " с"; break;
					default: actionLabel.text = "Закрыта"; break;
				}
			}
			else if (selectedAnimal != null)
			{
				selectionLabel.text = "Курятник";
				switch (selectedAnimal.State)
				{
					case ProductionState.Waiting:
						actionLabel.text = "Кормить • 1 пшеница";
						actionButton.interactable = game.Quest >= 3;
						break;
					case ProductionState.Ready:
						actionLabel.text = "Собрать яйцо"; actionButton.interactable = true; break;
					case ProductionState.Producing:
						actionLabel.text = "Готовность: " + Mathf.CeilToInt(selectedAnimal.Remaining) + " с"; break;
				}
			}
		}
	}
}
