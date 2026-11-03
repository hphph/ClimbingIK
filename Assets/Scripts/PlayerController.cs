using System.Collections;
using System.Collections.Generic;
using ClimbingStates;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
	public float movementSpeed;
	public float fallingSpeed;
	public float freeMovementSpeed;
	public float distanceFromWall;
	public float holdReachDistance;
	public float holdChangeSpeed;
	public float finishAngle;
	public float finishTransitionTime;
	[Header("Swing")]
	[Range(0.1f, 5f)] public float distanceFromSwingHold;
	[Range(0.1f, 30f)] public float swingSpeed;
	[Range(0.1f, 10f)] public float gravityFactor;
	[Range(0f, 1f)] public float swingDamping;
	[Space]
	public ClimbingStateMachine.StateType initialClimbingState;
	public GameObject leftHandIKTarget, rightHandIKTarget, leftFootIKTarget, rightFootIKTarget;
	public GameObject leftArmIdealPosition, rightArmIdealPosition, leftLegIdealPosition, rightLegIdealPosition;
	public Rig ikRig;
	public TwoBoneIKConstraint leftLegConstraint, rightLegConstraint;
	public ChainIKConstraint leftArmConstraint, rightArmConstraint;
	[Header("Ground check")]
	public float groundCheckRadius;
	public float groundCheckDistance;

	[HideInInspector] public List<AbstractHold> NearbyHolds => nearbyHolds;

	InputAction moveAction;
	Rigidbody rb;
	Animator animator;
	ClimbingStateMachine climbingStateMachine;
    Limb leftArm, rightArm, leftLeg, rightLeg;
	LimbSequencer limbSequencer;

	AbstractHold swingHold;
	Vector3 currentVelocity;
	List<AbstractHold> nearbyHolds = new List<AbstractHold>();
	Vector3 lastFinishHoldPosition;

	void Awake()
	{
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

		climbingStateMachine = new ClimbingStateMachine(this, initialClimbingState);
		leftArm = new Limb(LimbId.LeftHand, animator.GetBoneTransform(HumanBodyBones.LeftHand), leftHandIKTarget.transform, leftArmIdealPosition.transform);
		rightArm = new Limb(LimbId.RightHand, animator.GetBoneTransform(HumanBodyBones.RightHand), rightHandIKTarget.transform, rightArmIdealPosition.transform);
		leftLeg = new Limb(LimbId.LeftFoot, animator.GetBoneTransform(HumanBodyBones.LeftFoot), leftFootIKTarget.transform, leftLegIdealPosition.transform);
		rightLeg = new Limb(LimbId.RightFoot, animator.GetBoneTransform(HumanBodyBones.RightFoot), rightFootIKTarget.transform, rightLegIdealPosition.transform);
		limbSequencer = new LimbSequencer(this, leftArm, rightArm, leftLeg, rightLeg);
	}

	void Start()
    {
        moveAction = InputSystem.actions.FindAction("Move");
    }

    public void InitializeIKTargets()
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

		// ikRig.weight = 1;
		StartCoroutine(IKComplexTransition(0.2f, 0.2f, 1f));
    }

    void FixedUpdate()
    {
        if(climbingStateMachine.CurrentState != null) climbingStateMachine.CurrentState.OnFixedUpdate();
    }

    void Update()
    {
		if(climbingStateMachine.CurrentState != null) climbingStateMachine.CurrentState.OnUpdate();
    }

    public void AssignNearbyHolds()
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

    public void ClimbingMovement()
    {
        Vector2 moveVec = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        // Vector2 moveVec = moveAction.ReadValue<Vector2>();
		
		Vector3 movementDirection = transform.up * moveVec.y + transform.right * moveVec.x;
		movementDirection.Normalize();
		movementDirection = HoldBalance(movementDirection);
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
    }

    private Vector3 HoldBalance(Vector3 movementDirection)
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


    public void UpdateInUseHolds()
	{
		limbSequencer.UpdateLimbs();
	}

	public void InitializeSwingHold()
	{
		AssignNearbyHolds();
		currentVelocity = Vector3.zero;
		swingHold = null;
		Vector3 swingIdealPos = (leftArmIdealPosition.transform.position + rightArmIdealPosition.transform.position)/2f;
		float dist = float.MaxValue;
		foreach (AbstractHold hold in nearbyHolds)
		{
			float currentDist = Vector3.Distance(hold.transform.position, swingIdealPos);
			if(currentDist < dist)
			{
				dist = currentDist;
				swingHold = hold;
			}
		}
		swingHold.CurrentState = HoldState.InUse;
		StartCoroutine((new[] {
			ChangeHold(leftArm, swingHold),
			ChangeHold(rightArm, swingHold)
			}).GetEnumerator());

		leftLegConstraint.weight = 0;
		rightLegConstraint.weight = 0;
	}

	public void SwingMovement()
	{
		Vector2 moveVec = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));

		Vector3 chestPosition = animator.GetBoneTransform(HumanBodyBones.Chest).position;
		Vector3 chestToHold = swingHold.transform.position - chestPosition;
		Vector3 movementDirection = transform.right * moveVec.x;
		Vector3 gravitation = Physics.gravity.normalized * gravityFactor;

		Vector3 acceleration = Vector3.ProjectOnPlane(gravitation + movementDirection * swingSpeed, chestToHold);

		currentVelocity = Vector3.ProjectOnPlane(currentVelocity, chestToHold);
		currentVelocity += acceleration * Time.deltaTime;
		currentVelocity *= Mathf.Max(0f, 1f - swingDamping * Time.deltaTime);

		Vector3 nextChestPosition = chestPosition + currentVelocity * Time.deltaTime;
		Vector3 nextHoldDirection = nextChestPosition - swingHold.transform.position;
		nextHoldDirection.Normalize();
		Vector3 targetChestPosition = swingHold.transform.position + nextHoldDirection * distanceFromSwingHold;
		transform.position += targetChestPosition - chestPosition;
		if (Physics.Raycast(animator.GetBoneTransform(HumanBodyBones.UpperChest).position, transform.forward, out RaycastHit rayInfo))
		{
			transform.position += transform.forward * (rayInfo.distance - distanceFromWall) * Time.deltaTime * 10f;
		}
		nextHoldDirection = (animator.GetBoneTransform(HumanBodyBones.Chest).position - swingHold.transform.position).normalized;
		currentVelocity = Vector3.ProjectOnPlane(currentVelocity, nextHoldDirection);

		Vector3 forward = Vector3.ProjectOnPlane(transform.forward, nextHoldDirection);
		Quaternion targetRotation = Quaternion.LookRotation(forward.normalized, -nextHoldDirection);
		transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 20f);
	}

	public void OnEnterFall()
	{
		ikRig.weight = 0;
		animator.SetInteger("ClimbingState", ClimbingStateMachine.StateType.Fall.GetHashCode());
		transform.rotation = Quaternion.identity;
	}

	public void Falling()
	{

		Vector3 gravitation = Physics.gravity.normalized * gravityFactor;
		currentVelocity += gravitation * Time.deltaTime;
		transform.position = transform.position + currentVelocity * Time.deltaTime;

		animator.SetFloat("FallVelocity", currentVelocity.y);

		Quaternion targetRotation = Quaternion.LookRotation(transform.forward, Vector3.up);
		transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 10f);
	}

	public void FallingExit()
	{
		currentVelocity = Vector3.zero;
	}

	public bool IsGrounded()
	{
		int groundLayerMask = LayerMask.GetMask("Ground") | LayerMask.GetMask("Boulder");
		float radius = Mathf.Max(0.01f, groundCheckRadius);
		float distance = Mathf.Max(0f, groundCheckDistance);
		Vector3 sphereOrigin = transform.position + Vector3.up * radius;

		return Physics.SphereCast(sphereOrigin, radius, Vector3.down, out _, distance + radius, groundLayerMask, QueryTriggerInteraction.Ignore)
			|| Physics.CheckSphere(transform.position, radius, groundLayerMask, QueryTriggerInteraction.Ignore)
			|| Physics.CheckSphere(transform.position + Vector3.down * distance, radius, groundLayerMask, QueryTriggerInteraction.Ignore);
	}

	public void FreeMovement()
	{
		Vector2 moveVec = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
		moveVec.Normalize();
		transform.position += (transform.forward * moveVec.y + transform.right * moveVec.x * 0.8f) * freeMovementSpeed * Time.deltaTime;
		animator.SetFloat("GroundVelocity", moveVec.magnitude);
		animator.SetFloat("SideVelocity", moveVec.x);
	}

	public bool CanGrabHold()
	{
		if (nearbyHolds.Count >= 4) return true;
		Debug.Log($"Not enough holds in reach to grab onto {nearbyHolds.Count} holds in reach");
		return false;
	}

	public void SnapToGround()
	{
		int groundLayerMask = LayerMask.GetMask("Ground");

		if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 1f, groundLayerMask, QueryTriggerInteraction.Ignore))
		{
			transform.position = hit.point;
		}
	}

	public void SnapToBoulder()
	{
		int groundLayerMask = LayerMask.GetMask("Boulder");

		if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 1f, groundLayerMask, QueryTriggerInteraction.Ignore))
		{
			transform.position = hit.point;
		}
	}

	public void ClearHolds()
	{
		foreach (Limb limb in limbSequencer.ActiveLimbs)
		{
			limb.CurrentHold.CurrentState = HoldState.Free;
			limb.CurrentHold = null;
		}

		foreach (AbstractHold hold in nearbyHolds)
		{
			hold.CurrentState = HoldState.Free;
		}
		nearbyHolds.Clear();
	}

	public void ClearSwingHold()
	{
		leftLegConstraint.weight = 1;
		rightLegConstraint.weight = 1;
		swingHold.CurrentState = HoldState.Free;
		swingHold = null;
		leftArm.CurrentHold = null;
		rightArm.CurrentHold = null;
		foreach (AbstractHold hold in nearbyHolds)
		{
			hold.CurrentState = HoldState.Free;
		}
		nearbyHolds.Clear();
	}

	public void StopAllLimbMovement()
	{
		foreach (Limb limb in limbSequencer.ActiveLimbs)
		{
			StopHoldChange(limb);
		}
	}

	public void BoostSwingExit()
	{
		currentVelocity *= 1.5f;
		currentVelocity = Vector3.ProjectOnPlane(currentVelocity, transform.forward);
	}
	
	public bool CheckFaceAngle()
	{
		// Ray w dół z lewej i prawej ręki jeżeli kąt normala między Vector3.up jest mały to wtedy odpal Finish
		bool isHit = Physics.Raycast(leftArm.CurrentHold.transform.position + Vector3.up * 0.3f + transform.forward * 0.01f, Vector3.down, out RaycastHit hitInfo, 2f, LayerMask.GetMask("Boulder"));
		if(isHit)
		{
			if(Vector3.Dot(Vector3.up, hitInfo.normal) > Mathf.Cos(Mathf.Deg2Rad * finishAngle)) 
			{
				lastFinishHoldPosition = hitInfo.point;
				return true;
			}
		}
		isHit = Physics.Raycast(rightArm.CurrentHold.transform.position + Vector3.up * 0.3f + transform.forward * 0.01f, Vector3.down, out hitInfo, 2f, LayerMask.GetMask("Boulder"));
		if(isHit)
		{
			if(Vector3.Dot(Vector3.up, hitInfo.normal) > Mathf.Cos(Mathf.Deg2Rad * finishAngle))
			{
				lastFinishHoldPosition = hitInfo.point;
				return true;
			}
		}
		isHit = Physics.Raycast((leftArm.CurrentHold.transform.position + rightArm.CurrentHold.transform.position)/2 + Vector3.up + transform.forward * 0.5f, Vector3.down, out hitInfo, 10f, LayerMask.GetMask("Boulder"));
		Debug.DrawRay((leftArm.CurrentHold.transform.position + rightArm.CurrentHold.transform.position)/2 + Vector3.up + transform.forward * 0.5f, Vector3.down, Color.red);
		if(isHit)
		{
			Debug.Log(Vector3.Dot(Vector3.up, hitInfo.normal));
			Debug.DrawRay(hitInfo.point, hitInfo.normal, Color.orange);
			if(Vector3.Dot(Vector3.up, hitInfo.normal) > Mathf.Cos(Mathf.Deg2Rad * finishAngle))
			{
				lastFinishHoldPosition = hitInfo.point;
				return true;
			}
		}
		return false;
	}

	public void OnEnterFree()
	{
		animator.SetInteger("ClimbingState", ClimbingStateMachine.StateType.Free.GetHashCode());
		SnapToGround();
	}

	public void OnEnterClimb()
	{
		animator.SetInteger("ClimbingState", ClimbingStateMachine.StateType.Climb.GetHashCode());
	}

	public void OnEnterFinish()
    {
        ikRig.weight = 0;
        animator.SetInteger("ClimbingState", ClimbingStateMachine.StateType.Finish.GetHashCode());
        StartCoroutine(MoveToNewPosition());
    }

    IEnumerator MoveToNewPosition()
    {
		if (finishTransitionTime <= 0f)
		{
			transform.position = lastFinishHoldPosition;
			SnapToBoulder();
			yield break;
		}

		float transitionTime = 0f;
		Vector3 startPosition = transform.position;

		while (transitionTime < finishTransitionTime)
		{
			float t = Mathf.Clamp01(transitionTime / finishTransitionTime);
			transform.position = Vector3.Lerp(startPosition, lastFinishHoldPosition, t);
			transitionTime += Time.deltaTime;
			yield return null;
		}

		transform.position = lastFinishHoldPosition;
		SnapToBoulder();
    }

    public void OnExitFinish()
	{
		
	}

	void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
        Gizmos.DrawWireSphere(GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest).position, holdReachDistance);

		Gizmos.color = Color.yellow;
		float radius = Mathf.Max(0.01f, groundCheckRadius);
		float distance = Mathf.Max(0f, groundCheckDistance);
		Vector3 sphereOrigin = transform.position + Vector3.up * radius;
		Vector3 sphereEnd = transform.position + Vector3.down * distance;

		Gizmos.DrawLine(sphereOrigin, sphereEnd);
		Gizmos.DrawWireSphere(sphereOrigin, radius);
		Gizmos.DrawWireSphere(sphereEnd, radius);
    }

	IEnumerator IKTransition(float duration, float targetWeight)
	{
		float startWeight = ikRig.weight;
		float elapsedTime = 0f;

		while (elapsedTime < duration)
		{
			elapsedTime += Time.deltaTime;
			float t = Mathf.Clamp01(elapsedTime / duration);
			ikRig.weight = Mathf.Lerp(startWeight, targetWeight, t);
			yield return null;
		}

		ikRig.weight = targetWeight;
	}

	IEnumerator IKComplexTransition(float handsDuration, float feetDuration, float targetWeight)
	{
		leftArmConstraint.weight = 0f;
		rightArmConstraint.weight = 0f;
		leftLegConstraint.weight = 0f;
		rightLegConstraint.weight = 0f;
		ikRig.weight = 1f;
		float startWeight = leftArmConstraint.weight;
		float elapsedTime = 0f;

		while (elapsedTime < handsDuration)
		{
			elapsedTime += Time.deltaTime;
			float t = Mathf.Clamp01(elapsedTime / handsDuration);
			leftArmConstraint.weight = Mathf.Lerp(startWeight, targetWeight, t);
			rightArmConstraint.weight = Mathf.Lerp(startWeight, targetWeight, t);
			yield return null;
		}
		leftArmConstraint.weight = targetWeight;
		rightArmConstraint.weight = targetWeight;

		startWeight = leftLegConstraint.weight;
		elapsedTime = 0f;
		while (elapsedTime < feetDuration)
		{
			elapsedTime += Time.deltaTime;
			float t = Mathf.Clamp01(elapsedTime / feetDuration);
			leftLegConstraint.weight = Mathf.Lerp(startWeight, targetWeight, t);
			yield return null;
		}
		leftLegConstraint.weight = targetWeight;

		startWeight = rightLegConstraint.weight;
		elapsedTime = 0f;
		while (elapsedTime < feetDuration)
		{
			elapsedTime += Time.deltaTime;
			float t = Mathf.Clamp01(elapsedTime / feetDuration);
			rightLegConstraint.weight = Mathf.Lerp(startWeight, targetWeight, t);
			yield return null;
		}
		rightLegConstraint.weight = targetWeight;
	}
}
