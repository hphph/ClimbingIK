using System;
using UnityEngine;

public enum LimbSequenceStrategy
{
    OneAtATime,
    MultipleAtATime
}

public class LimbSequencer
{
    PlayerController player;
    Limb leftArm, rightArm, leftLeg, rightLeg;
	Limb[] activeLimbs => new Limb[] { leftArm, rightArm, leftLeg, rightLeg };
    Animator animator;


    public Limb[] ActiveLimbs => activeLimbs;
    public ClimbingHold[] ActiveHolds => new ClimbingHold[] { 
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
    }

    public void UpdateLimbs(LimbSequenceStrategy strategy = LimbSequenceStrategy.OneAtATime)
    {
        switch (strategy)
        {
            case LimbSequenceStrategy.OneAtATime:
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
			if (hold.CurrentState == ClimbingHold.HoldState.InUse) continue;

            foreach(Limb limb in activeLimbs)
            {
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
        throw new NotImplementedException();
    }
}
