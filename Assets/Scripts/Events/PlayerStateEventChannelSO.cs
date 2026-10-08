
using System;
using UnityEngine;
using UnityEngine.Events;


[CreateAssetMenu(menuName = "Events/PlayerState EventChannel", fileName = "PlayerState Event Channel")]
public class PlayerStateEventChannelSO : GenericEventChannelSO<EPlayerState>
{
    public override void RaiseEvent(EPlayerState parameter)
    {
        if (OnEventRaised == null)
            return;

        OnEventRaised.Invoke(parameter);
        Debug.Log($"{name} Raised: {parameter}");
    }
}
