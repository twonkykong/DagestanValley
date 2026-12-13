using DagestanValley.Core;
using UnityEngine;

namespace DagestanValley.Animals
{
	// Decorative movement only. The production timer belongs to AnimalPen.
	public sealed class AnimalWander : MonoBehaviour
	{
		[SerializeField] private AnimalPen pen;
		[SerializeField] private Transform visual;
		[SerializeField] private Animator animator;
		[SerializeField] private Transform boundsCenter;
		[SerializeField] private Vector2 boundsSize = new Vector2(3f, 3f);
		[SerializeField, Min(0.1f)] private float speed = 0.65f;
		[SerializeField, Min(1f)] private float rotationSpeed = 180f;
		[SerializeField] private Vector2 idleSeconds = new Vector2(1.5f, 4f);
		private Vector3 target;
		private float idle;
		private float eatingTime;
		private ProductionState previousState;
		private bool moving;
		private static readonly int Walk = Animator.StringToHash("Walk");
		private static readonly int Eating = Animator.StringToHash("Eating");
		private static readonly int Ready = Animator.StringToHash("Ready");

		private void OnEnable()
		{
			moving = false;
			idle = Random.Range(idleSeconds.x, idleSeconds.y);
			previousState = ProductionState.Waiting;
		}

		private void Update()
		{
			if (pen == null || visual == null || boundsCenter == null || !pen.IsOwned) return;
			if (previousState != pen.State && pen.State == ProductionState.Producing)
				eatingTime = 3f;
			previousState = pen.State;
			eatingTime = Mathf.Max(0f, eatingTime - Time.deltaTime);
			bool eating = eatingTime > 0f;
			if (!eating)
			{
				if (!moving)
				{
					idle -= Time.deltaTime;
					if (idle <= 0f)
					{
						target = boundsCenter.TransformPoint(new Vector3(
							Random.Range(-boundsSize.x, boundsSize.x) * 0.5f, 0,
							Random.Range(-boundsSize.y, boundsSize.y) * 0.5f));
						target.y = visual.position.y;
						moving = true;
					}
				}
				else
				{
					Vector3 delta = target - visual.position;
					if (delta.sqrMagnitude < 0.01f)
					{
						moving = false;
						idle = Random.Range(idleSeconds.x, idleSeconds.y);
					}
					else
					{
						var rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
						visual.rotation = Quaternion.RotateTowards(visual.rotation, rotation, rotationSpeed * Time.deltaTime);
						visual.position = Vector3.MoveTowards(visual.position, target, speed * Time.deltaTime);
					}
				}
			}
			if (animator != null)
			{
				animator.SetBool(Walk, moving && !eating);
				animator.SetBool(Eating, eating);
				animator.SetBool(Ready, pen.State == ProductionState.Ready);
			}
		}
	}
}
