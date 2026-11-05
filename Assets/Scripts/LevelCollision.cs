using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Makes an imported level model solid. Drop this on the model's root GameObject (the
// `level1final` object in Level1.unity) and every mesh underneath it gets a MeshCollider,
// so discs actually land on the terrain instead of falling through it.
//
// Why a script instead of adding the collider by hand: an FBX root usually holds several
// child meshes (fairway, hills, trees, ...), and a MeshCollider only covers the one mesh
// on its own GameObject. Level1.unity currently has exactly one MeshCollider added to the
// level root, so any child mesh in the model is still not solid. This walks the whole
// hierarchy, which also means re-exporting the level with more pieces in it needs no
// extra setup.
//
// The alternative with no script at all is the FBX importer's own "Generate Colliders"
// checkbox (Assets/Assets/level1final.fbx -> Model tab). That bakes colliders at import
// time for every mesh, which is cheaper at load, but it's all-or-nothing and gives no
// control over convexity or the surface material - hence this.
[DisallowMultipleComponent]
public class LevelCollision : MonoBehaviour
{
    [Header("Generation")]
    [Tooltip("Build the colliders when the scene loads. Leave this on for play mode. " +
             "You can also bake them permanently from the component's context menu " +
             "(the three dots) -> Build Colliders Now, which avoids the load-time cost " +
             "and the readable-mesh requirement described in the error below.")]
    public bool buildOnAwake = true;

    [Tooltip("Convex colliders are cheap but approximate the mesh with a 255-face hull, " +
             "which is wrong for terrain (hills turn into a dome and dips fill in). " +
             "Leave this off for level geometry; it only matters for small props.")]
    public bool convex = false;

    [Tooltip("Skip meshes whose GameObject already has a Collider, so a hand-placed " +
             "collider (or a simplified collision mesh sitting next to the visual one) " +
             "is never duplicated.")]
    public bool skipObjectsThatAlreadyHaveColliders = true;

    [Header("Surface response")]
    [Tooltip("Optional PhysicsMaterial asset applied to every generated collider. Left " +
             "empty, one is created at runtime from the two values below. (An editor bake " +
             "can only use an asset - a runtime-created material cannot be saved into the " +
             "scene - so assign one here if you bake and still want custom friction.)")]
    public PhysicsMaterial surfaceMaterial;

    [Tooltip("How much the disc slides after it lands. Grass is grippy; 0 makes the disc " +
             "skid forever, 1 stops it almost on contact.")]
    [Range(0f, 1f)] public float friction = 0.6f;

    [Tooltip("How much the disc bounces off the ground. Discs barely bounce on grass, so " +
             "keep this low - high values make a landed disc jitter instead of settling, " +
             "and Throw.cs only ends the throw once the disc's velocity drops below 0.1.")]
    [Range(0f, 1f)] public float bounciness = 0.05f;

    [Header("Layer")]
    [Tooltip("Optional layer to move every collider onto (it must already exist in " +
             "Project Settings -> Tags and Layers). Useful if you later want the in-flight " +
             "sweep in DiscFlightPlayer to hit only the level. Empty = leave layers alone.")]
    public string layerName = "";

    [Header("Diagnostics")]
    [Tooltip("Print each collision shape's world bounds on build, to check the collider " +
             "actually spans the course the disc is thrown over. Untick once it all works.")]
    public bool logBounds = true;

    private void Awake()
    {
        if (buildOnAwake)
        {
            BuildColliders();
        }
    }

    [ContextMenu("Build Colliders Now")]
    public void BuildColliders()
    {
        PhysicsMaterial material = ResolveMaterial();
        int layer = string.IsNullOrEmpty(layerName) ? -1 : LayerMask.NameToLayer(layerName);
        if (!string.IsNullOrEmpty(layerName) && layer < 0)
        {
            Debug.LogWarning("LevelCollision on " + name + ": no layer named '" + layerName +
                             "' exists, so layers were left as they are. Add it in " +
                             "Project Settings -> Tags and Layers first.", this);
        }

        int added = 0;
        int skipped = 0;

        // GetComponentsInChildren rather than a manual recursion: it already includes this
        // GameObject and reaches inactive children, which matters because imported models
        // often ship pieces disabled.
        foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null) continue;

            if (layer >= 0) filter.gameObject.layer = layer;

