using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
	public float movementSpeed;
	public float fallingSpeed;
	public float distanceFromWall;
	public float holdReachDistance;
	public float holdChangeSpeed;
	public ClimbingHold newHold;
	public ClimbingHold leftArm, rightArm, leftLeg, rightLeg;
	public GameObject leftHandIKTarget, rightHandIKTarget, leftFootIKTarget, rightFootIKTarget;
	public GameObject leftArmIdealPosition, rightArmIdealPosition, leftLegIdealPosition, rightLegIdealPosition;
	public ClimbingStateMachine.StateType initialClimbingState;
	public Rig ikRig;


	InputAction moveAction;
	Rigidbody rb;
	Animator animator;
	ClimbingStateMachine climbingStateMachine;

	LimbTarget leftHandCollider, rightHandCollider, leftFootCollider, rightFootCollider;
	List<ClimbingHold> nearbyHolds = new List<ClimbingHold>();
	Coroutine leftArmCoroutine, rightArmCoroutine, leftLegCoroutine, rightLegCoroutine;

	Queue<Coroutine> holdChangeQueue;


	void Start()
	{
		rb = GetComponent<Rigidbody>();
		animator = GetComponent<Animator>();
		climbingStateMachine = new ClimbingStateMachine(this, initialClimbingState);

		
		leftHandIKTarget.transform.position = leftArm.transform.position;
		rightHandIKTarget.transform.position = rightArm.transform.position;
		leftFootIKTarget.transform.position = leftLeg.transform.position;
		rightFootIKTarget.transform.position = rightLeg.transform.position;

		leftArm.CurrentState = ClimbingHold.HoldState.InUse;
		rightArm.CurrentState = ClimbingHold.HoldState.InUse;
		leftLeg.CurrentState = ClimbingHold.HoldState.InUse;
		rightLeg.CurrentState = ClimbingHold.HoldState.InUse;

		leftHandCollider = leftHandIKTarget.GetComponent<LimbTarget>();
		rightHandCollider = rightHandIKTarget.GetComponent<LimbTarget>();
		leftFootCollider = leftFootIKTarget.GetComponent<LimbTarget>();
		rightFootCollider = rightFootIKTarget.GetComponent<LimbTarget>();

		Vector3 intersectionPoint = new Vector3(
			(leftArm.transform.position.x + rightArm.transform.position.x + leftLeg.transform.position.x + rightLeg.transform.position.x) / 4f,
			((leftArm.transform.position.y + rightArm.transform.position.y + leftLeg.transform.position.y + rightLeg.transform.position.y) / 4f) - 1f,
			((leftArm.transform.position.z + rightArm.transform.position.z + leftLeg.transform.position.z + rightLeg.transform.position.z) / 4f) +
			leftArm.transform.forward.z * 1.8f
		);

		transform.position = intersectionPoint;

		moveAction = InputSystem.actions.FindAction("Move");
	}

	void FixedUpdate()
    {
        climbingStateMachine.CurrentState.OnFixedUpdate();
    }

    void Update()
    {
        climbingStateMachine.CurrentState.OnUpdate();
    }

    public void AssignNearbyHolds()
    {
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, holdReachDistance, LayerMask.GetMask("ClimbingHold"));
        foreach (ClimbingHold hold in nearbyHolds)
        {
            if (hold.CurrentState != ClimbingHold.HoldState.InUse) hold.CurrentState = ClimbingHold.HoldState.Free;
        }
        nearbyHolds.Clear();
        foreach (Collider collider in hitColliders)
        {
            ClimbingHold climbingHold = collider.GetComponent<ClimbingHold>();
            if (climbingHold.CurrentState != ClimbingHold.HoldState.InUse) climbingHold.CurrentState = ClimbingHold.HoldState.InView;
            nearbyHolds.Add(climbingHold);
        }
    }

    public void ClimbingMovement()
    {
        Vector2 moveVec = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        // Vector2 moveVec = moveAction.ReadValue<Vector2>();

        transform.position += (transform.up * moveVec.y + transform.right * moveVec.x) * movementSpeed * Time.deltaTime;
        if (!leftHandCollider.IsConnected || !rightHandCollider.IsConnected || !leftFootCollider || !rightFootCollider)
            transform.position -= (transform.up * moveVec.y + transform.right * moveVec.x) * movementSpeed * Time.deltaTime;
        Physics.Raycast(animator.GetBoneTransform(HumanBodyBones.UpperChest).position, transform.forward, out RaycastHit rayInfo);
        transform.position += transform.forward * (rayInfo.distance - distanceFromWall) * 0.15f;
    }

    IEnumerator ChangeHold(ClimbingHold oldHold, GameObject target, ClimbingHold newHold)
	{
		oldHold.CurrentState = ClimbingHold.HoldState.Free;
		newHold.CurrentState = ClimbingHold.HoldState.InUse;
		while (Vector3.Distance(target.transform.position, newHold.transform.position) > 0.1f)
		{
			target.transform.position = Vector3.MoveTowards(target.transform.position, newHold.transform.position, Time.deltaTime * holdChangeSpeed);
			yield return null;
		}
	}

	public void UpdateInUseHolds()
	{
		foreach(ClimbingHold hold in nearbyHolds)
		{
			if (hold.CurrentState == ClimbingHold.HoldState.InUse) continue;

			float currentDist = Vector3.Distance(leftArmIdealPosition.transform.position, leftArm.transform.position);
			float dist = Vector3.Distance(leftArmIdealPosition.transform.position, hold.transform.position);
			if (dist < currentDist)
			{
				if (leftArmCoroutine != null) StopCoroutine(leftArmCoroutine);
				leftArmCoroutine = StartCoroutine(ChangeHold(leftArm, leftHandIKTarget, hold));
				leftArm = hold;
				continue;
			}

			currentDist = Vector3.Distance(rightArmIdealPosition.transform.position, rightArm.transform.position);
			dist = Vector3.Distance(rightArmIdealPosition.transform.position, hold.transform.position);
			if (dist < currentDist)
			{
				if (rightArmCoroutine != null) StopCoroutine(rightArmCoroutine);
				rightArmCoroutine = StartCoroutine(ChangeHold(rightArm, rightHandIKTarget, hold));
				rightArm = hold;
				continue;
			}

			currentDist = Vector3.Distance(leftLegIdealPosition.transform.position, leftLeg.transform.position);
			dist = Vector3.Distance(leftLegIdealPosition.transform.position, hold.transform.position);
			if (dist < currentDist)
			{
				if (leftLegCoroutine != null) StopCoroutine(leftLegCoroutine);
				leftLegCoroutine = StartCoroutine(ChangeHold(leftLeg, leftFootIKTarget, hold));
				leftLeg = hold;
				continue;
			}

			currentDist = Vector3.Distance(rightLegIdealPosition.transform.position, rightLeg.transform.position);
			dist = Vector3.Distance(rightLegIdealPosition.transform.position, hold.transform.position);
			if (dist < currentDist)
			{
				if (rightLegCoroutine != null) StopCoroutine(rightLegCoroutine);
				rightLegCoroutine = StartCoroutine(ChangeHold(rightLeg, rightFootIKTarget, hold));
				rightLeg = hold;
				continue;
			}	
		}
	}

	public void FallStart()
	{
		ikRig.weight = 0;
	}

	public void Falling()
	{
		transform.position += -transform.up * fallingSpeed * Time.deltaTime;
	}

	public bool IsGrounded()
	{
		return Physics.Raycast(animator.GetBoneTransform(HumanBodyBones.RightFoot).position, -transform.up, 0.1f);
	}

	void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
        Gizmos.DrawWireSphere(GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest).position, holdReachDistance);
    }
}
