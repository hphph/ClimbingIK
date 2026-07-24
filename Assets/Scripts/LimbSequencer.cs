using System;
using System.Collections.Generic;
using UnityEngine;

public enum LimbSequenceStrategy
{
    OneAtATime,
    MultipleAtATime
}

public class LimbSequencer
{
    PlayerController player;
    ClimbingMachine climbingMachine;
    Limb leftArm, rightArm, leftLeg, rightLeg;
	Limb[] activeLimbs => new Limb[] { leftArm, rightArm, leftLeg, rightLeg };
    Animator animator;
    List<Limb> limbQueue;


    public Limb[] ActiveLimbs => activeLimbs;
    public AbstractHold[] ActiveHolds => new AbstractHold[] { 
        leftArm.CurrentHold, 
        rightArm.CurrentHold, 
        leftLeg.CurrentHold, 
        rightLeg.CurrentHold 
    };
    

    public LimbSequencer(PlayerController player, Limb leftArm, Limb rightArm, Limb leftLeg, Limb rightLeg)
    {
        this.player = player;
        this.leftArm = leftArm;
        this.rightArm = rightArm;
        this.leftLeg = leftLeg;
        this.rightLeg = rightLeg;
        animator = player.GetComponent<Animator>();
        limbQueue = new List<Limb>(new Limb[] { leftArm, rightArm, leftLeg, rightLeg });
    }

    public LimbSequencer(ClimbingMachine climbingMachine, Limb leftArm, Limb rightArm, Limb leftLeg, Limb rightLeg)
    {
        this.climbingMachine = climbingMachine;
        this.leftArm = leftArm;
        this.rightArm = rightArm;
        this.leftLeg = leftLeg;
        this.rightLeg = rightLeg;
        animator = climbingMachine.GetComponent<Animator>();
        limbQueue = new List<Limb>(new Limb[] { leftArm, rightArm, leftLeg, rightLeg });
    }

    public void UpdateLimbs(LimbSequenceStrategy strategy = LimbSequenceStrategy.OneAtATime)
    {
        switch (strategy)
        {
            case LimbSequenceStrategy.OneAtATime: // Add countermeasure to crossing hands
                foreach (Limb limb in activeLimbs) if (limb.IsMoving) return;
                UpdateLimbsOneAtATime();
                break;
            case LimbSequenceStrategy.MultipleAtATime:
                UpdateLimbsMultipleAtATime();
                break;
        }
    }

    private void UpdateLimbsMultipleAtATime()
    {
        foreach(ClimbingHold hold in player.NearbyHolds)
		{
			if (hold.CurrentState == HoldState.InUse) continue;

            foreach(Limb limb in activeLimbs)
            {
                if (IsLimbCrossing(limb, hold)) continue;
                float currentDist = limb == null ? float.MaxValue : Vector3.Distance(limb.limbIdealPosition.transform.position, limb.CurrentHold.transform.position);
                float dist = Vector3.Distance(limb.limbIdealPosition.transform.position, hold.transform.position);
                if (dist < currentDist)
                {
                    player.StartHoldChange(limb, hold);
                    continue;
                }
                
            }
		}
    }

    private void UpdateLimbsOneAtATime()
    {
        bool hasChanged = false;
        for (int i = 0; i < 4; i++)
        {
            Limb limb = limbQueue[i];
            foreach(AbstractHold hold in player.NearbyHolds)
            {
                if (hold.CurrentState == HoldState.InUse) continue;
                if (IsLimbCrossing(limb, hold)) continue;

                float currentDist = limb == null ? float.MaxValue : Vector3.Distance(limb.limbIdealPosition.transform.position, limb.CurrentHold.transform.position);
                float dist = Vector3.Distance(limb.limbIdealPosition.transform.position, hold.transform.position);
                if (dist < currentDist)
                {
                    player.StartHoldChange(limb, hold);
                    hasChanged = true;
                }
            }
            if(hasChanged)
            {
                limbQueue.RemoveAt(i);
                limbQueue.Add(limb);
                return;
            }
        }
    }

