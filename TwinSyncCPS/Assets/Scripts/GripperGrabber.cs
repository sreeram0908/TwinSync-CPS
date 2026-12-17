using UnityEngine;

public class GripperGrabber : MonoBehaviour
{
    [Header("Grab Settings")]
    public float grabDistance = 0.5f;

    [Header("Holding Position")]
    public Vector3 holdPositionOffset = Vector3.zero;
    public Vector3 holdRotationOffset = Vector3.zero;

    private PickableObject heldObject;
    private Collider[] heldColliders;
    private Vector3 centerToPivotOffset;

    // =========================================================
    // FIND AND GRAB OBJECT
    // =========================================================

    public void TryGrab()
    {
        if (heldObject != null)
            return;

        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            grabDistance
        );

        foreach (Collider hit in hits)
        {
            PickableObject pickable = hit.GetComponentInParent<PickableObject>();

            if (pickable != null && !pickable.isHeld)
            {
                Grab(pickable);
                return;
            }
        }
    }

    // =========================================================
    // GRAB
    // =========================================================

    void Grab(PickableObject objectToGrab)
    {
        heldObject = objectToGrab;
        heldObject.isHeld = true;

        // 1. Calculate visual center offset so the object is held in the middle
        Transform objTransform = heldObject.transform;
        Renderer[] renderers = heldObject.GetComponentsInChildren<Renderer>();
        if (renderers != null && renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            // Vector from visual center back to the object's pivot point
            centerToPivotOffset = objTransform.position - b.center;
        }
        else
        {
            centerToPivotOffset = Vector3.zero;
        }

        // 2. Disable colliders while held to avoid wobbling/jitter
        heldColliders = heldObject.GetComponentsInChildren<Collider>();
        if (heldColliders != null)
        {
            for (int i = 0; i < heldColliders.Length; i++)
            {
                if (heldColliders[i] != null)
                    heldColliders[i].enabled = false;
            }
        }

        // 3. Stop physics
        Rigidbody rb = heldObject.GetComponent<Rigidbody>();
        if (rb == null)
            rb = heldObject.GetComponentInChildren<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        // 4. Snap immediately to initial held position (without parenting)
        UpdateHeldPosition();
    }

    // =========================================================
    // FOLLOW GRIPPER EVERY FRAME
    // =========================================================

    void LateUpdate()
    {
        if (heldObject != null)
        {
            UpdateHeldPosition();
        }
    }

    void UpdateHeldPosition()
    {
        Quaternion targetRotation = transform.rotation * Quaternion.Euler(holdRotationOffset);
        Vector3 targetCenter = transform.TransformPoint(holdPositionOffset);

        // Place object such that its visual center lands exactly at targetCenter
        heldObject.transform.rotation = targetRotation;
        heldObject.transform.position = targetCenter + (targetRotation * centerToPivotOffset);
    }

    // =========================================================
    // RELEASE
    // =========================================================

    public void Release()
    {
        if (heldObject == null)
            return;

        PickableObject releasedObject = heldObject;
        Collider[] collidersToRestore = heldColliders;

        releasedObject.isHeld = false;

        // Restore Rigidbody
        Rigidbody rb = releasedObject.GetComponent<Rigidbody>();
        if (rb == null)
            rb = releasedObject.GetComponentInChildren<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = false;
        }

        // Re-enable Colliders
        if (collidersToRestore != null)
        {
            for (int i = 0; i < collidersToRestore.Length; i++)
            {
                if (collidersToRestore[i] != null)
                    collidersToRestore[i].enabled = true;
            }
        }

        // Clear references
        heldObject = null;
        heldColliders = null;
    }

    // =========================================================
    // GIZMO
    // =========================================================

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, grabDistance);
    }
}