            if (skipObjectsThatAlreadyHaveColliders && filter.GetComponent<Collider>() != null)
            {
                MeshCollider existing = filter.GetComponent<MeshCollider>();
                if (existing != null)
                {
                    // Still (re)apply the surface material, so a hand-placed collider does
                    // not end up with different friction than the generated ones around it.
                    if (material != null) existing.material = material;

                    // A hand-added MeshCollider keeps whatever was in its Mesh slot when it
                    // was created, which is not always the mesh the object actually renders -
                    // the slot is easy to leave empty, and on a multi-part model it is easy to
                    // point at the wrong piece. Either way the object looks solid in the
                    // Inspector while nothing is solid where you can see it, so this is worth
                    // saying out loud rather than skipping quietly.
                    if (existing.sharedMesh == null)
                    {
                        existing.sharedMesh = mesh;
                        Debug.LogWarning("LevelCollision: the MeshCollider on '" + filter.name +
                                         "' had an empty Mesh slot, so nothing was solid. " +
                                         "Pointed it at the rendered mesh '" + mesh.name + "'.",
                                         filter);
                    }
                    else if (existing.sharedMesh != mesh)
                    {
                        Debug.LogWarning("LevelCollision: the MeshCollider on '" + filter.name +
                                         "' collides with '" + existing.sharedMesh.name +
                                         "' but the object renders '" + mesh.name +
                                         "' - the collision shape is not the geometry you see. " +
                                         "Clear that collider's Mesh slot (or delete the " +
                                         "component) and run Build Colliders Now again.", filter);
                    }
                    else if (existing.convex)
                    {
                        Debug.LogWarning("LevelCollision: the MeshCollider on '" + filter.name +
                                         "' has Convex ticked, so the level collides as a " +
                                         "solid 255-face hull - hills become a dome and dips " +
                                         "fill in. Untick it for terrain.", filter);
                    }

                    ReportBounds(existing);
                }
                skipped++;
                continue;
            }

            if (!mesh.isReadable && Application.isPlaying)
            {
                // A MeshCollider created at runtime has to read the mesh's vertices to cook
                // its collision data. Unity only keeps that data in memory for meshes a
                // *serialized* collider references, so in a player build this fails with
                // "Cannot create mesh collider for non-readable mesh" even though it works
                // in the editor. Two ways out: tick Read/Write in the FBX import settings,
                // or bake the colliders via the context menu above so they are saved in
                // the scene.
                Debug.LogError("LevelCollision: '" + mesh.name + "' is not readable, so a " +
                               "MeshCollider cannot be built for it at runtime. Enable " +
                               "Read/Write in the model's import settings, or bake the " +
                               "colliders with Build Colliders Now.", filter);
                continue;
            }

            MeshCollider collider = AddMeshCollider(filter.gameObject);
            collider.sharedMesh = mesh;
            collider.convex = convex;
            if (material != null) collider.material = material;
            ReportBounds(collider);
            added++;
        }

        Debug.Log("LevelCollision on " + name + ": added " + added + " mesh collider(s), left " +
                  skipped + " object(s) with existing colliders alone.", this);
    }

    // World-space extent of a collision shape, printed so it can be compared against where
    // the throw actually happens. If the level's collider sits nowhere near the player and
    // the basket, the collider is the problem, not whatever is hitting it.
    private void ReportBounds(Collider collider)
    {
        if (!logBounds) return;

        Bounds b = collider.bounds;
        Debug.Log("LevelCollision: '" + collider.name + "' collides over x " +
                  b.min.x.ToString("0.0") + " to " + b.max.x.ToString("0.0") + ", y " +
                  b.min.y.ToString("0.0") + " to " + b.max.y.ToString("0.0") + ", z " +
                  b.min.z.ToString("0.0") + " to " + b.max.z.ToString("0.0") +
                  " (world units).", collider);
    }

    private PhysicsMaterial ResolveMaterial()
    {
        if (surfaceMaterial != null) return surfaceMaterial;

        // Runtime only: a material built here is a plain object, not an asset, so the editor
        // cannot serialize it into the scene alongside a baked collider.
        if (!Application.isPlaying) return null;

        return new PhysicsMaterial("LevelSurface (runtime)")
        {
            dynamicFriction = friction,
            staticFriction = friction,
            bounciness = bounciness,
            frictionCombine = PhysicsMaterialCombine.Average,
            bounceCombine = PhysicsMaterialCombine.Average
        };
    }

    private static MeshCollider AddMeshCollider(GameObject target)
    {
#if UNITY_EDITOR
        // Undo.AddComponent outside play mode, so a bake from the context menu is undoable
        // and gets marked as a scene change instead of being silently lost on reload.
        if (!Application.isPlaying)
        {
            return Undo.AddComponent<MeshCollider>(target);
        }
#endif
        return target.AddComponent<MeshCollider>();
    }
}
