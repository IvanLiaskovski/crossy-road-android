using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class GridPlayerMovement : MonoBehaviour
{
    [SerializeField, Range(0.01f, 0.2f)]
    private float swipeThreshold = 0.05f;

    [SerializeField] private bool restrictToBoard;
    [SerializeField] private Vector2 boardMin;
    [SerializeField] private Vector2 boardMax;
    [SerializeField] private LayerMask treeObstacleLayers;

    [SerializeField, Min(0.01f)] private float jumpDuration = 0.18f;
    [SerializeField, Min(0f)] private float jumpHeight = 0.35f;

    private bool isJumping;
    private float jumpElapsed;
    private Vector3 jumpStart;
    private Vector3 jumpTarget;
    private float groundHeight;
    private bool pendingForwardPoint;

    public bool IsJumping => isJumping;
    public int Score { get; private set; }
    public bool IsRunOver { get; private set; }

    private void Awake()
    {
        groundHeight = transform.position.y;
    }

    public void SetRowBounds(int firstRow, int lastRow)
    {
        boardMin.y = firstRow;
        boardMax.y = lastRow;
    }

    public void EndRun()
    {
        IsRunOver = true;
        isJumping = false;
        pendingForwardPoint = false;
    }

    private void Update()
    {
        if (IsRunOver)
            return;

        if (pendingForwardPoint)
        {
            Score++;
            pendingForwardPoint = false;
        }

        if (isJumping)
        {
            UpdateJump();
            return;
        }

        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            TouchControl touch = touchscreen.primaryTouch;
            if (touch.press.wasReleasedThisFrame &&
                touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended)
            {
                Move(GetTouchDirection(touch));
                return;
            }
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            Move(Vector3.forward);
        else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            Move(Vector3.back);
        else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
            Move(Vector3.left);
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            Move(Vector3.right);
    }

    private void Move(Vector3 direction)
    {
        Vector3 target = transform.position;
        target.x = Mathf.Round(target.x);
        target.y = groundHeight;
        target += direction;
        if (restrictToBoard &&
            (target.x < boardMin.x || target.x > boardMax.x ||
             target.z < boardMin.y || target.z > boardMax.y))
            return;

        if (Physics.CheckSphere(target + Vector3.up * 0.3f, 0.2f,
            treeObstacleLayers, QueryTriggerInteraction.Ignore))
            return;

        jumpStart = transform.position;
        jumpTarget = target;
        jumpElapsed = 0f;
        isJumping = true;
    }

    private void UpdateJump()
    {
        jumpElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(jumpElapsed / Mathf.Max(jumpDuration, 0.01f));
        if (progress >= 1f)
        {
            transform.position = jumpTarget;
            isJumping = false;
            pendingForwardPoint = jumpTarget.z > jumpStart.z;
            return;
        }

        Vector3 position = Vector3.Lerp(jumpStart, jumpTarget, progress);
        position.y += Mathf.Sin(progress * Mathf.PI) * jumpHeight;
        transform.position = position;
    }

    private Vector3 GetTouchDirection(TouchControl touch)
    {
        Vector2 displacement = touch.position.ReadValue() - touch.startPosition.ReadValue();
        float thresholdPixels = swipeThreshold * Mathf.Min(Screen.width, Screen.height);
        if (displacement.sqrMagnitude < thresholdPixels * thresholdPixels)
            return Vector3.forward;

        if (Mathf.Abs(displacement.x) > Mathf.Abs(displacement.y))
            return displacement.x > 0 ? Vector3.right : Vector3.left;

        return displacement.y > 0 ? Vector3.forward : Vector3.back;
    }
}
