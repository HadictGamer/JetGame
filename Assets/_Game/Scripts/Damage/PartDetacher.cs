using System;
using UnityEngine;

namespace JetCombat.Damage
{
    /// <summary>
    /// Handles wing and tail detachment at 0% condition: hides intact meshes, shows a broken stub,
    /// and spawns a pooled Rigidbody piece inheriting the jet's velocity and tumbling.
    /// </summary>
    public class PartDetacher : MonoBehaviour
    {
        [Serializable]
        public class DetachablePartSlot
        {
            public JetPartType part;
            public GameObject[] intactObjects;
            public GameObject brokenStubObject;
            public GameObject detachedPiecePrefab;
            public Vector3 placeholderSize = new Vector3(3.2f, 0.22f, 1.6f);
            public Vector3 stubSize = new Vector3(0.65f, 0.25f, 1.2f);

            [HideInInspector] public bool detached;
            [HideInInspector] public GameObject pooledDetachedPiece;
            [HideInInspector] public Rigidbody pooledRb;
        }

        [SerializeField] private DamageReceiver damageReceiver;
        [SerializeField] private DamageVisuals damageVisuals;
        [SerializeField] private Rigidbody jetRigidbody;
        [SerializeField] private DetachablePartSlot[] slots = new DetachablePartSlot[]
        {
            new DetachablePartSlot
            {
                part = JetPartType.WingLeft,
                placeholderSize = new Vector3(3.4f, 0.22f, 1.8f),
                stubSize = new Vector3(0.65f, 0.24f, 1.2f)
            },
            new DetachablePartSlot
            {
                part = JetPartType.WingRight,
                placeholderSize = new Vector3(3.4f, 0.22f, 1.8f),
                stubSize = new Vector3(0.65f, 0.24f, 1.2f)
            },
            new DetachablePartSlot
            {
                part = JetPartType.Tail,
                placeholderSize = new Vector3(0.25f, 2.1f, 1.4f),
                stubSize = new Vector3(0.35f, 0.45f, 1.0f)
            }
        };

        private Material runtimeStubMat;

        private void Awake()
        {
            if (damageReceiver == null) damageReceiver = GetComponent<DamageReceiver>();
            if (jetRigidbody == null) jetRigidbody = GetComponent<Rigidbody>();

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            runtimeStubMat = new Material(lit) { name = "Runtime_DetachPlaceholder_URP", color = new Color(0.28f, 0.30f, 0.33f, 1f) };

            InitializeSlots();
        }

        private void OnEnable()
        {
            if (damageReceiver != null)
            {
                damageReceiver.OnPartDamaged += HandlePartDamaged;
                damageReceiver.OnPartsReset += HandlePartsReset;
            }
        }

        private void OnDisable()
        {
            if (damageReceiver != null)
            {
                damageReceiver.OnPartDamaged -= HandlePartDamaged;
                damageReceiver.OnPartsReset -= HandlePartsReset;
            }
        }

        private void InitializeSlots()
        {
            if (slots == null) return;

            for (int i = 0; i < slots.Length; i++)
            {
                DetachablePartSlot slot = slots[i];
                if (slot == null) continue;

                Transform anchor = damageReceiver != null ? damageReceiver.GetPartTransform(slot.part) : transform;
                Vector3 localCenter = damageReceiver != null
                    ? anchor.InverseTransformPoint(damageReceiver.GetPartWorldCenter(slot.part))
                    : Vector3.zero;

                if (slot.brokenStubObject == null)
                {
                    Debug.LogWarning($"[PartDetacher] {slot.part} brokenStubObject slot is null — creating URP placeholder stub.", this);
                    GameObject stub = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stub.name = $"Stub_{slot.part}";
                    stub.transform.SetParent(anchor, false);
                    stub.transform.localPosition = localCenter;
                    stub.transform.localScale = slot.stubSize;
                    Destroy(stub.GetComponent<Collider>());
                    MeshRenderer stubMr = stub.GetComponent<MeshRenderer>();
                    if (stubMr != null) stubMr.sharedMaterial = runtimeStubMat;
                    slot.brokenStubObject = stub;
                }
                slot.brokenStubObject.SetActive(false);

                GameObject piecePrefab = slot.detachedPiecePrefab != null
                    ? slot.detachedPiecePrefab
                    : (damageVisuals != null ? damageVisuals.fallbackDetachedPiecePrefab : null);

                GameObject piece;
                if (piecePrefab != null)
                {
                    piece = Instantiate(piecePrefab);
                    piece.name = $"Detached_{slot.part}";
                }
                else
                {
                    Debug.LogWarning($"[PartDetacher] {slot.part} detachedPiecePrefab slot is null — creating URP placeholder wing/tail Rigidbody cube.", this);
                    piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    piece.name = $"Detached_{slot.part}";
                    piece.transform.localScale = slot.placeholderSize;
                    MeshRenderer mr = piece.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = runtimeStubMat;
                }

                Rigidbody pieceRb = piece.GetComponent<Rigidbody>();
                if (pieceRb == null) pieceRb = piece.AddComponent<Rigidbody>();
                pieceRb.mass = 180f;
                pieceRb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                Collider pieceCol = piece.GetComponentInChildren<Collider>();
                if (pieceCol != null)
                {
                    Collider[] jetCols = GetComponentsInChildren<Collider>(true);
                    for (int c = 0; c < jetCols.Length; c++)
                    {
                        if (jetCols[c] != null && jetCols[c] != pieceCol)
                            Physics.IgnoreCollision(pieceCol, jetCols[c], true);
                    }
                }

                piece.SetActive(false);

                slot.pooledDetachedPiece = piece;
                slot.pooledRb = pieceRb;
                slot.detached = false;
            }
        }

