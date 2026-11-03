using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class ClimbingMachine : MonoBehaviour
{
    public float movementSpeed;
	public float distanceFromWall;
	public float holdReachDistance;
	public float holdChangeSpeed;
    [Space]
    public GameObject leftHandIKTarget, rightHandIKTarget, leftFootIKTarget, rightFootIKTarget;
	public GameObject leftArmIdealPosition, rightArmIdealPosition, leftLegIdealPosition, rightLegIdealPosition;
    public TwoBoneIKConstraint leftLegConstraint, rightLegConstraint;
	public ChainIKConstraint leftArmConstraint, rightArmConstraint;
	public ClimbingPathFinder pathFinder;
	public Transform finishPosition;
    [HideInInspector] public List<AbstractHold> NearbyHolds => nearbyHolds;

	Rigidbody rb;
	Animator animator;
    Limb leftArm, rightArm, leftLeg, rightLeg;
	LimbSequencer limbSequencer;
	Vector3 currentVelocity;
	List<AbstractHold> nearbyHolds = new List<AbstractHold>();
	List<Vector3> path;
	int currentPathIndex = 0;
	bool hasInitialized = false;
	Vector3 startPosition;

	void Awake()
	{
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
		
		leftArm = new Limb(LimbId.LeftHand, animator.GetBoneTransform(HumanBodyBones.LeftHand), leftHandIKTarget.transform, leftArmIdealPosition.transform);
		rightArm = new Limb(LimbId.RightHand, animator.GetBoneTransform(HumanBodyBones.RightHand), rightHandIKTarget.transform, rightArmIdealPosition.transform);
		leftLeg = new Limb(LimbId.LeftFoot, animator.GetBoneTransform(HumanBodyBones.LeftFoot), leftFootIKTarget.transform, leftLegIdealPosition.transform);
		rightLeg = new Limb(LimbId.RightFoot, animator.GetBoneTransform(HumanBodyBones.RightFoot), rightFootIKTarget.transform, rightLegIdealPosition.transform);
		limbSequencer = new LimbSequencer(this, leftArm, rightArm, leftLeg, rightLeg);
	}

	IEnumerator Start()
	{
		Debug.Log("Starting Climbing Machine");
		animator.SetInteger("ClimbingState", ClimbingStateMachine.StateType.Climb.GetHashCode());
		while (!pathFinder.MeshEdgeDetection.HoldsGenerated)
		{
			yield return null;
		}
		InitializeIKTargets();
		startPosition = transform.position;
		Grid shortestPath = pathFinder.GetShortestPath(transform.position, finishPosition.position);
		path = shortestPath.GetPositions();
		hasInitialized = true;
	}

	public void FixedUpdate()
	{
		if (!hasInitialized) return;
		AssignNearbyHolds();
	}

	public void Update()
	{
		if (!hasInitialized) return;
		ClimbingMovement();
		UpdateInUseHolds();
	}

	void InitializeIKTargets()
    {
		AssignNearbyHolds();
		InitializeInUseHolds();

        leftHandIKTarget.transform.position = leftArm.CurrentHold.transform.position;
        rightHandIKTarget.transform.position = rightArm.CurrentHold.transform.position;
        leftFootIKTarget.transform.position = leftLeg.CurrentHold.transform.position;
        rightFootIKTarget.transform.position = rightLeg.CurrentHold.transform.position;

        leftArm.CurrentHold.CurrentState = HoldState.InUse;
        rightArm.CurrentHold.CurrentState = HoldState.InUse;
        leftLeg.CurrentHold.CurrentState = HoldState.InUse;
        rightLeg.CurrentHold.CurrentState = HoldState.InUse;

		Vector3 centroid = new Vector3(
            (leftArm.CurrentHold.transform.position.x + rightArm.CurrentHold.transform.position.x + leftLeg.CurrentHold.transform.position.x + rightLeg.CurrentHold.transform.position.x) / 4f,
            (leftArm.CurrentHold.transform.position.y + rightArm.CurrentHold.transform.position.y + leftLeg.CurrentHold.transform.position.y + rightLeg.CurrentHold.transform.position.y) / 4f,
            (leftArm.CurrentHold.transform.position.z + rightArm.CurrentHold.transform.position.z + leftLeg.CurrentHold.transform.position.z + rightLeg.CurrentHold.transform.position.z) / 4f
        );

		centroid -= transform.forward * distanceFromWall;
		Vector3 bodyOffset = animator.GetBoneTransform(HumanBodyBones.LeftFoot).position - animator.GetBoneTransform(HumanBodyBones.Chest).position;
        transform.position = centroid + bodyOffset;
    }

	void AssignNearbyHolds()
    {
        Collider[] hitColliders = Physics.OverlapSphere(animator.GetBoneTransform(HumanBodyBones.Chest).position, holdReachDistance, LayerMask.GetMask("ClimbingHold"));
        foreach (AbstractHold hold in nearbyHolds)
        {
            if (hold.CurrentState != HoldState.InUse) hold.CurrentState = HoldState.Free;
        }
        nearbyHolds.Clear();
        foreach (Collider collider in hitColliders)
        {
			AbstractHold climbingHold = collider.GetComponent<AbstractHold>();
            if (climbingHold.CurrentState != HoldState.InUse) 
			{
				climbingHold.CurrentState = HoldState.InView;
            	nearbyHolds.Add(climbingHold);
			}
        }
    }

	void ClimbingMovement()
    {
		if (currentPathIndex >= path.Count)
        {
            return;
        }

        Vector3 movementDirection = path[currentPathIndex] - transform.position;
		// Vector3 movementDirection = transform.up * moveVec.y + transform.right * moveVec.x;
		movementDirection.Normalize();
		// movementDirection = HoldBalance(movementDirection);

        transform.position += movementDirection * movementSpeed * Time.deltaTime;
        if (Physics.Raycast(animator.GetBoneTransform(HumanBodyBones.UpperChest).position, transform.forward, out RaycastHit rayInfo))
        {
            transform.position += transform.forward * (rayInfo.distance - distanceFromWall) * Time.deltaTime * 10f;
        }
		Vector3 handVec = rightArm.CurrentHold.transform.position - leftArm.CurrentHold.transform.position;

		Vector3 handVecXZ = new Vector3(handVec.x, 0f, handVec.z);
		
		handVecXZ.Normalize();

		Vector3 bodyNormal = new Vector3(-handVecXZ.z, 0f, handVecXZ.x);

		Debug.DrawRay(animator.GetBoneTransform(HumanBodyBones.LeftHand).position, handVecXZ, Color.blue);
		Debug.DrawRay(animator.GetBoneTransform(HumanBodyBones.LeftHand).position, bodyNormal, Color.green);
		Debug.DrawRay(animator.GetBoneTransform(HumanBodyBones.UpperChest).position, bodyNormal, Color.red);

		Quaternion targetRotation = Quaternion.LookRotation(bodyNormal, transform.up);
		transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, Time.deltaTime * 50f);
		leftHandIKTarget.transform.rotation = transform.rotation;
		rightHandIKTarget.transform.rotation = transform.rotation;
		leftFootIKTarget.transform.rotation = transform.rotation;
		rightFootIKTarget.transform.rotation = transform.rotation;

		Vector3 toTarget = path[currentPathIndex] - transform.position;
		toTarget.Normalize();

		if (Mathf.Abs(Vector3.Dot(toTarget, transform.forward)) > 0.95f)
		{
			currentPathIndex++;
		}
    }

    Vector3 HoldBalance(Vector3 movementDirection)
	{
		int inUseCount = 4;
		Vector3 sumHoldDirections = Vector3.zero;
		for (int i = 0; i < 4; i++)
		{
			if (limbSequencer.ActiveHolds[i] == null) continue;
			Vector3 holdDirection = limbSequencer.ActiveHolds[i].transform.position - limbSequencer.ActiveLimbs[i].limbTransform.position;
			float holdDistance = holdDirection.magnitude;
			if (holdDistance > 0.15f)
			{
				inUseCount--;
				holdDirection.Normalize();
				sumHoldDirections += holdDirection;
			}
		}
		if (inUseCount > 2) return movementDirection;
		sumHoldDirections.Normalize();
		float dot = Vector3.Dot(movementDirection.normalized, sumHoldDirections);
		return movementDirection * math.max(0, dot);
	}

	void InitializeInUseHolds()
	{
		float dist = float.MaxValue;
		AbstractHold closestHold = null;
		foreach (AbstractHold hold in nearbyHolds)
		{
			if (hold.CurrentState == HoldState.InUse) continue;
			float currentDist = Vector3.Distance(leftArmIdealPosition.transform.position, hold.transform.position);
			if (currentDist < dist)
			{
				dist = currentDist;
				closestHold = hold;
			}
		}
		leftArm.CurrentHold = closestHold;
		leftArm.CurrentHold.CurrentState = HoldState.InUse;
		dist = float.MaxValue;
		foreach (AbstractHold hold in nearbyHolds)
		{
			if (hold.CurrentState == HoldState.InUse) continue;
			float currentDist = Vector3.Distance(rightArmIdealPosition.transform.position, hold.transform.position);
			if (currentDist < dist)
			{
				dist = currentDist;
				closestHold = hold;
			}
		}
		rightArm.CurrentHold = closestHold;
		rightArm.CurrentHold.CurrentState = HoldState.InUse;
		dist = float.MaxValue;
		foreach (AbstractHold hold in nearbyHolds)
		{
			if (hold.CurrentState == HoldState.InUse) continue;
			float currentDist = Vector3.Distance(leftLegIdealPosition.transform.position, hold.transform.position);
			if (currentDist < dist)
			{
				dist = currentDist;
				closestHold = hold;
			}
		}
		leftLeg.CurrentHold = closestHold;
		leftLeg.CurrentHold.CurrentState = HoldState.InUse;
		dist = float.MaxValue;
		foreach (AbstractHold hold in nearbyHolds)
		{
			if (hold.CurrentState == HoldState.InUse) continue;
			float currentDist = Vector3.Distance(rightLegIdealPosition.transform.position, hold.transform.position);
			if (currentDist < dist)
			{
				dist = currentDist;
				closestHold = hold;
			}
		}
		rightLeg.CurrentHold = closestHold;
		rightLeg.CurrentHold.CurrentState = HoldState.InUse;
	}

	void UpdateInUseHolds()
	{
		limbSequencer.UpdateLimbsClimbingMachine();
	}

	IEnumerator ChangeHold(Limb limb, AbstractHold newHold)
	{
		limb.IsMoving = true;
		if (limb.CurrentHold != null)  limb.CurrentHold.CurrentState = HoldState.Free;
		newHold.CurrentState = HoldState.InUse;
		while (Vector3.Distance(limb.IKTarget.transform.position, newHold.transform.position) > 0.01f)
		{
			limb.IKTarget.transform.position = Vector3.MoveTowards(limb.IKTarget.transform.position, newHold.transform.position, Time.deltaTime * holdChangeSpeed);
			yield return null;
		}
		limb.CurrentHold = newHold;
		limb.IsMoving = false;
	}

	public void StartHoldChange(Limb limb, AbstractHold newHold)
	{
		if (limb.CurrentMoveCoroutine != null) StopCoroutine(limb.CurrentMoveCoroutine);
		limb.CurrentMoveCoroutine = StartCoroutine(ChangeHold(limb, newHold));
		limb.CurrentHold = newHold;
	}

	public void StopHoldChange(Limb limb)
	{
		if (limb.CurrentMoveCoroutine != null) StopCoroutine(limb.CurrentMoveCoroutine);
		limb.IsMoving = false;
	}
}
