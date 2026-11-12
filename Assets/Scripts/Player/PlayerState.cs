using UnityEngine;

public enum EPlayerState
{

    None = 0,
    Idle = 1,
    Moving = 2,
    Hanging = 3,
    Vaulting = 4,
    WallRunning = 5,
    Sliding = 6,
    Crouching = 7,
    Climbing = 8,
    Jumping = 9,
    Falling = 10,
    Kicking = 11,
    Rolling = 12,
    Ziplining = 14,
    Dead = 13,

}
public class PlayerState : MonoBehaviour
{

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;

    [SerializeField] private EPlayerState _playerState = EPlayerState.None;

    public EPlayerState CurrentPlayerState
    {
        get
        {
            return _playerState;
        }
        set
        {
            if( _playerState != value )
            {
                _playerState = value;
                onPlayerStateChangedEvent?.RaiseEvent(_playerState);
            }
        }
    }
    private void OnEnable()
    {
        changePlayerStateEvent.OnEventRaised += OnChangePlayerState;
    }
    private void OnDisable()
    {
        changePlayerStateEvent.OnEventRaised -= OnChangePlayerState;
    }
    private void OnValidate()
    {
        CurrentPlayerState = _playerState;
    }

    private void OnChangePlayerState(EPlayerState state)
    {
        CurrentPlayerState = state;
    }
}
