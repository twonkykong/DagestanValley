using System;
using DagestanValley.Core;
using DagestanValley.Data;
using DagestanValley.Economy;
using UnityEngine;

namespace DagestanValley.Farming
{
	public sealed class CropPlot : MonoBehaviour
	{
		[SerializeField] private string plotId;
		[SerializeField] private ZoneId zone;
		[SerializeField] private bool startsLocked;
		[SerializeField] private CropDefinition[] crops;
		[SerializeField] private GameObject[] wheatStages;
		[SerializeField] private GameObject[] carrotStages;
		[SerializeField] private GameObject[] berryStages;
		[SerializeField] private GameObject readyMarker;
		[SerializeField] private GameObject upgradedMarker;
		private PlotProgress progress;
		public string Id => plotId;
		public ZoneId Zone => zone;
		public PlotState State => progress == null ? PlotState.Locked : progress.state;
		public bool IsUpgraded => progress != null && progress.upgraded;
		public float Remaining => progress == null ? 0f : progress.remainingSeconds;
		public event Action<CropPlot, CropId> Planted;
		public event Action<CropPlot, ItemId, int> Harvested;

		public void Initialize(PlotProgress saved, bool zoneUnlocked)
		{
			progress = saved ?? new PlotProgress
			{
				id = plotId,
				state = startsLocked || !zoneUnlocked ? PlotState.Locked : PlotState.Empty
			};
			if (zoneUnlocked && progress.state == PlotState.Locked && !startsLocked)
				progress.state = PlotState.Empty;
			RefreshVisual();
		}

		public void Unlock()
		{
			if (progress == null) return;
			if (progress.state == PlotState.Locked) progress.state = PlotState.Empty;
			RefreshVisual();
		}

		public bool Plant(CropId id, bool cropUnlocked, bool hasWell)
		{
			if (State != PlotState.Empty || !cropUnlocked) return false;
			var definition = Find(id);
			if (definition == null) return false;
			progress.crop = id;
			progress.durationSeconds = Mathf.Max(1f, Mathf.Max(definition.growthSeconds, id==CropId.Wheat?32f:id==CropId.Carrot?65f:100f) * (hasWell ? BalanceDefaults.WellTimeMultiplier : 1f));
			progress.remainingSeconds = progress.durationSeconds;
			progress.state = PlotState.Growing;
			RefreshVisual();
			Planted?.Invoke(this, id);
			return true;
		}

		public void ApplyWell()
		{
			if (State != PlotState.Growing) return;
			progress.remainingSeconds *= BalanceDefaults.WellTimeMultiplier;
			progress.durationSeconds *= BalanceDefaults.WellTimeMultiplier;
		}

		public void Tick(float dt)
		{
			if (State != PlotState.Growing || dt <= 0f) return;
			progress.remainingSeconds = Mathf.Max(0f, progress.remainingSeconds - dt);
			if (progress.remainingSeconds <= 0f) progress.state = PlotState.Ready;
			RefreshVisual();
		}

		public bool Harvest(EconomyService economy)
		{
			if (State != PlotState.Ready || economy == null) return false;
			var definition = Find(progress.crop);
			if (definition == null) return false;
			int amount = definition.harvestAmount + (progress.upgraded ? 1 : 0);
			economy.AddItem(definition.product, amount);
			progress.state = PlotState.Empty;
			progress.remainingSeconds = 0f;
			RefreshVisual();
			Harvested?.Invoke(this, definition.product, amount);
			return true;
		}

		public bool Upgrade()
		{
			if (progress == null || State == PlotState.Locked || IsUpgraded) return false;
			progress.upgraded = true;
			RefreshVisual();
			return true;
		}

		public PlotProgress Snapshot() => progress;

		private CropDefinition Find(CropId id)
		{
			if (crops == null) return null;
			foreach (var crop in crops)
				if (crop != null && crop.id == id) return crop;
			return null;
		}

		private void RefreshVisual()
		{
			int stage = -1;
			if (State == PlotState.Ready) stage = 2;
			else if (State == PlotState.Growing)
				stage = progress.remainingSeconds > progress.durationSeconds * 0.5f ? 0 : 1;
			SetStage(wheatStages, progress != null && progress.crop == CropId.Wheat ? stage : -1);
			SetStage(carrotStages, progress != null && progress.crop == CropId.Carrot ? stage : -1);
			SetStage(berryStages, progress != null && progress.crop == CropId.Berry ? stage : -1);
			if (readyMarker != null && readyMarker.activeSelf != (State == PlotState.Ready))
				readyMarker.SetActive(State == PlotState.Ready);
			if (upgradedMarker != null && upgradedMarker.activeSelf != IsUpgraded)
				upgradedMarker.SetActive(IsUpgraded);
		}

		private static void SetStage(GameObject[] stages, int stage)
		{
			if (stages == null) return;
			for (int i = 0; i < stages.Length; i++)
				if (stages[i] != null && stages[i].activeSelf != (i == stage))
					stages[i].SetActive(i == stage);
		}
	}
}
