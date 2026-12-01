using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ARViewerUI : MonoBehaviour
{
    [SerializeField] private SceneNavigation sceneNavigation;

    //found automatically if it isn't assigned in the inspector, doing this to be careful
    [SerializeField] private ARPlacementManager placementManager;

    private Label statusLabel; //text that guides the user

    private void OnEnable()
    {
        VisualElement root =
            GetComponent<UIDocument>().rootVisualElement;

        Button returnButton = root.Q<Button>("return-to-menu");

        returnButton.clicked += sceneNavigation.OpenMainMenu;

        statusLabel = root.Q<Label>("calibration-status");
        if(placementManager == null){
            placementManager = FindFirstObjectByType<ARPlacementManager>();
        }

        root.Q<Button>("remove-cell").clicked += placementManager.RemoveCell;
    }

    //tells the user what to do next
    private void Update(){
        if(statusLabel == null || placementManager == null)
            return;

        if(placementManager.CellPlaced){
            statusLabel.style.display = DisplayStyle.None; //cell is placed
        }
        else{
            statusLabel.style.display = DisplayStyle.Flex;
            if(placementManager.PlacementValid){
                statusLabel.text = "Surface found, tap to place the cell";
            }
            else{
                statusLabel.text = "Move your phone slowly to scan a flat surface";
            }
        }
    }

    private void OnDisable()
    {
        VisualElement root =
            GetComponent<UIDocument>().rootVisualElement;

        Button returnButton = root.Q<Button>("return-to-menu");

        returnButton.clicked -= sceneNavigation.OpenMainMenu;
        root.Q<Button>("remove-cell").clicked -= placementManager.RemoveCell;
    }
}