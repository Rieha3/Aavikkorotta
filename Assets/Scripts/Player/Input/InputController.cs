using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class InputController : MonoBehaviour, PlayerInput_Actions.IPlayerActions
{
    private PlayerInput_Actions inputs;
    private PlayerController playerController;
    private PlayerLook playerLook;
    private Slide slide;
    private Climb climb;
    private ClimbV2 climbV2;
    private WallRun wallRun;
    private ParkourScanner scanner;
    private PlayerAttack attack;
    private bool isDead; // set from player state, so ToggleInputs knows not to re-enable input

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;

    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private BoolEventChannelSO gamePausedEvent;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += UpdateControls;
        gamePausedEvent.OnEventRaised += ToggleInputs;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= UpdateControls;
        gamePausedEvent.OnEventRaised -= ToggleInputs;
    }
    private void Awake()
    {
        inputs = new PlayerInput_Actions();

        // Can cause bad null reference errors, if can't find components
        playerController = GetComponent<PlayerController>();
        playerLook = GetComponentInChildren<PlayerLook>();
        slide = GetComponent<Slide>();
        climb = GetComponent<Climb>();
        climbV2 = GetComponent<ClimbV2>();
        wallRun = GetComponent<WallRun>();
        scanner = GetComponent<ParkourScanner>();
        attack = GetComponent<PlayerAttack>();

        InjectInputDependencies();

        inputs.Player.Enable();
    }

    private void UpdateControls(EPlayerState playerState)
    {
        Debug.Log("Player Controller: playerStateChangedEvent to: " + playerState);
        isDead = playerState == EPlayerState.Dead;

        // Dead turns off the WHOLE Player map (look, crouch...). Coming back from Dead needs it all on again.
        if (playerState != EPlayerState.Dead && !inputs.Player.enabled && !PauseMenu.IsPaused)
            inputs.Player.Enable();
        if (playerState == EPlayerState.Moving || playerState == EPlayerState.Idle)
        {
            inputs.Player.Move.Enable();
            inputs.Player.Jump.Enable();
            inputs.Player.Kick.Enable();

            playerController.stopGravity = false;
            playerController.blockMoveRight = false;
            playerController.blockMoveLeft = false;
        }
        else
        {
            inputs.Player.Kick.Disable();
        }

        if (playerState == EPlayerState.Hanging)
        {
            //inputs.Player.Move.Disable();

            //playerController.stopGravity = true;
        }
        else if (playerState == EPlayerState.Sliding)
        {
            inputs.Player.Move.Disable();
            inputs.Player.Jump.Disable();
        }
        else if (playerState == EPlayerState.Crouching)
        {
            inputs.Player.Move.Enable();
            inputs.Player.Jump.Disable();
        }
        else if (playerState == EPlayerState.Rolling)
        {
            inputs.Player.Move.Disable();
            inputs.Player.Jump.Disable();
        }
        else if (playerState == EPlayerState.Dead)
        {
            inputs.Player.Disable();
        }
    }

    private void ToggleInputs(bool isPaused)
    {
        if (isPaused)
        {
            inputs.Player.Disable();
        }
        else if (!isPaused && !isDead) // unpausing while dead must not wake the ragdoll's controls
        {
            inputs.Player.Enable();
        }
    }
    private void InjectInputDependencies()
    {
        IEnumerable<IPlayerInput> inputDependants = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<IPlayerInput>();

        foreach (var item in inputDependants)
        {
            item.Init(inputs.Player);
        }
    }

    public void OnMove(InputAction.CallbackContext context)
    {

        if (context.started)
        {
            playerController.StartMove();
        }
        else if (context.canceled)
        {
            playerController.StopMove();
        }

        //climbV2.OnMove(context);
        //climb.OnMove(context);
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnKick(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            attack.OnKick();
        }
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnCrouch(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            slide.HandleCrouchInput();
        }
        else if (context.canceled)
        {
            slide.ResetLandingRoll();
        }
        //climb.OnCrouch(context);
        climbV2.OnCrouch(context);
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if(context.started)
        {
            wallRun.OnJump(context);

            climbV2.OnJump(context);
            //climb.OnJump(context);
            playerController.OnJump(context);
        }
    }

    public void OnPrevious(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnNext(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }
}
