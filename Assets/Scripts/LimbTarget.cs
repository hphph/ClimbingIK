using UnityEngine;

public class LimbTarget : MonoBehaviour
{
	public bool IsConnected => isConnected;
	bool isConnected = true;

	void OnCollisionEnter(Collision collision)
	{
		if (collision.collider.tag == "ClimbingHold")
		{
			isConnected = false;
		}	
	}

	void OnCollisionExit(Collision collision)
	{
		if (collision.collider.tag == "ClimbingHold")
		{
			isConnected = false;
		}	
	}
}
