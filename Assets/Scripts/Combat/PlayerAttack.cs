using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour, IPlayerInput
{
    private InputAction kickInput;

    [field: SerializeField] public LayerMask KickableLayers { get; private set; }
    [field: SerializeField] public Transform KickPoint { get; private set; }
    [field: SerializeField] public float KickRadius { get; private set; } = 1f;
    [field: SerializeField] public float KickDistance { get; private set; } = 1f;
    [field: SerializeField] public float KickDamage { get; private set; } = 1f;

    public EPlayerState state = EPlayerState.None;

    public float kickDuration = 1f;

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;

    [Header("Listen Events")]
    [SerializeField] private FloatEventChannelSO setKickDurationEvent;
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private void OnEnable()
    {
        //setKickDurationEvent.OnEventRaised += SetKickDuration;
        onPlayerStateChangedEvent.OnEventRaised += UpdateState;
    }
    private void OnDisable()
    {
        //setKickDurationEvent.OnEventRaised -= SetKickDuration;
        onPlayerStateChangedEvent.OnEventRaised -= UpdateState;
    }
    public void Init(InputActionMap moveInputMap)
    {
        this.kickInput = moveInputMap.FindAction("kick");
    }
    private void UpdateState(EPlayerState state)
    {
        this.state = state;
    }
    private void SetKickDuration(float duration)
    {
        kickDuration = duration;
    }
    public void OnKick()
    {
        if(state == EPlayerState.Moving || state == EPlayerState.Idle)
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Kicking);
            if (Physics.SphereCast(KickPoint.position, KickRadius, transform.forward, out RaycastHit hit, KickDistance, KickableLayers))
            {
                if(hit.transform.TryGetComponent<IDamageable>(out IDamageable damageable))
                {
                    damageable.TakeDamage(KickDamage);
                    damageable.BreakSomething(transform.position);
                }
                else if(hit.transform.TryGetComponent<BreakableObjects>(out BreakableObjects breakable))
                {
                    breakable.BreakTheObject(transform.position);
                }
            }
            StartCoroutine(ResetKickState());
        }
    }
    public IEnumerator ResetKickState()
    {
        yield return new WaitForSeconds(kickDuration);
        if(state != EPlayerState.Dead)
            changePlayerStateEvent.RaiseEvent(EPlayerState.Idle);
    }
}
