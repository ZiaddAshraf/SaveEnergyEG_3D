using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SaveEnergyEG
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(1f)] private float moveSpeed = 4.5f;
        [SerializeField, Min(2f)] private float sprintSpeed = 7.0f;
        [SerializeField, Min(1f)] private float acceleration = 40f;
        [SerializeField, Min(1f)] private float braking = 55f;
        [SerializeField] private bool canMove = true;

        [Header("3D Visuals & Animation")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField, Min(1f)] private float walkCycleSpeed = 11f;
        [SerializeField] private float turnSpeed = 15f;

        private Rigidbody rb;
        private Vector2 moveInput;
        private bool isMoving;
        private bool isSprinting;
        private float stunTimer;
        private float sprintAudioCooldown;
        private float walkCycleTimer;
        private float visualSpeed;
        private Vector3 initialVisualPos;
        private Quaternion targetFacing = Quaternion.identity;
        private readonly List<EnergyAppliance> nearbyAppliances = new List<EnergyAppliance>();
        private EnergyAppliance currentTargetAppliance;
        private bool lastInputWasGamepad;
        private const float InteractionRange = 1.95f;

        private Vector2 simulatedInput;
        private bool hasSimulatedInput;
        private float stepTimer;
        private float interactPunchTimer;
        private Vector3 initialVisualScale = Vector3.one;
        private readonly Collider[] overlapBuffer = new Collider[16];

        public bool CanMove => canMove;
        public Vector2 MoveInput => moveInput;
        public bool IsMoving => isMoving;
        public bool IsSprinting => isSprinting;
        public bool IsStunned => stunTimer > 0f;
        public EnergyAppliance CurrentTargetAppliance => currentTargetAppliance;
        public bool LastInputWasGamepad => lastInputWasGamepad;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();

            if (visualTransform == null)
                visualTransform = transform.Find("Visual");

            if (visualTransform != null)
            {
                initialVisualPos = visualTransform.localPosition;
                initialVisualScale = visualTransform.localScale;
                targetFacing = visualTransform.localRotation;

                if (leftLeg == null) leftLeg = visualTransform.Find("LeftLeg");
                if (rightLeg == null) rightLeg = visualTransform.Find("RightLeg");
                if (leftArm == null) leftArm = visualTransform.Find("LeftArm");
                if (rightArm == null) rightArm = visualTransform.Find("RightArm");
            }
            else
            {
                initialVisualPos = Vector3.zero;
            }

            EnsureDropShadow();

            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void EnsureDropShadow()
        {
            if (transform.Find("PlayerShadow") != null) return;
            var shadowObj = new GameObject("PlayerShadow");
            shadowObj.transform.SetParent(transform, false);
            shadowObj.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            shadowObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowObj.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
            var sr = shadowObj.AddComponent<SpriteRenderer>();
            sr.sprite = RoomAtmosphere.GetShadowSprite();
        }

        private void Update()
        {
            PollInput();
            UpdateVisualAnimation();
            UpdateTargetAppliance();
            HandleInteractionInput();
        }

        private void FixedUpdate()
        {
            if (stunTimer > 0f)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            if (canMove)
            {
                float currentSpeed = isSprinting ? sprintSpeed : moveSpeed;
                Vector3 targetVelocity = new Vector3(moveInput.x, 0f, moveInput.y) * currentSpeed;
                float response = moveInput.sqrMagnitude > 0.01f ? acceleration : braking;
                Vector3 nextVel = Vector3.MoveTowards(rb.linearVelocity, targetVelocity, response * Time.fixedDeltaTime);
                nextVel.y = 0f;
                rb.linearVelocity = nextVel;
            }
            else
            {
                rb.linearVelocity = Vector3.zero;
            }
        }

        private void PollInput()
        {
            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;
                moveInput = Vector2.zero;
                isMoving = false;
                isSprinting = false;
                return;
            }

            if (!canMove)
            {
                moveInput = Vector2.zero;
                isMoving = false;
                isSprinting = false;
                return;
            }

            if (hasSimulatedInput)
            {
                moveInput = Vector2.ClampMagnitude(simulatedInput, 1f);
                isMoving = moveInput.sqrMagnitude > 0.01f;
                isSprinting = false;
                return;
            }

            Vector2 input = Vector2.zero;
            bool sprintKey = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) sprintKey = true;
            }

            if (input.sqrMagnitude > 0.01f)
                SetPromptDevice(false);

            var gamepad = Gamepad.current;
            if (gamepad != null && input.sqrMagnitude < 0.01f)
            {
                input = gamepad.leftStick.ReadValue();
                if (input.sqrMagnitude < 0.04f)
                    input = gamepad.dpad.ReadValue();
                if (input.sqrMagnitude > 0.04f)
                    SetPromptDevice(true);
                if (gamepad.buttonEast.isPressed || gamepad.rightTrigger.ReadValue() > 0.3f || gamepad.leftTrigger.ReadValue() > 0.3f)
                    sprintKey = true;
            }

            moveInput = Vector2.ClampMagnitude(input, 1f);
            isMoving = moveInput.sqrMagnitude > 0.01f;

            bool wasSprinting = isSprinting;
            isSprinting = sprintKey && isMoving;
            if (isSprinting && !wasSprinting && Time.time > sprintAudioCooldown)
            {
                sprintAudioCooldown = Time.time + 0.5f;
                GameAudio.PlaySprint();
            }
        }

        public void Stun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration);
            if (rb != null) rb.linearVelocity = Vector3.zero;
            isSprinting = false;
            GameAudio.PlayHazardBump();
            if (RoomAtmosphere.Current != null)
            {
                RoomAtmosphere.Current.ShakeCamera(0.25f, 0.18f);
                RoomAtmosphere.Current.SpawnBurst(transform.position + Vector3.up * 0.8f, false);
            }
        }

        public void SetSimulatedInput(Vector2 input)
        {
            simulatedInput = input;
            hasSimulatedInput = true;
        }

        public void ClearSimulatedInput()
        {
            hasSimulatedInput = false;
            simulatedInput = Vector2.zero;
        }

        private void UpdateVisualAnimation()
        {
            if (visualTransform == null) return;
            bool reducedMotion = Phase9SettingsUI.ReducedMotion;
            Vector3 horizVel = rb != null ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z) : Vector3.zero;
            float speedFraction = canMove && stunTimer <= 0f
                ? Mathf.Clamp01(horizVel.magnitude / (isSprinting ? sprintSpeed : moveSpeed)) : 0f;
            visualSpeed = Mathf.MoveTowards(visualSpeed, speedFraction, Time.deltaTime * 8f);
            bool walking = canMove && stunTimer <= 0f && isMoving && visualSpeed > 0.08f;

            if (isMoving && moveInput.sqrMagnitude > 0.01f)
            {
                Vector3 dir = new Vector3(moveInput.x, 0f, moveInput.y);
                targetFacing = Quaternion.LookRotation(dir, Vector3.up);
            }

            Quaternion baseRot = Quaternion.Slerp(visualTransform.localRotation, targetFacing, Time.deltaTime * turnSpeed);

            if (walking && !reducedMotion)
            {
                walkCycleTimer += Time.deltaTime * walkCycleSpeed * (isSprinting ? 1.45f : 1f);
                float swing = Mathf.Sin(walkCycleTimer) * (isSprinting ? 38f : 28f);
                float bob = Mathf.Abs(Mathf.Sin(walkCycleTimer)) * (isSprinting ? 0.08f : 0.045f);
                visualTransform.localPosition = initialVisualPos + new Vector3(0f, bob, 0f);
                ApplyLimbSwing(swing);
            }
            else
            {
                walkCycleTimer = 0f;
                float idleBreath = (!reducedMotion && canMove && stunTimer <= 0f) ? Mathf.Sin(Time.time * 2.6f) * 0.016f : 0f;
                visualTransform.localPosition = Vector3.Lerp(visualTransform.localPosition, initialVisualPos + new Vector3(0f, idleBreath, 0f), Time.deltaTime * 12f);
                ApplyLimbSwing(0f);
            }

            if (stunTimer > 0f && !reducedMotion)
            {
                visualTransform.localRotation = targetFacing * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 25f) * 10f);
            }
            else
            {
                float leanAngle = (walking && isSprinting && !reducedMotion) ? 10f : 0f;
                visualTransform.localRotation = baseRot * Quaternion.Euler(leanAngle, 0f, 0f);
            }

            if (walking)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = isSprinting ? 0.16f : 0.27f;
                    GameAudio.PlayStep();
                    if (RoomAtmosphere.Current != null)
                    {
                        if (isSprinting) RoomAtmosphere.Current.SpawnDashDust(transform.position, moveInput);
                        else RoomAtmosphere.Current.SpawnStepDust(transform.position);
                    }
                }
            }
            else stepTimer = 0.05f;

            float punchStretch = 0f;
            if (interactPunchTimer > 0f)
            {
                interactPunchTimer = Mathf.Max(0f, interactPunchTimer - Time.deltaTime);
                float t = interactPunchTimer / 0.16f;
                punchStretch = reducedMotion ? 0f : Mathf.Sin(t * Mathf.PI);
            }
            visualTransform.localScale = new Vector3(
                initialVisualScale.x * (1f + 0.12f * punchStretch),
                initialVisualScale.y * (1f - 0.14f * punchStretch),
                initialVisualScale.z * (1f + 0.12f * punchStretch));
        }

        private void ApplyLimbSwing(float angle)
        {
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(angle, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-angle * 0.8f, 0f, 0f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(angle * 0.8f, 0f, 0f);
        }

        public void RegisterNearbyAppliance(EnergyAppliance appliance)
        {
            if (appliance != null && !nearbyAppliances.Contains(appliance))
            {
                nearbyAppliances.Add(appliance);
            }
        }

        public void UnregisterNearbyAppliance(EnergyAppliance appliance)
        {
            if (appliance != null)
            {
                nearbyAppliances.Remove(appliance);
                if (currentTargetAppliance == appliance)
                {
                    appliance.SetPromptVisible(false);
                    currentTargetAppliance = null;
                }
            }
        }

        private void UpdateTargetAppliance()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, InteractionRange + 1.5f, overlapBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = overlapBuffer[i];
                if (hit == null) continue;
                var app = hit.GetComponentInParent<EnergyAppliance>();
                if (app != null && !nearbyAppliances.Contains(app) && HorizontalSqrDist(app.transform.position, transform.position) <= InteractionRange * InteractionRange)
                {
                    nearbyAppliances.Add(app);
                }
            }

            Vector3 playerPos = transform.position;
            nearbyAppliances.RemoveAll(a => a == null || !a.isActiveAndEnabled || HorizontalSqrDist(a.transform.position, playerPos) > InteractionRange * InteractionRange);

            if (nearbyAppliances.Count == 0 || !canMove)
            {
                if (currentTargetAppliance != null)
                {
                    currentTargetAppliance.SetPromptVisible(false);
                    currentTargetAppliance = null;
                }
                return;
            }

            EnergyAppliance closest = null;
            float closestDistSqr = float.MaxValue;

            foreach (var app in nearbyAppliances)
            {
                float distSqr = HorizontalSqrDist(app.transform.position, playerPos);
                if (distSqr < closestDistSqr)
                {
                    closestDistSqr = distSqr;
                    closest = app;
                }
            }

            if (closest != currentTargetAppliance)
            {
                if (currentTargetAppliance != null)
                    currentTargetAppliance.SetPromptVisible(false);

                currentTargetAppliance = closest;
                if (currentTargetAppliance != null)
                {
                    currentTargetAppliance.SetPromptDevice(lastInputWasGamepad);
                    currentTargetAppliance.SetPromptVisible(true);
                }
            }
        }

        private static float HorizontalSqrDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        private void SetPromptDevice(bool gamepad)
        {
            if (lastInputWasGamepad == gamepad) return;
            lastInputWasGamepad = gamepad;
            if (currentTargetAppliance != null)
                currentTargetAppliance.SetPromptDevice(gamepad);
        }

        private void HandleInteractionInput()
        {
            if (!canMove) return;

            var kb = Keyboard.current;
            var gamepad = Gamepad.current;
            bool keyboardPressed = kb != null && kb.eKey.wasPressedThisFrame;
            bool gamepadPressed = gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
            if (keyboardPressed) SetPromptDevice(false);
            else if (gamepadPressed) SetPromptDevice(true);
            bool interactPressed = keyboardPressed || gamepadPressed;

            if (interactPressed)
            {
                TryInteract();
            }
        }

        public void TryInteract()
        {
            if (currentTargetAppliance != null && canMove)
            {
                interactPunchTimer = 0.16f;
                currentTargetAppliance.Interact();
            }
        }

        public void SetCanMove(bool allow)
        {
            canMove = allow;
            if (!allow)
            {
                moveInput = Vector2.zero;
                isMoving = false;
                if (rb != null) rb.linearVelocity = Vector3.zero;
                if (currentTargetAppliance != null)
                {
                    currentTargetAppliance.SetPromptVisible(false);
                    currentTargetAppliance = null;
                }
            }
        }

        public void SetInputManual(Vector2 input)
        {
            moveInput = input.normalized;
            isMoving = moveInput.sqrMagnitude > 0.01f;
        }
    }
}
