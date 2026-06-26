using UnityEngine;

public enum HoldState
{
    Free,
    InView,
    InUse
}


public abstract class AbstractHold: MonoBehaviour
{
	public Material inUseMaterial;
	public Material inViewMaterial;

	Material originalMaterial;
	Renderer holdRenderer;
	HoldState currentState = HoldState.Free;

	public HoldState CurrentState
	{
		get { return currentState; }
		set
		{
			switch (value)
			{
				case HoldState.Free:
					holdRenderer.material = originalMaterial;
					break;
				case HoldState.InView:
					holdRenderer.material = inViewMaterial;
					break;
				case HoldState.InUse:
					holdRenderer.material = inUseMaterial;
					break;
			}
			currentState = value;
		}
	}

	void Awake()
	{
		holdRenderer = GetComponent<Renderer>();
		originalMaterial = holdRenderer.material;
	}
}
