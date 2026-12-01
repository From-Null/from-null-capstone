using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

using System.Collections.Generic;

public class ARPlacementManager : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private GameObject placementIndicator;

    [Header("Cell Model")]
    [SerializeField] private GameObject cellPrefab;

    // Stores the results of our AR plane raycast.
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    // The current position and rotation for placement.
    private Pose placementPose;
    private bool placementPoseIsValid = false;

    // Keeps track of the cell after it has been placed.
    private GameObject placedCell;

    //used to reset tracking when recalibrating
    [SerializeField] private ARSession arSession;

    // The last cell type viewed.
    public static CellType cellType;

    private void OnEnable()
    {
        // Enable support for the New Input System's touch API.
        EnhancedTouchSupport.Enable();
    }

    private void Start(){
        if(arSession == null){
            arSession = FindFirstObjectByType<ARSession>(); //finds the one in the scene
        }
        
        if(SceneNavigation.recalibrateOnOpen){
            SceneNavigation.recalibrateOnOpen = false; //only recalibrate once
            Recalibrate();
        }
    }

    //read by ARViewerUI to know what to tell the user
    public bool PlacementValid => placementPoseIsValid;
    public bool CellPlaced => placedCell != null;

    //recalibrates AR, destroys cell and does scanning
    public void Recalibrate(){
        if(placedCell != null){
            Destroy(placedCell);
            placedCell = null;
        }

        //forget the old plane
        hits.Clear();
        placementPoseIsValid = false;

        if(arSession != null){
            arSession.Reset();
        }
    }

    private void Update()
    {
        UpdatePlacementPose();
        UpdatePlacementIndicator();
        PlaceCell();
        UpdatePlaneVisibility();
    }

    public void RemoveCell()
    {
        if (placedCell != null)
            Destroy(placedCell);
        placedCell = null;
    }

    // Only show detected AR planes when there is no
    // cell placed.
    private void UpdatePlaneVisibility()
    {
        foreach (ARPlane plane in planeManager.trackables)
        {
            plane.gameObject.SetActive(placedCell == null);
        }
    }

    private void UpdatePlacementPose()
    {
        // Cast a ray from the center of the screen.
        Vector2 screenCenter = new Vector2(
            Screen.width / 2f,
            Screen.height / 2f
        );

        placementPoseIsValid = raycastManager.Raycast(
            screenCenter,
            hits,
            TrackableType.PlaneWithinPolygon
        );

        if (placementPoseIsValid)
        {
            placementPose = hits[0].pose;
        }
    }

    private void UpdatePlacementIndicator()
    {
        if (placementIndicator == null)
            return;

        // Show the indicator only when a plane is detected.
        placementIndicator.SetActive(placementPoseIsValid);

        if (placementPoseIsValid)
        {
            placementIndicator.transform.SetPositionAndRotation(
                placementPose.position,
                placementPose.rotation
            );
        }
    }

    // If we have visited a cell and it has a model,
    // then replace the AR model with that one.
    private void ReplaceModel()
    {
        if (cellType == null || cellType.model == null || placedCell.transform.childCount == 0)
            return;

        Transform oldModel = placedCell.transform.GetChild(0);
        float size = MaxExtent(oldModel);
        oldModel.SetParent(null);
        Destroy(oldModel.gameObject);

        Transform newModel = Instantiate(cellType.model, placedCell.transform).transform;
        newModel.localRotation = Quaternion.Euler(cellType.modelRotation) * newModel.localRotation;
        cellType.FixTransparency(newModel.gameObject);
        float newSize = MaxExtent(newModel);
        if (size > 0 && newSize > 0)
            newModel.localScale *= size / newSize;
    }

    // Get the size of the model at its widest point
    // Returns half of the widest dimension
    private static float MaxExtent(Transform model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return 0;

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);

        Vector3 e = bounds.extents;
        return Mathf.Max(e.x, e.y, e.z);
    }

    private void AlignCellWithReticle()
    {
        // Find the model inside the placement wrapper.
        if (placedCell.transform.childCount == 0)
        {
            Debug.LogWarning("Cell prefab has no child model!");
            return;
        }

        Transform cellModel = placedCell.transform.GetChild(0);

        // Find all visible mesh renderers in the model.
        Renderer[] renderers =
            cellModel.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning("No renderers found in cell model!");
            return;
        }

        // Calculate the combined bounds of the entire cell.
        Bounds cellBounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            cellBounds.Encapsulate(renderer.bounds);
        }

        // Calculate how far the model is from the placement root.
        Vector3 offset = placedCell.transform.position - cellBounds.center;

        // Keep the model centered horizontally.
        // Move its bottom down/up to meet the detected plane.
        offset.y = placedCell.transform.position.y - cellBounds.min.y;

        // Apply the correction to the child, not the placement root.
        cellModel.position += offset;

        Debug.Log("Cell automatically aligned with placement reticle.");
    }

    private void PlaceCell()
    {
        if (cellPrefab == null || !placementPoseIsValid)
            return;

        bool placementConfirmed = false;

        // Mouse input for testing in the Unity Editor.
#if UNITY_EDITOR
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            placementConfirmed = true;
        }
#endif

        // Touch input for mobile devices.
        if (Touch.activeTouches.Count > 0)
        {
            Touch touch = Touch.activeTouches[0];

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                placementConfirmed = true;
            }
        }

        if (!placementConfirmed)
            return;

        // Place the cell for the first time.
        if (placedCell == null)
        {
            placedCell = Instantiate(
                cellPrefab,
                placementPose.position,
                placementPose.rotation
            );
            ReplaceModel();
            AlignCellWithReticle();
        }
        // Move the existing cell to the new position.
        else
        {
            placedCell.transform.SetPositionAndRotation(
                placementPose.position,
                placementPose.rotation
            );
        }
    }
}