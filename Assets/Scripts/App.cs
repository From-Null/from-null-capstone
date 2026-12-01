using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UIElements;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

[RequireComponent(typeof(UIDocument))]
public class App : MonoBehaviour
{
    // [SerializeField] makes a private field show up in the Inspector.
    [SerializeField] VisualTreeAsset homeScreen;
    [SerializeField] VisualTreeAsset cellLibrary;
    [SerializeField] VisualTreeAsset cellViewer;
    [SerializeField] VisualTreeAsset settingsScreen;
    [SerializeField] VisualTreeAsset tutorialScreen;
    [SerializeField] VisualTreeAsset compareCells;
    [SerializeField] VisualTreeAsset similaritiesScreen;
    [SerializeField] VisualTreeAsset differencesScreen;
    [SerializeField] SceneNavigation sceneNavigation;

    // Camera for the cell models
    [SerializeField] Camera cellCamera;
    [SerializeField] Transform modelRoot;

    //loaded on top of theme.uss when dark mode is activated
    [SerializeField] StyleSheet darkThemeSheet;

    //if it is required to click the apply button or not
    const bool RequireApply = true;

    // Radius of the sphere that models are scaled to fit in
    const float ModelRadius = 0.22f;

    // Zoom
    const float DefaultZoom = 1f;
    const float MinZoom = 0.25f;
    const float MaxZoom = 4f;
    const float PinchZoomSpeed = 0.003f;

    // Degrees rotated per pixel moved in the gesture
    const float DragRotationSpeed = 0.25f;

    VisualElement root;
    RenderTexture cellTexture;
    float currentZoom = DefaultZoom;
    bool isDarkMode = false;
    bool pendingDarkMode = false;

// Tutorial steps
int tutorialStep = 0;
string[] tutorialTitles = {
    "Welcome to AR Science",
    "Open AR Viewer",
    "Scan Your Surroundings",
    "Place Your Cell",
    "Interact with Your Cell",
    "Explore in AR"
};

    string[] tutorialInfo = {
    "Learn how to explore cells in augmented reality.",
    "Select AR Viewer from the main menu and allow camera access.",
    "Slowly move your phone to find a flat surface.",
    "Position the indicator and tap the screen to place the cell.",
    "Use two fingers to resize or rotate the cell model.",
    "Try it out!"
};

