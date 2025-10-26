using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
	public float movementSpeed;
	public float distanceFromWall;
	public ClimbingHold newHold;
	public ClimbingHold leftArm, rightArm, leftLeg, rightLeg;
	public GameObject leftHandIKTarget, rightHandIKTarget, leftFootIKTarget, rightFootIKTarget;
	public GameObject chest;

	LimbTarget leftHandCollider, rightHandCollider, leftFootCollider, rightFootCollider;
	InputAction moveAction;
	Rigidbody rb;

	void Start()
	{
		rb = GetComponent<Rigidbody>();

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
		Collider[] hitColliders = Physics.OverlapSphere(transform.position, 30f, LayerMask.GetMask("ClimbingHold"));
		foreach (Collider collider in hitColliders)
		{
			ClimbingHold climbingHold = collider.GetComponent<ClimbingHold>();
			if (climbingHold != null && climbingHold.CurrentState != ClimbingHold.HoldState.InUse) climbingHold.CurrentState = ClimbingHold.HoldState.InView;
		}
	}

	void Update()
	{
		Vector2 moveVec = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
		// Vector2 moveVec = moveAction.ReadValue<Vector2>();

		transform.position += (transform.up * moveVec.y + transform.right * moveVec.x) * movementSpeed * Time.deltaTime;
		if (!leftHandCollider.IsConnected || !rightHandCollider.IsConnected || !leftFootCollider || !rightFootCollider)
			transform.position -= (transform.up * moveVec.y + transform.right * moveVec.x) * movementSpeed * Time.deltaTime;
		Physics.Raycast(chest.transform.position, transform.forward, out RaycastHit rayInfo);
		transform.position += transform.forward * (rayInfo.distance - distanceFromWall) * 0.15f;
	}

	IEnumerator ChangeHold(ClimbingHold oldHold, GameObject target, ClimbingHold newHold)
	{
		while (Vector3.Distance(target.transform.position, newHold.transform.position) > 0.1f)
		{
			target.transform.position = Vector3.MoveTowards(target.transform.position, newHold.transform.position, Time.deltaTime * 0.1f);
			yield return null;
		}
		oldHold.CurrentState = ClimbingHold.HoldState.Free;
		newHold.CurrentState = ClimbingHold.HoldState.InUse;
	}
}
