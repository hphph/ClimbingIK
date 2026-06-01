using System.Collections;
using System.Collections.Generic;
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


	InputAction moveAction;
	Rigidbody rb;
	Animator animator;
	ClimbingStateMachine climbingStateMachine;

	ClimbingHold leftArm, rightArm, leftLeg, rightLeg;
	ClimbingHold[] currentUsedHolds => new ClimbingHold[] { leftArm, rightArm, leftLeg, rightLeg };
	ClimbingHold swingHold;
	Vector3 currentVelocity;
	Transform[] limbTransforms;
	List<ClimbingHold> nearbyHolds = new List<ClimbingHold>();
	Coroutine leftArmCoroutine, rightArmCoroutine, leftLegCoroutine, rightLegCoroutine;

	Queue<Coroutine> holdChangeQueue;

	void Awake()
	{
		climbingStateMachine = new ClimbingStateMachine(this, initialClimbingState);
	}

	void Start()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

		limbTransforms = new Transform[]
		{
			animator.GetBoneTransform(HumanBodyBones.LeftHand),
			animator.GetBoneTransform(HumanBodyBones.RightHand),
			animator.GetBoneTransform(HumanBodyBones.LeftFoot),
			animator.GetBoneTransform(HumanBodyBones.RightFoot)
		};

        moveAction = InputSystem.actions.FindAction("Move");
    }

    public void InitializeIKTargets()
    {
		AssignNearbyHolds();
		InitilizeInUseHolds();

        leftHandIKTarget.transform.position = leftArm.transform.position;
        rightHandIKTarget.transform.position = rightArm.transform.position;
        leftFootIKTarget.transform.position = leftLeg.transform.position;
        rightFootIKTarget.transform.position = rightLeg.transform.position;

        leftArm.CurrentState = ClimbingHold.HoldState.InUse;
        rightArm.CurrentState = ClimbingHold.HoldState.InUse;
        leftLeg.CurrentState = ClimbingHold.HoldState.InUse;
        rightLeg.CurrentState = ClimbingHold.HoldState.InUse;

		Vector3 centroid = new Vector3(
            (leftArm.transform.position.x + rightArm.transform.position.x + leftLeg.transform.position.x + rightLeg.transform.position.x) / 4f,
            (leftArm.transform.position.y + rightArm.transform.position.y + leftLeg.transform.position.y + rightLeg.transform.position.y) / 4f,
            (leftArm.transform.position.z + rightArm.transform.position.z + leftLeg.transform.position.z + rightLeg.transform.position.z) / 4f
        );

		centroid -= transform.forward * distanceFromWall;
        transform.position = centroid;
		ikRig.weight = 1;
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
            if (climbingHold.CurrentState != ClimbingHold.HoldState.InUse) 
			{
				climbingHold.CurrentState = ClimbingHold.HoldState.InView;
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
		Vector3 handVec = rightArm.transform.position - leftArm.transform.position;

		// Project onto XZ plane
		Vector3 handVecXZ = new Vector3(handVec.x, 0f, handVec.z);

		
		handVecXZ.Normalize();

		// Perpendicular on XZ plane
		Vector3 bodyNormal = new Vector3(-handVecXZ.z, 0f, handVecXZ.x);
		// Or the opposite direction:
		// Vector3 bodyNormal = new Vector3(handVecXZ.z, 0f, -handVecXZ.x);

		Debug.DrawRay(animator.GetBoneTransform(HumanBodyBones.LeftHand).position, handVecXZ, Color.blue);
		Debug.DrawRay(animator.GetBoneTransform(HumanBodyBones.LeftHand).position, bodyNormal, Color.green);
		Debug.DrawRay(animator.GetBoneTransform(HumanBodyBones.UpperChest).position, bodyNormal, Color.red);

		Quaternion targetRotation = Quaternion.LookRotation(bodyNormal, transform.up);
		Debug.Log($"Target rotation: {targetRotation.eulerAngles}");
		transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, Time.deltaTime * 50f);
    }

    private Vector3 HoldBalance(Vector3 movementDirection)
	{
		int inUseCount = 4;
		Vector3 sumHoldDirections = Vector3.zero;
		for (int i = 0; i < 4; i++)
		{
			if (currentUsedHolds[i] == null) continue;
			Vector3 holdDirection = currentUsedHolds[i].transform.position - limbTransforms[i].position;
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

    IEnumerator ChangeHold(ClimbingHold oldHold, GameObject target, ClimbingHold newHold)
	{
		oldHold.CurrentState = ClimbingHold.HoldState.Free;
		newHold.CurrentState = ClimbingHold.HoldState.InUse;
		while (Vector3.Distance(target.transform.position, newHold.transform.position) > 0.01f)
		{
			target.transform.position = Vector3.MoveTowards(target.transform.position, newHold.transform.position, Time.deltaTime * holdChangeSpeed);
			yield return null;
		}
	}

	void InitilizeInUseHolds()
	{
		float dist = float.MaxValue;
		ClimbingHold closestHold = null;
		foreach (ClimbingHold hold in nearbyHolds)
		{
			if (hold.CurrentState == ClimbingHold.HoldState.InUse) continue;
			float currentDist = Vector3.Distance(leftArmIdealPosition.transform.position, hold.transform.position);
			if (currentDist < dist)
			{
				dist = currentDist;
				closestHold = hold;
			}
		}
		leftArm = closestHold;
		leftArm.CurrentState = ClimbingHold.HoldState.InUse;
		dist = float.MaxValue;
		foreach (ClimbingHold hold in nearbyHolds)
		{
			if (hold.CurrentState == ClimbingHold.HoldState.InUse) continue;
			float currentDist = Vector3.Distance(rightArmIdealPosition.transform.position, hold.transform.position);
			if (currentDist < dist)
			{
				dist = currentDist;
				closestHold = hold;
			}
		}
		rightArm = closestHold;
		rightArm.CurrentState = ClimbingHold.HoldState.InUse;
		dist = float.MaxValue;
		foreach (ClimbingHold hold in nearbyHolds)
		{
			if (hold.CurrentState == ClimbingHold.HoldState.InUse) continue;
			float currentDist = Vector3.Distance(leftLegIdealPosition.transform.position, hold.transform.position);
			if (currentDist < dist)
			{
				dist = currentDist;
				closestHold = hold;
			}
		}
		leftLeg = closestHold;
		leftLeg.CurrentState = ClimbingHold.HoldState.InUse;
		dist = float.MaxValue;
		foreach (ClimbingHold hold in nearbyHolds)
		{
			if (hold.CurrentState == ClimbingHold.HoldState.InUse) continue;
			float currentDist = Vector3.Distance(rightLegIdealPosition.transform.position, hold.transform.position);
			if (currentDist < dist)
			{
				dist = currentDist;
				closestHold = hold;
			}
		}
		rightLeg = closestHold;
		rightLeg.CurrentState = ClimbingHold.HoldState.InUse;
	}


    public void UpdateInUseHolds()
	{
		foreach(ClimbingHold hold in nearbyHolds)
		{
			if (hold.CurrentState == ClimbingHold.HoldState.InUse) continue;

			float currentDist = leftArm == null ? float.MaxValue : Vector3.Distance(leftArmIdealPosition.transform.position, leftArm.transform.position);
			float dist = Vector3.Distance(leftArmIdealPosition.transform.position, hold.transform.position);
			if (dist < currentDist)
			{
				if (leftArmCoroutine != null) StopCoroutine(leftArmCoroutine);
				if(leftArm != null) leftArmCoroutine = StartCoroutine(ChangeHold(leftArm, leftHandIKTarget, hold));
				leftArm = hold;
				continue;
			}

			currentDist = rightArm == null ? float.MaxValue : Vector3.Distance(rightArmIdealPosition.transform.position, rightArm.transform.position);
			dist = Vector3.Distance(rightArmIdealPosition.transform.position, hold.transform.position);
			if (dist < currentDist)
			{
				if (rightArmCoroutine != null) StopCoroutine(rightArmCoroutine);
				if (rightArm != null) rightArmCoroutine = StartCoroutine(ChangeHold(rightArm, rightHandIKTarget, hold));
				rightArm = hold;
				continue;
			}

			currentDist = leftLeg == null ? float.MaxValue : Vector3.Distance(leftLegIdealPosition.transform.position, leftLeg.transform.position);
			dist = Vector3.Distance(leftLegIdealPosition.transform.position, hold.transform.position);
			if (dist < currentDist)
			{
				if (leftLegCoroutine != null) StopCoroutine(leftLegCoroutine);
				if (leftLeg != null) leftLegCoroutine = StartCoroutine(ChangeHold(leftLeg, leftFootIKTarget, hold));
				leftLeg = hold;
				continue;
			}

			currentDist = rightLeg == null ? float.MaxValue : Vector3.Distance(rightLegIdealPosition.transform.position, rightLeg.transform.position);
			dist = Vector3.Distance(rightLegIdealPosition.transform.position, hold.transform.position);
			if (dist < currentDist)
			{
				if (rightLegCoroutine != null) StopCoroutine(rightLegCoroutine);
				if (rightLeg != null) rightLegCoroutine = StartCoroutine(ChangeHold(rightLeg, rightFootIKTarget, hold));
				rightLeg = hold;
				continue;
			}	
		}
	}

	public void InitializeSwingHold()
	{
		// ClearHolds();
		AssignNearbyHolds();
		currentVelocity = Vector3.zero;
		swingHold = null;
		Vector3 swingIdealPos = (leftArmIdealPosition.transform.position + rightArmIdealPosition.transform.position)/2f;
		float dist = float.MaxValue;
		foreach (ClimbingHold hold in nearbyHolds)
		{
			float currentDist = Vector3.Distance(hold.transform.position, swingIdealPos);
			if(currentDist < dist)
			{
				dist = currentDist;
				swingHold = hold;
			}
		}
		swingHold.CurrentState = ClimbingHold.HoldState.InUse;
		StartCoroutine((new[] {
			ChangeHold(swingHold, leftHandIKTarget, swingHold),
			ChangeHold(swingHold, rightHandIKTarget, swingHold)
			}).GetEnumerator());

	}

	public void SwingMovement()
	{
		Vector2 moveVec = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));

		Vector3 chestToHold = swingHold.transform.position - transform.position; 
		Vector3 movementDirection = transform.right * moveVec.x;
		Vector3 gravitation = Physics.gravity.normalized * gravityFactor;

		Vector3 acceleration = Vector3.ProjectOnPlane(gravitation + movementDirection * swingSpeed, chestToHold);

		currentVelocity = Vector3.ProjectOnPlane(currentVelocity, chestToHold);
		currentVelocity += acceleration * Time.deltaTime;
		currentVelocity *= Mathf.Max(0f, 1f - swingDamping * Time.deltaTime);

		Vector3 nextPosition = transform.position + currentVelocity * Time.deltaTime;
		Vector3 nextHoldDirection = nextPosition - swingHold.transform.position;
		nextHoldDirection.Normalize();
		transform.position = swingHold.transform.position + nextHoldDirection * distanceFromSwingHold;
		if (Physics.Raycast(animator.GetBoneTransform(HumanBodyBones.UpperChest).position, transform.forward, out RaycastHit rayInfo))
		{
			transform.position += transform.forward * (rayInfo.distance - distanceFromWall) * Time.deltaTime * 10f;
		}
		currentVelocity = Vector3.ProjectOnPlane(currentVelocity, nextHoldDirection);

		Vector3 forward = Vector3.ProjectOnPlane(transform.forward, nextHoldDirection);
		Quaternion targetRotation = Quaternion.LookRotation(forward.normalized, -nextHoldDirection);
		transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 20f);
	}

	public void FallStart()
	{
		ikRig.weight = 0;
	}

	public void Falling()
	{
		Vector3 gravitation = Physics.gravity.normalized * gravityFactor;
		currentVelocity += gravitation * Time.deltaTime;
		transform.position = transform.position + currentVelocity * Time.deltaTime;

		Quaternion targetRotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
		transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 10f);
	}

	public void FallingExit()
	{
		currentVelocity = Vector3.zero;
	}

	public bool IsGrounded()
	{
		return Physics.Raycast(animator.GetBoneTransform(HumanBodyBones.RightFoot).position, Vector3.down, 0.1f);
	}

	public void FreeMovement()
	{
		Vector2 moveVec = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
		transform.position += (transform.forward * moveVec.y + transform.right * moveVec.x) * freeMovementSpeed * Time.deltaTime;
	}

	public bool CanGrabHold()
	{
		if (nearbyHolds.Count >= 4) return true;
		Debug.Log($"Not enough holds in reach to grab onto {nearbyHolds.Count} holds in reach");
		return false;
	}

	public void ClearHolds()
	{
		leftArm.CurrentState = ClimbingHold.HoldState.Free;
		rightArm.CurrentState = ClimbingHold.HoldState.Free;
		leftLeg.CurrentState = ClimbingHold.HoldState.Free;
		rightLeg.CurrentState = ClimbingHold.HoldState.Free;
		leftArm = null;
		rightArm = null;
		leftLeg = null;
		rightLeg = null;
		foreach (ClimbingHold hold in nearbyHolds)
		{
			hold.CurrentState = ClimbingHold.HoldState.Free;
		}
		nearbyHolds.Clear();
	}

	public void ClearSwingHold()
	{
		swingHold.CurrentState = ClimbingHold.HoldState.Free;
		swingHold = null;
		leftArm = null;
		rightArm = null;
		foreach (ClimbingHold hold in nearbyHolds)
		{
			hold.CurrentState = ClimbingHold.HoldState.Free;
		}
		nearbyHolds.Clear();
	}

	void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
        Gizmos.DrawWireSphere(GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest).position, holdReachDistance);
    }
}