        private void HandlePartDamaged(JetPartType part, float newCondition)
        {
            if (newCondition > 0.0001f || slots == null) return;

            for (int i = 0; i < slots.Length; i++)
            {
                DetachablePartSlot slot = slots[i];
                if (slot != null && slot.part == part && !slot.detached)
                {
                    DetachSlot(slot);
                }
            }
        }

        private void DetachSlot(DetachablePartSlot slot)
        {
            slot.detached = true;

            int hiddenCount = 0;
            if (slot.intactObjects != null)
            {
                for (int i = 0; i < slot.intactObjects.Length; i++)
                {
                    if (slot.intactObjects[i] != null)
                    {
                        slot.intactObjects[i].SetActive(false);
                        hiddenCount++;
                    }
                }
            }

            if (slot.brokenStubObject != null)
            {
                slot.brokenStubObject.SetActive(true);
            }

            Vector3 spawnPos = damageReceiver != null ? damageReceiver.GetPartWorldCenter(slot.part) : transform.position;
            if (slot.pooledDetachedPiece != null)
            {
                slot.pooledDetachedPiece.transform.SetPositionAndRotation(spawnPos, transform.rotation);
                slot.pooledDetachedPiece.SetActive(true);

                if (slot.pooledRb != null)
                {
                    Vector3 jetVel = jetRigidbody != null ? jetRigidbody.linearVelocity : Vector3.zero;
                    Vector3 outward = (spawnPos - transform.position);
                    outward = outward.sqrMagnitude > 0.01f ? outward.normalized * 4.5f : transform.up * 4.5f;
                    slot.pooledRb.linearVelocity = jetVel + outward + Vector3.up * 2.0f;
                    slot.pooledRb.angularVelocity = new Vector3(
                        UnityEngine.Random.Range(-4f, 4f),
                        UnityEngine.Random.Range(-3f, 3f),
                        UnityEngine.Random.Range(-6f, 6f));
                }
            }

            if (hiddenCount == 0 || slot.part == JetPartType.WingLeft || slot.part == JetPartType.WingRight)
            {
                Debug.Log($"[PartDetacher] Detached {slot.part} at {spawnPos} (hid {hiddenCount} child mesh(es); Jet_Hero main wing shares Fuselage mesh until polish-stage split).");
            }
            else
            {
                Debug.Log($"[PartDetacher] Detached {slot.part} at {spawnPos} (hid {hiddenCount} child mesh(es)).");
            }
        }

        private void HandlePartsReset()
        {
            if (slots == null) return;

            for (int i = 0; i < slots.Length; i++)
            {
                DetachablePartSlot slot = slots[i];
                if (slot == null) continue;

                slot.detached = false;
                if (slot.brokenStubObject != null) slot.brokenStubObject.SetActive(false);
                if (slot.pooledDetachedPiece != null) slot.pooledDetachedPiece.SetActive(false);

                if (slot.intactObjects != null)
                {
                    for (int j = 0; j < slot.intactObjects.Length; j++)
                    {
                        if (slot.intactObjects[j] != null) slot.intactObjects[j].SetActive(true);
                    }
                }
            }
        }
    }
}
