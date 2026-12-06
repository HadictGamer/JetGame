using System;
using UnityEngine;

namespace JetCombat.Flight
{
    public enum ChuteStage
    {
        None = 0,
        Pilot = 1,
        Main = 2
    }

    [Serializable]
    public class ChuteStageSlot
    {
        public Transform visual;
        public Animator animator;
        [Min(1f)] public float openAnimSpeed = 7f;

        private static readonly int DeployHash = Animator.StringToHash("Deploy");
        private static readonly int ReleaseHash = Animator.StringToHash("Release");

        private Vector3 fullScale = Vector3.one;
        private float openProgress;
        private bool active;

        public void Initialize()
        {
            if (visual != null)
            {
                fullScale = visual.localScale;
                visual.localScale = Vector3.zero;
                visual.gameObject.SetActive(false);
            }
            active = false;
            openProgress = 0f;
        }

        public void Deploy()
        {
            if (active) return;
            active = true;
            if (visual != null) visual.gameObject.SetActive(true);
            if (animator != null) animator.SetTrigger(DeployHash);
        }

        public void Release()
        {
            if (!active) return;
            active = false;
            if (animator != null) animator.SetTrigger(ReleaseHash);
        }

        public void UpdateVisual(float dt)
        {
            if (visual == null) return;

            float target = active ? 1f : 0f;
            if (Mathf.Approximately(openProgress, target))
            {
                if (!active && visual.gameObject.activeSelf)
                {
                    visual.gameObject.SetActive(false);
                }
                return;
            }

            openProgress = Mathf.MoveTowards(openProgress, target, dt * openAnimSpeed);
            visual.localScale = fullScale * openProgress;
            if (!active && openProgress <= 0.01f)
            {
                visual.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Two-stage drag chute controller (Pilot Chute -> Main Chute) with Animator-ready slots and zero per-frame allocations.
    /// </summary>
    public class DragChuteController : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private Rigidbody aircraftRigidbody;

        [Header("Chute Slots")]
        [SerializeField] private ChuteStageSlot pilotChute = new ChuteStageSlot();
        [SerializeField] private ChuteStageSlot mainChute = new ChuteStageSlot();

        private ChuteStage currentStage = ChuteStage.None;
        private float pullDelayTimer;
        private float mainRampProgress;

        public ChuteStage CurrentStage => currentStage;
        public bool IsAnyDeployed => currentStage != ChuteStage.None;

        private void Awake()
        {
            if (flightController == null) flightController = GetComponentInParent<FlightController>();
            if (aircraftRigidbody == null) aircraftRigidbody = GetComponentInParent<Rigidbody>();

            pilotChute.Initialize();
            mainChute.Initialize();
        }

        public void ToggleChute()
        {
            if (currentStage != ChuteStage.None)
            {
                Jettison();
                return;
            }

            if (flightController == null || flightController.Data == null) return;

            JetData data = flightController.Data;
            if (flightController.IsGrounded && flightController.Speed <= data.dragChuteMaxSpeed)
            {
                DeployMainDirectly();
            }
            else
            {
                DeployPilot();
            }
        }

        private void DeployPilot()
        {
            currentStage = ChuteStage.Pilot;
            pullDelayTimer = 0f;
            mainRampProgress = 0f;
            pilotChute.Deploy();
            mainChute.Release();
        }

        private void DeployMainDirectly()
        {
            currentStage = ChuteStage.Main;
            mainRampProgress = 0f;
            pilotChute.Release();
            mainChute.Deploy();
        }

        public void Jettison()
        {
            currentStage = ChuteStage.None;
            pullDelayTimer = 0f;
            mainRampProgress = 0f;
            pilotChute.Release();
            mainChute.Release();
        }

        private void FixedUpdate()
        {
            if (currentStage == ChuteStage.None || flightController == null || flightController.Data == null || aircraftRigidbody == null)
            {
                return;
            }

            JetData data = flightController.Data;
            float dt = Time.fixedDeltaTime;
            float speed = flightController.Speed;

            if (speed < data.dragChuteAutoDetachSpeed)
            {
                Jettison();
                return;
            }

            if (currentStage == ChuteStage.Pilot)
            {
                if (flightController.IsGrounded && speed <= data.dragChuteMaxSpeed)
                {
                    pullDelayTimer += dt;
                    if (pullDelayTimer >= data.mainChutePullDelay)
                    {
                        DeployMainDirectly();
                    }
                }
                else
                {
                    pullDelayTimer = 0f;
                }
            }
            else if (currentStage == ChuteStage.Main)
            {
                float rampRate = data.mainChuteRampTime > 0.01f ? dt / data.mainChuteRampTime : 1f;
                mainRampProgress = Mathf.MoveTowards(mainRampProgress, 1f, rampRate);
            }

            ApplyChuteDrag(data, speed);
        }

        private void ApplyChuteDrag(JetData data, float speed)
        {
            if (speed < 0.5f) return;

            Vector3 velocity = aircraftRigidbody.linearVelocity;
            float densityRatio = Mathf.Exp(-Mathf.Max(0f, flightController.Altitude) / 8500f);
            float dynamicPressure = 0.5f * (data.airDensity * densityRatio) * speed * speed;

            float dragForce = 0f;
            if (currentStage == ChuteStage.Pilot)
            {
                dragForce = dynamicPressure * data.pilotChuteDragArea * data.pilotChuteDragCoefficient;
            }
            else if (currentStage == ChuteStage.Main)
            {
                dragForce = dynamicPressure * data.mainChuteDragArea * data.mainChuteDragCoefficient * mainRampProgress;
            }

            if (dragForce > 0f)
            {
                aircraftRigidbody.AddForce(-velocity.normalized * dragForce, ForceMode.Force);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            pilotChute.UpdateVisual(dt);
            mainChute.UpdateVisual(dt);
        }
    }
}
