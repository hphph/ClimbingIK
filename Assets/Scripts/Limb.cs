using UnityEngine;
using UnityEngine.Animations.Rigging;

public enum LimbId
{
    LeftHand,
    RightHand,
    LeftFoot,
    RightFoot
}

public class Limb
{
    AbstractHold currentHold;
    Coroutine currentMoveCoroutine;
    bool isMoving;
    public readonly LimbId id;
    public readonly Transform limbTransform;
    public readonly Transform IKTarget;
    public readonly Transform limbIdealPosition;

    public AbstractHold CurrentHold 
    {
        get => currentHold;
        set => currentHold = value;
    }

    public Coroutine CurrentMoveCoroutine
    {
        get => currentMoveCoroutine;
        set => currentMoveCoroutine = value;
    }

    public bool IsMoving
    {
        get => isMoving;
        set => isMoving = value;
    }

    public Limb(LimbId id, Transform limbTransform, Transform IKTarget, Transform limbIdealPosition)
    {
        this.id = id;
        this.limbTransform = limbTransform;
        this.IKTarget = IKTarget;
        this.limbIdealPosition = limbIdealPosition;
    }

}