    bool IsLimbCrossing(Limb limb, AbstractHold newHold)
    {
        Limb otherLimb = null;
        Vector3 standardDir = Vector3.zero;
        switch (limb.id)
        {
            case LimbId.LeftHand:
                otherLimb = rightArm;
                standardDir = player.transform.right;
                break;
            case LimbId.RightHand:
                otherLimb = leftArm;
                standardDir = -player.transform.right;
                break;
            case LimbId.LeftFoot:
                otherLimb = rightLeg;
                standardDir = player.transform.right;
                break;
            case LimbId.RightFoot:
                otherLimb = leftLeg;
                standardDir = -player.transform.right;
                break;
        }

        Vector3 otherLimbToNewHold = otherLimb.CurrentHold.transform.position - newHold.transform.position;
        otherLimbToNewHold.Normalize();
        float dotProduct = Vector3.Dot(otherLimbToNewHold, standardDir);
        return dotProduct < 0.05f;
    }
    public void UpdateLimbsClimbingMachine(LimbSequenceStrategy strategy = LimbSequenceStrategy.OneAtATime)
    {
        switch (strategy)
        {
            case LimbSequenceStrategy.OneAtATime: // Add countermeasure to crossing hands
                foreach (Limb limb in activeLimbs) if (limb.IsMoving) return;
                UpdateLimbsOneAtATimeClimbingMachine();
                break;
            case LimbSequenceStrategy.MultipleAtATime:
                UpdateLimbsMultipleAtATimeClimbingMachine();
                break;
        }
    }
        private void UpdateLimbsMultipleAtATimeClimbingMachine()
    {
        foreach(ClimbingHold hold in climbingMachine.NearbyHolds)
		{
			if (hold.CurrentState == HoldState.InUse) continue;

            foreach(Limb limb in activeLimbs)
            {
                if (IsLimbCrossing(limb, hold)) continue;
                float currentDist = limb == null ? float.MaxValue : Vector3.Distance(limb.limbIdealPosition.transform.position, limb.CurrentHold.transform.position);
                float dist = Vector3.Distance(limb.limbIdealPosition.transform.position, hold.transform.position);
                if (dist < currentDist)
                {
                    climbingMachine.StartHoldChange(limb, hold);
                    continue;
                }
                
            }
		}
    }

    private void UpdateLimbsOneAtATimeClimbingMachine()
    {
        bool hasChanged = false;
        for (int i = 0; i < 4; i++)
        {
            Limb limb = limbQueue[i];
            foreach(AbstractHold hold in climbingMachine.NearbyHolds)
            {
                if (hold.CurrentState == HoldState.InUse) continue;
                if (IsLimbCrossingClimbingMachine(limb, hold)) continue;

                float currentDist = limb == null ? float.MaxValue : Vector3.Distance(limb.limbIdealPosition.transform.position, limb.CurrentHold.transform.position);
                float dist = Vector3.Distance(limb.limbIdealPosition.transform.position, hold.transform.position);
                if (dist < currentDist)
                {
                    climbingMachine.StartHoldChange(limb, hold);
                    hasChanged = true;
                }
            }
            if(hasChanged)
            {
                limbQueue.RemoveAt(i);
                limbQueue.Add(limb);
                return;
            }
        }
    }

    bool IsLimbCrossingClimbingMachine(Limb limb, AbstractHold newHold)
    {
        Limb otherLimb = null;
        Vector3 standardDir = Vector3.zero;
        switch (limb.id)
        {
            case LimbId.LeftHand:
                otherLimb = rightArm;
                standardDir = climbingMachine.transform.right;
                break;
            case LimbId.RightHand:
                otherLimb = leftArm;
                standardDir = -climbingMachine.transform.right;
                break;
            case LimbId.LeftFoot:
                otherLimb = rightLeg;
                standardDir = climbingMachine.transform.right;
                break;
            case LimbId.RightFoot:
                otherLimb = leftLeg;
                standardDir = -climbingMachine.transform.right;
                break;
        }

        Vector3 otherLimbToNewHold = otherLimb.CurrentHold.transform.position - newHold.transform.position;
        otherLimbToNewHold.Normalize();
        float dotProduct = Vector3.Dot(otherLimbToNewHold, standardDir);
        return dotProduct < 0.05f;
    }
}
