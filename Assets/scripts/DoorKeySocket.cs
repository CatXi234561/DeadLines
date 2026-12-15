using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class DoorKeySocket : XRSocketInteractor
{
    [SerializeField] private XRGrabInteractable key;
    [SerializeField, Min(0.01f)] private float captureDistance = 0.055f;

    public bool HasInsertedKey => key != null && IsSelecting(key);

    protected override void Awake()
    {
        base.Awake();

        if (key == null || key.attachTransform != null)
            return;

        var mesh = key.GetComponentInChildren<MeshFilter>(true);
        var box = key.GetComponent<BoxCollider>();
        if (mesh == null || mesh.sharedMesh == null || box == null)
            return;

        // The imported key mesh has its blade tip at its local minimum Z.
        var bounds = mesh.sharedMesh.bounds;
        var keyRoot = key.transform;
        var model = mesh.transform;
        var visualRoot = model;
        while (visualRoot.parent != keyRoot && visualRoot.parent != null)
            visualRoot = visualRoot.parent;

        if (visualRoot.parent != keyRoot)
            return;

        visualRoot.position += keyRoot.position - model.TransformPoint(bounds.center);
        var tipPosition = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z);
        var tip = new GameObject("Key Blade Tip").transform;
        tip.SetParent(keyRoot);
        tip.SetPositionAndRotation(model.TransformPoint(tipPosition),
            Quaternion.LookRotation(model.forward, model.right));
        key.attachTransform = tip;

        // Fit the grab collider to the imported mesh after centering it.
        var collisionBounds = new Bounds(Vector3.zero, Vector3.zero);
        for (int corner = 0; corner < 8; corner++)
        {
            var point = new Vector3(
                (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
            collisionBounds.Encapsulate(keyRoot.InverseTransformPoint(model.TransformPoint(point)));
        }
        box.center = collisionBounds.center;
        box.size = collisionBounds.size;
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);

        // XR Grab Interactable has already done its grab-time unparenting.
        if (key != null && ReferenceEquals(args.interactableObject, key) && HasInsertedKey)
            key.transform.SetParent(transform, true);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);

        // Ignore teardown when the entire door and its seated key are disabled.
        if (key != null && ReferenceEquals(args.interactableObject, key) &&
            key.gameObject.activeInHierarchy && key.transform.parent == transform)
            key.transform.SetParent(null, true);
    }

    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return ReferenceEquals(interactable, key) && base.CanHover(interactable);
    }

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        if (!ReferenceEquals(interactable, key) || !base.CanSelect(interactable))
            return false;

        if (HasInsertedKey)
            return true;

        var tip = key.GetAttachTransform(this);
        return (tip.position - GetAttachTransform(key).position).sqrMagnitude <=
            captureDistance * captureDistance;
    }
}