    // All available CellTypes
    List<CellType> cellTypes;

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
        // Enable simulating touch controls with mouse
        TouchSimulation.Enable();
 #endif
        root = GetComponent<UIDocument>().rootVisualElement;
        isDarkMode = PlayerPrefs.GetInt("darkMode", 0) == 1; //load saved theme, 0=light, 1=dark
        ShowHome();
    }

    void Update()
    {
        if (!cellCamera.enabled) return;

        var touches = Touch.activeTouches;
        if (touches.Count == 1) DragRotateGesture(touches[0].delta);
        else if (touches.Count == 2) PinchZoomGesture(touches[0], touches[1]);
    }

    // Moving one finger to rotate the model
    void DragRotateGesture(Vector2 delta)
    {
        var xform = cellCamera.transform;
        modelRoot.Rotate(xform.up, -1 * delta.x * DragRotationSpeed, Space.World);
        modelRoot.Rotate(xform.right, delta.y * DragRotationSpeed, Space.World);
    }

    // Two fingers pinched or spread to zoom in or out
    void PinchZoomGesture(Touch t0, Touch t1)
    {
        var prev = (t1.screenPosition - t1.delta) - (t0.screenPosition - t0.delta);
        var curr = t1.screenPosition - t0.screenPosition;

        SetZoom(currentZoom + (curr.magnitude - prev.magnitude) * PinchZoomSpeed);
    }

    // Reset to default zoom and positioning
    void ResetView()
    {
        SetZoom(DefaultZoom);
        modelRoot.localRotation = Quaternion.identity;
    }

    void Show(VisualTreeAsset screen)
    {
        HideModel();
        root.Clear();
        root.styleSheets.Clear();
        screen.CloneTree(root);
        //re apply dark mode so it stays
        ApplyTheme();
    }

    //applies theme
    void ApplyTheme(){
        if(isDarkMode)
            root.styleSheets.Add(darkThemeSheet);
    }

    //toggles between light and dark mode
    void ToggleDarkMode(){
        isDarkMode = !isDarkMode;
        if(isDarkMode)
            root.styleSheets.Add(darkThemeSheet);
        else
            root.styleSheets.Remove(darkThemeSheet);
    }

    //apply the changes in settings menu
    void ApplyChanges(){
        isDarkMode = pendingDarkMode; //theme is already showing from the preview
        PlayerPrefs.SetInt("darkMode", isDarkMode ? 1 : 0); //save so it stays between instances
        PlayerPrefs.Save();
    }

    //shows light or dark mode without saving it, leaving settings without applying goes back to isDarkMode
    void PreviewTheme(bool dark){
        root.styleSheets.Remove(darkThemeSheet); //remove first so it never gets added twice
        if(dark)
            root.styleSheets.Add(darkThemeSheet);
    }

    void ShowHome()
    {
        Show(homeScreen);

        root.Q<Button>("compare-cells").clicked += ShowCompareCells;
        root.Q<Button>("cell-library").clicked += () => ShowCellLibrary();
        root.Q<Button>("settings").clicked += () => ShowSettings();
        root.Q<Button>("tutorial").clicked += ShowTutorial;
        root.Q<Button>("ar-viewer").clicked += sceneNavigation.OpenARViewer;
    }

    void ShowCompareCells()
    {
        Show(compareCells);
        root.Q<Button>("similarities").clicked += ShowSimilarities;
        root.Q<Button>("differences").clicked += ShowDifferences;
        root.Q<Button>("home").clicked += ShowHome;
    }

    void ShowSimilarities()
    {
        Show(similaritiesScreen);
        root.Q<Button>("back").clicked += ShowCompareCells;
    }

    void ShowDifferences()
    {
        Show(differencesScreen);
        root.Q<Button>("back").clicked += ShowCompareCells;
    }

    void ShowTutorial()
    {
        tutorialStep = 0;
        Show(tutorialScreen);
        root.Q<Button>("next").clicked += () => {
        if (tutorialStep == tutorialTitles.Length - 1)
            sceneNavigation.OpenARViewer();
        else
            ChangeTutorialStep(1);
        };
        root.Q<Button>("back").clicked += () => ChangeTutorialStep(-1);
        root.Q<Button>("home").clicked += ShowHome;
        root.Q<Button>("start-ar").clicked += sceneNavigation.OpenARViewer;
        UpdateTutorial();
    }

    void ChangeTutorialStep(int change)
    {
        tutorialStep = Mathf.Clamp(tutorialStep + change, 0, tutorialTitles.Length - 1);
        UpdateTutorial();
    }

    void UpdateTutorial()
    {
        root.Q<Label>("step-title").text = tutorialTitles[tutorialStep];
        root.Q<Label>("step-info").text = tutorialInfo[tutorialStep];
        root.Q<Label>("step-count").text = "Step " + (tutorialStep + 1) + " of " + tutorialTitles.Length;
        root.Q<Button>("back").SetEnabled(tutorialStep > 0);
        root.Q<Button>("next").text = tutorialStep == tutorialTitles.Length - 1 ? "Start AR" : "Next";
        bool firstStep = tutorialStep == 0;
        bool lastStep = tutorialStep == tutorialTitles.Length - 1;
        root.Q<VisualElement>("tutorial-content")
            .EnableInClassList("tutorial-centered", firstStep || lastStep);
        root.Q<VisualElement>("tutorial-image").style.display =
            firstStep || lastStep ? DisplayStyle.None : DisplayStyle.Flex;
        root.Q<Button>("start-ar").style.display =
            lastStep ? DisplayStyle.Flex : DisplayStyle.None;
        root.Q<Button>("next").style.display =
            lastStep ? DisplayStyle.None : DisplayStyle.Flex;
    }

    void ShowCell(Cell cell)
    {
        Show(cellViewer);
        ARPlacementManager.cellType = cell.type;

        var kingdom = cell.type.species.kingdom;

        root.Q<Label>("species").text = cell.type.species.displayName;
        root.Q<Label>("cell-name").text = cell.type.displayName;
        root.Q<Label>("kingdom").text = "Kingdom " + kingdom.displayName;

        root.Q<Label>("info-title").text = kingdom.commonName;
        root.Q<Label>("info-text").text = kingdom.description;

        root.Q<Button>("ar-viewer").clicked += sceneNavigation.OpenARViewer;
        root.Q<Button>("reset").clicked += ResetView;
        root.Q<Button>("back").clicked += ShowHome;

        // connects the labels to the cell model and "Labels" button
        var model = ShowModel(cell.type.model, cell.type.modelRotation);
        if (model != null)
        {
            cell.type.FixTransparency(model);
            var cellLabels = model.AddComponent<CellLabels>();
            var organelles = new OrganelleLookup(cell.type);

            cellLabels.Initialize(cellCamera, root.Q<VisualElement>("cell-view"), root.Q<Button>("toggle-labels"), organelles);

            var cellInspect = model.AddComponent<CellInspect>();
            cellInspect.Initialize(cellCamera, root.Q<VisualElement>("cell-view"), root.Q<Label>("info-title"), root.Q<Label>("info-text"), organelles);
        }
    }

    void ShowCellLibrary()
    {
        if (cellTypes == null)
            cellTypes = CellType.getAll();

        Show(cellLibrary);
        root.Q<Button>("home").clicked += ShowHome;

        var listView = root.Q<MultiColumnListView>("cell-library-items");
        listView.itemsSource = cellTypes;
        var thumbnailColumn = listView.columns["thumbnail"];
        thumbnailColumn.makeHeader = () => new VisualElement();
        thumbnailColumn.makeCell = () =>
        {
            var image = new Image { scaleMode = ScaleMode.ScaleToFit };
            image.AddToClassList("thumbnail");
            OpenCellOnClick(image);
            return image;
        };
        thumbnailColumn.bindCell = (element, index) =>
        {
            element.userData = cellTypes[index];
            ((Image)element).image = cellTypes[index].thumbnail;
        };
        BindColumn(listView.columns["species"], "species", type => type.species.displayName);
        BindColumn(listView.columns["cell-name"], "cell-name", type => type.displayName);
        BindColumn(listView.columns["kingdom"], "kingdom", type => type.species.kingdom.displayName);

        void BindColumn(Column column, string className, System.Func<CellType, string> text)
        {
            column.makeHeader = () =>
            {
                var label = new Label(column.title);
                label.AddToClassList("cell-library-header");
                return label;
            };
            column.makeCell = () =>
            {
                var label = new Label();
                label.AddToClassList(className);
                OpenCellOnClick(label);
                return label;
            };
            column.bindCell = (element, index) =>
            {
                element.userData = cellTypes[index];
                ((Label)element).text = text(cellTypes[index]);
            };
        }

        // Show the cell type in the cell viewer
        void OpenCellOnClick(VisualElement element)
        {
            element.RegisterCallback<ClickEvent>(_ =>
                ShowCell(new Cell((CellType)element.userData)));
        }
    }

    void SetZoom(float zoom)
    {
        currentZoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
        modelRoot.localScale = Vector3.one * currentZoom;
    }

    GameObject ShowModel(GameObject model, Vector3 rotation)
    {
        if (model == null) return null;

        var instance = Instantiate(model, modelRoot);
        // Some models don't face the camera, so we rotate them
        // to an orientation that looks better.
        instance.transform.localRotation = Quaternion.Euler(rotation) * instance.transform.localRotation;
        FitModel(instance.transform);

        if (cellTexture == null)
        {
            cellTexture = new RenderTexture(1024, 1024, 24);
        }
        cellCamera.targetTexture = cellTexture;
        cellCamera.enabled = true;
        root.Q("cell-view").style.backgroundImage = Background.FromRenderTexture(cellTexture);

        ResetView();

        return instance;
    }

    // Scale the model to fit in a sphere
    void FitModel(Transform model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);

        // Fit the model's largest extent
        var e = bounds.extents;
        var scale = ModelRadius / Mathf.Max(e.x, e.y, e.z);
        model.localScale *= scale;
        var center = model.position + (bounds.center - model.position) * scale;
        model.position += modelRoot.position - center;
    }

    void HideModel()
    {
        cellCamera.enabled = false;
        foreach (Transform child in modelRoot)
        {
            Destroy(child.gameObject);
        }
    }

    void OnDestroy()
    {
        Destroy(cellTexture);
    }

    void ShowSettings()
    {
        Show(settingsScreen);
        
        pendingDarkMode = isDarkMode;

        //set label to theme it will switch to
        var themeToggle = root.Q<Button>("theme-toggle");
        themeToggle.text = pendingDarkMode ? "Light Mode" : "Dark Mode";

        //get rid of apply changes if RequireApply=false
        if(!RequireApply){
            root.Q<Button>("applyChanges").style.display = DisplayStyle.None;
        }

        root.Q<Button>("back").clicked += ShowHome;
        root.Q<Button>("applyChanges").clicked += ApplyChanges;
        root.Q<Button>("replayTutorial").clicked += ShowTutorial; //just goes to tutorial screen for now
        //recalibrate doesn't wait for apply changes
        root.Q<Button>("recalibrate").clicked += () =>{
            SceneNavigation.recalibrateOnOpen = true; //tells the AR viewer to reset tracking
            sceneNavigation.OpenARViewer();
        };
        root.Q<Button>("theme-toggle").clicked += () =>{
            pendingDarkMode = !pendingDarkMode;
            PreviewTheme(pendingDarkMode); //preview right away
            //only applies immedietly if requireApply=false
            if(!RequireApply){
                ApplyChanges();
            }
            //update label
            themeToggle.text = pendingDarkMode ? "Light Mode" : "Dark Mode";
        };
    }
}