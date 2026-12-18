using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRGrabInteractable), typeof(BoxCollider))]
public class SonicScrewdriverAssembly : MonoBehaviour
{
    [SerializeField] private XRGrabInteractable top;
    [SerializeField] private Vector3 assembledTopOffset = new Vector3(0f, 0.07771015f, 0f);
    [SerializeField, Min(0.001f)] private float snapDistance = 0.035f;
    [SerializeField, Range(0f, 90f)] private float alignmentTolerance = 45f;
    [Header("Snap preview")]
    [SerializeField] private Material previewMaterial;
    [SerializeField, Min(0.001f)] private float previewDistance = 0.15f;
    [Header("UV light")]
    [SerializeField, Tooltip("Local offset from the calculated screwdriver tip.")]
    private Vector3 uvLocalPositionOffset;
    [SerializeField, Tooltip("Euler angles in the screwdriver's local space, in degrees.")]
    private Vector3 uvLocalRotation = new Vector3(-90f, 0f, 0f);
    [SerializeField, Min(0.1f)] private float uvRange = 1.8f;
    [SerializeField, Range(1f, 90f)] private float uvSpotAngle = 36f;
    [SerializeField] private UnityEvent onAssembled = new UnityEvent();

    public bool IsAssembled { get; private set; }

    private XRGrabInteractable bottom;
    private BoxCollider bottomCollider;
    private Transform topModel;
    private Vector3 bottomJoin;
    private Vector3 topJoin;
    private Bounds assembledBounds;
    private GameObject topPreview;
    private Light uvLight;
    private Vector3 fittedTopPosition;
    private Quaternion fittedTopRotation;
    private bool snapPending;

    private bool IsUVActive
    {
        get
        {
            if (!isActiveAndEnabled || !IsAssembled)
                return false;

            foreach (var holder in bottom.interactorsSelecting)
            {
                if (holder is XRBaseInputInteractor inputInteractor &&
                    inputInteractor.activateInput.ReadIsPerformed())
                    return true;
            }

            return false;
        }
    }

