using UnityEngine;

public class ClimbingHoldsData : ScriptableObject
{
    public Vector3[] holdPositions;
    public Vector3[] edgePositions;
    public Quaternion[] edgeRotations;
    public float[] edgeScales;
}
