using System;
using DagestanValley.Core;
using DagestanValley.Data;
using DagestanValley.Economy;
using UnityEngine;

namespace DagestanValley.Animals
{
	public sealed class AnimalPen : MonoBehaviour
	{
		[SerializeField] private AnimalDefinition definition;
		[SerializeField] private GameObject animalVisual;
		[SerializeField] private GameObject readyMarker;
		private AnimalProgress progress;
		public AnimalId Id => definition.id;
		public AnimalDefinition Definition => definition;
		public bool IsOwned { get; private set; }
		public ProductionState State => progress == null ? ProductionState.Waiting : progress.state;
		public float Duration=>definition==null?1:Mathf.Max(definition.productionSeconds,Id==AnimalId.Chicken?45f:Id==AnimalId.Sheep?85f:105f);
		public float Remaining => progress == null ? 0f : progress.remainingSeconds;
		public event Action<ItemId, int> Collected;
		public event Action Fed;

		public void Initialize(AnimalProgress saved, bool owned)
		{
			progress = saved ?? new AnimalProgress { id = Id };
			SetOwned(owned);
		}

		public void SetOwned(bool owned)
		{
			IsOwned = owned;
			if (animalVisual != null) animalVisual.SetActive(owned);
			RefreshVisual();
		}

		public bool Feed(EconomyService economy)
		{
			if (!IsOwned || progress == null || State != ProductionState.Waiting ||
				economy == null || !economy.TryConsumeItems(definition.feed)) return false;
			progress.state = ProductionState.Producing;
			progress.remainingSeconds = Duration;
			RefreshVisual();
			Fed?.Invoke();
			return true;
		}

		public void Tick(float dt)
		{
			if (!IsOwned || State != ProductionState.Producing || dt <= 0f) return;
			progress.remainingSeconds = Mathf.Max(0f, progress.remainingSeconds - dt);
			if (progress.remainingSeconds <= 0f)
			{
				progress.state = ProductionState.Ready;
				RefreshVisual();
			}
		}

		public bool Collect(EconomyService economy)
		{
			if (!IsOwned || State != ProductionState.Ready || economy == null) return false;
			economy.AddItem(definition.product, 1);
			progress.state = ProductionState.Waiting;
			progress.remainingSeconds = 0f;
			RefreshVisual();
			Collected?.Invoke(definition.product, 1);
			return true;
		}

		public AnimalProgress Snapshot() => progress;

		private void RefreshVisual()
		{
			if (readyMarker != null)
				readyMarker.SetActive(IsOwned && State == ProductionState.Ready);
		}
	}
}