    public bool Illuminates(Vector3 point, Vector3 surfaceNormal)
    {
        if (!IsUVActive)
            return false;

        Transform beam = uvLight.transform;
        Vector3 toPoint = point - beam.position;
        float distance = toPoint.magnitude;
        if (distance <= 0f || distance > uvLight.range || Vector3.Dot(surfaceNormal, toPoint) >= 0f)
            return false;

        float coneEdge = Mathf.Cos(uvLight.spotAngle * 0.5f * Mathf.Deg2Rad);
        return Vector3.Dot(beam.forward, toPoint / distance) >= coneEdge &&
            !Physics.Linecast(beam.position, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    private void Awake()
    {
        bottom = GetComponent<XRGrabInteractable>();
        bottomCollider = GetComponent<BoxCollider>();
        var bottomMesh = GetComponentInChildren<MeshFilter>(true);
        var topMesh = top != null ? top.GetComponentInChildren<MeshFilter>(true) : null;
        var topCollider = top != null ? top.GetComponent<BoxCollider>() : null;

        if (top == bottom || bottomMesh == null || bottomMesh.sharedMesh == null ||
            topMesh == null || topMesh.sharedMesh == null || topCollider == null)
        {
            Debug.LogError("The sonic screwdriver needs two separate grab objects with meshes and box colliders.", this);
            enabled = false;
            return;
        }

        topModel = topMesh.transform;
        fittedTopPosition = top.transform.InverseTransformPoint(topModel.position) + assembledTopOffset;
        fittedTopRotation = Quaternion.Inverse(top.transform.rotation) * topModel.rotation;
        Bounds bottomBounds = GetLocalMeshBounds(bottomMesh, transform);
        Bounds topBounds = GetLocalMeshBounds(topMesh, top.transform);
        FitCollider(bottomCollider, bottomBounds);
        FitCollider(topCollider, topBounds);

        // Both models share the full screwdriver's local Y axis.
        float seam = (bottomBounds.max.y + assembledTopOffset.y + topBounds.min.y) * 0.5f;
        bottomJoin = new Vector3(0f, seam, 0f);
        topJoin = bottomJoin - assembledTopOffset;

        assembledBounds = bottomBounds;
        assembledBounds.Encapsulate(topBounds.min + assembledTopOffset);
        assembledBounds.Encapsulate(topBounds.max + assembledTopOffset);
        CreateTopPreview(topMesh.sharedMesh);
    }

    private void CreateTopPreview(Mesh mesh)
    {
        if (previewMaterial == null)
            return;

        topPreview = new GameObject("Top Snap Preview");
        topPreview.SetActive(false);
        topPreview.layer = topModel.gameObject.layer;
        topPreview.transform.SetParent(transform, false);
        topPreview.transform.SetLocalPositionAndRotation(fittedTopPosition, fittedTopRotation);
        topPreview.transform.localScale = topModel.localScale;
        topPreview.AddComponent<MeshFilter>().sharedMesh = mesh;

        var renderer = topPreview.AddComponent<MeshRenderer>();
        var materials = new Material[mesh.subMeshCount];
        for (int i = 0; i < materials.Length; i++)
            materials[i] = previewMaterial;
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void SetPreviewVisible(bool visible)
    {
        if (topPreview != null && topPreview.activeSelf != visible)
            topPreview.SetActive(visible);
    }

    private void OnEnable()
    {
        if (top != null)
            top.selectExited.AddListener(OnTopReleased);
    }

    private void OnDisable()
    {
        if (top != null)
            top.selectExited.RemoveListener(OnTopReleased);

        snapPending = false;
        SetPreviewVisible(false);
        if (uvLight != null)
            uvLight.enabled = false;
    }

    private void OnTopReleased(SelectExitEventArgs args)
    {
        SetPreviewVisible(false);
        if (IsAssembled || args.isCanceled || args.interactorObject.isSelectActive ||
            top.isSelected || !bottom.isSelected)
            return;

        snapPending = JointDistanceSquared() <= snapDistance * snapDistance &&
            Vector3.Angle(transform.up, top.transform.up) <= alignmentTolerance;
    }

    private float JointDistanceSquared()
    {
        Vector3 gap = transform.TransformPoint(bottomJoin) - top.transform.TransformPoint(topJoin);
        return gap.sqrMagnitude;
    }

    private void LateUpdate()
    {
        // Apply the snap after XR finishes dispatching the release callbacks.
        if (snapPending)
        {
            snapPending = false;
            if (top != null && top.isActiveAndEnabled && !top.isSelected && bottom.isSelected)
                Assemble();
        }

        bool bothHeld = !IsAssembled && top != null && bottom.isSelected && top.isSelected;
        float showDistance = Mathf.Max(previewDistance, snapDistance);
        SetPreviewVisible(bothHeld && JointDistanceSquared() <= showDistance * showDistance);

        if (uvLight != null)
            uvLight.enabled = IsUVActive;
    }

    private void Assemble()
    {
        SetPreviewVisible(false);
        topModel.SetParent(transform, false);
        topModel.SetLocalPositionAndRotation(fittedTopPosition, fittedTopRotation);
        top.gameObject.SetActive(false);

        // Keep the bottom registered and held while it becomes the full tool.
        FitCollider(bottomCollider, assembledBounds);
        CreateUVLight();
        IsAssembled = true;
        onAssembled.Invoke();
    }

    private void CreateUVLight()
    {
        var emitter = new GameObject("UV Spotlight");
        emitter.transform.SetParent(transform, false);
        // The fitted mesh and grab collider share the tool's local Y axis.
        Vector3 tip = assembledBounds.center;
        tip.y = assembledBounds.max.y + 0.005f;
        emitter.transform.SetLocalPositionAndRotation(tip + uvLocalPositionOffset, Quaternion.Euler(uvLocalRotation));

        uvLight = emitter.AddComponent<Light>();
        uvLight.enabled = false;
        uvLight.type = LightType.Spot;
        uvLight.renderMode = LightRenderMode.ForcePixel;
        uvLight.color = new Color(0.55f, 0.2f, 1f);
        uvLight.intensity = 5f;
        uvLight.range = uvRange;
        uvLight.spotAngle = uvSpotAngle;
        uvLight.innerSpotAngle = uvSpotAngle * 0.65f;
    }

    private static void FitCollider(BoxCollider collider, Bounds bounds)
    {
        collider.center = bounds.center;
        collider.size = bounds.size;
    }

    private static Bounds GetLocalMeshBounds(MeshFilter mesh, Transform root)
    {
        Bounds meshBounds = mesh.sharedMesh.bounds;
        Matrix4x4 meshToRoot = root.worldToLocalMatrix * mesh.transform.localToWorldMatrix;
        var bounds = new Bounds(meshToRoot.MultiplyPoint3x4(meshBounds.min), Vector3.zero);

        for (int corner = 1; corner < 8; corner++)
        {
            var point = new Vector3(
                (corner & 1) == 0 ? meshBounds.min.x : meshBounds.max.x,
                (corner & 2) == 0 ? meshBounds.min.y : meshBounds.max.y,
                (corner & 4) == 0 ? meshBounds.min.z : meshBounds.max.z);
            bounds.Encapsulate(meshToRoot.MultiplyPoint3x4(point));
        }

        return bounds;
    }
}
