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
		private Transform head, foreLeft, foreRight, hindLeft, hindRight;
		private float stride, gait, graze;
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
			if (visual != null && pen != null && animator == null && pen.Id != AnimalId.Chicken)
			{
				head = visual.Find("Head");
				foreLeft = visual.Find("ForeLeft");
				foreRight = visual.Find("ForeRight");
				hindLeft = visual.Find("HindLeft");
				hindRight = visual.Find("HindRight");
				if (foreLeft == null || foreRight == null || hindLeft == null || hindRight == null)
					head = null;
			}
			moving = false;
			eatingTime = stride = gait = graze = 0f;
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
			bool stepping = false;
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
						// Keep the muzzle away from the front fence at full turn.
						if (head != null) target += boundsCenter.forward * .35f;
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
						// Turn before stepping so a short walk never slides backwards.
						stepping = head == null || Vector3.Dot(visual.forward, delta.normalized) > .84f;
						if (stepping) visual.position = Vector3.MoveTowards(visual.position, target, speed * Time.deltaTime);
					}
				}
			}
			if (head != null && Time.deltaTime > 0f) AnimateLivestock(stepping, eating);
			if (animator != null)
			{
				animator.SetBool(Walk, moving && !eating);
				animator.SetBool(Eating, eating);
				animator.SetBool(Ready, pen.State == ProductionState.Ready);
			}
		}

		private void AnimateLivestock(bool stepping, bool eating)
		{
			float dt = Time.deltaTime;
			float clock = Time.time + (int)pen.Id * 2.3f;
			gait = Mathf.MoveTowards(gait, stepping ? 1f : 0f, dt * 7f);
			graze = Mathf.MoveTowards(graze, eating ? 1f : 0f, dt * 2.6f);
			stride = Mathf.Repeat(stride + dt * speed * (pen.Id == AnimalId.Cow ? 12f : 17f), Mathf.PI * 2f);
			float swing = Mathf.Sin(stride) * 11f * gait;
			float nod = Mathf.Lerp(4f * Mathf.Sin(clock * 1.6f), 48f + 5f * Mathf.Sin(clock * 7f), graze);
			head.localRotation = Quaternion.Euler(nod + Mathf.Abs(swing) * .3f, 9f * Mathf.Sin(clock * 1.1f), 0);
			foreLeft.localRotation = hindRight.localRotation = Quaternion.Euler(swing, 0, 0);
			foreRight.localRotation = hindLeft.localRotation = Quaternion.Euler(-swing, 0, 0);
		}
	}
}
