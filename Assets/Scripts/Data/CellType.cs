using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "AR Science/Cell Type")]
public class CellType : ScriptableObject
{
    [Tooltip("E.g., \"Waterweed leaf cell\" or \"Human cheek cell\"")]
    public string displayName;
    [Tooltip("Extended description")]
    [TextArea] public string description;
    [Tooltip("Whether the cell has a nucleus or not")]
    public bool hasNucleus;
    [Tooltip("The species the cell belongs to")]
    public Species species;
    public Guid cellTypeId;

    [Tooltip("The cell's 3D model")]
    public GameObject model;

    [Tooltip("Rotation applied to the model when loaded in the viewer")]
    public Vector3 modelRotation;

    [Tooltip("Thumbnail image to show in the cell library")]
    public Texture2D thumbnail;

    [Serializable]
    public struct ModelOrganellePart
    {
        [Tooltip("Name of the object in the cell's 3D model")]
        public string objectName;
        public Organelle organelle;
    }

    [Tooltip("Mapping of model objects to organelles")]
    public List<ModelOrganellePart> parts;

    [Tooltip("Model objects that should be rendered as transparent in the order to draw them.")]
    public List<string> transparentObjects;
    
    // Model parts can flicker in and out when rotating because of how
    // Unity draws transparent objects. We fix this by drawing all solid objects first,
    // and then drawing the transparent objects in a specific order.
    // There is some trial-and-error in determining the order that avoids flicker.
    public void FixTransparency(GameObject instance)
    {
        if (transparentObjects == null || transparentObjects.Count == 0)
            return;

        var transparent = new HashSet<Renderer>();
        foreach (var t in instance.GetComponentsInChildren<Transform>())
        {
            int order = transparentObjects.IndexOf(t.name);
            if (order < 0)
                continue;
            foreach (var renderer in t.GetComponentsInChildren<Renderer>())
            {
                transparent.Add(renderer);
                foreach (var material in renderer.materials)
                    material.renderQueue = (int)RenderQueue.Transparent + order;
            }
        }

        foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
        {
            if (transparent.Contains(renderer))
                continue;
            foreach (var material in renderer.materials)
            {
                if (material.renderQueue < (int)RenderQueue.Transparent)
                    continue;
                material.SetFloat("_ZWrite", 1);
                material.renderQueue = (int)RenderQueue.Transparent - 1;
            }
        }
    }

    // Get all cell types
    public static List<CellType> getAll()
    {
        return new List<CellType>(Resources.LoadAll<CellType>("CellTypes"));
    }
}
