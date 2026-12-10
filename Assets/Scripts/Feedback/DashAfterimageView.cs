using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerSkills))]
[RequireComponent(typeof(Health))]
public sealed class DashAfterimageView : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Transform visualRoot;
    [SerializeField] private MeshRenderer ghostPartPrefab;

    [Header("Trail")]
    [SerializeField] private Color tint = new Color(0.35f, 0.9f, 1f, 0.28f);
    [SerializeField, Min(0.05f)] private float sampleDistance = 1.05f;
    [SerializeField, Min(0.01f)] private float lifetime = 0.18f;
    [SerializeField, Range(1, 12)] private int capacity = 4;
    [SerializeField] private AnimationCurve opacityOverLife =
        AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    private PlayerSkills skills;
    private Health health;
    private Transform poolRoot;
    private SourcePart[] sources;
    private Ghost[] ghosts;
    private MaterialPropertyBlock properties;
    private Vector3 lastSamplePosition;
    private bool hasSample;

    private void Awake()
    {
        skills = GetComponent<PlayerSkills>();
        health = GetComponent<Health>();

        if (visualRoot == null || ghostPartPrefab == null)
        {
            Debug.LogWarning("Dash afterimages need a visual root and a ghost prefab.", this);
            enabled = false;
            return;
        }

        sources = FindSourceParts();
        if (sources.Length == 0)
        {
            enabled = false;
            return;
        }

        properties = new MaterialPropertyBlock();
        Material material = ghostPartPrefab.sharedMaterial;
        poolRoot = new GameObject($"{name} Dash Afterimages").transform;
        if (poolRoot.gameObject.scene != gameObject.scene && gameObject.scene.isLoaded)
        {
            SceneManager.MoveGameObjectToScene(poolRoot.gameObject, gameObject.scene);
        }

        ghosts = new Ghost[Mathf.Clamp(capacity, 1, 12)];
        for (int i = 0; i < ghosts.Length; i++)
        {
            ghosts[i] = CreateGhost(material);
        }
    }

    private void OnEnable()
    {
        health.Died += ClearTrail;
    }

    private void OnDisable()
    {
        health.Died -= ClearTrail;
        ClearTrail();
    }

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
        {
            return;
        }

        Ghost available = null;
        foreach (Ghost ghost in ghosts)
        {
            if (ghost.Root.activeSelf)
            {
                ghost.Age += deltaTime;
                if (ghost.Age >= lifetime)
                {
                    ghost.Root.SetActive(false);
                }
                else
                {
                    ApplyOpacity(ghost);
                    continue;
                }
            }

            available ??= ghost;
        }

        if (!skills.IsDashing || !skills.isActiveAndEnabled || health.IsDead)
        {
            hasSample = false;
            return;
        }

        Vector3 position = visualRoot.position;
        Vector3 displacement = position - lastSamplePosition;
        displacement.y = 0f;

        // Use the rendered pose and position from this frame, even at low FPS.
        if (available != null &&
            (!hasSample || displacement.sqrMagnitude >= sampleDistance * sampleDistance) &&
            Capture(available))
        {
            lastSamplePosition = position;
            hasSample = true;
        }
    }

    private SourcePart[] FindSourceParts()
    {
        var parts = new List<SourcePart>();

        foreach (SkinnedMeshRenderer renderer in visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.sharedMesh != null)
            {
                parts.Add(new SourcePart(renderer, renderer, renderer.sharedMesh));
            }
        }

        foreach (MeshRenderer renderer in visualRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
            {
                parts.Add(new SourcePart(renderer, null, filter.sharedMesh));
            }
        }

        return parts.ToArray();
    }

    private Ghost CreateGhost(Material material)
    {
        GameObject root = new GameObject("Dash Ghost");
        root.SetActive(false);
        root.transform.SetParent(poolRoot, false);
        MeshRenderer[] renderers = new MeshRenderer[sources.Length];
        Mesh[] bakedMeshes = new Mesh[sources.Length];

        for (int i = 0; i < sources.Length; i++)
        {
            SourcePart source = sources[i];
            MeshRenderer renderer = Instantiate(ghostPartPrefab, root.transform);
            renderer.name = source.Renderer.name;
            renderer.gameObject.layer = source.Renderer.gameObject.layer;
            renderers[i] = renderer;

            // Parts with multiple submeshes use the same tint on every material slot.
            Material[] materials = new Material[source.Mesh.subMeshCount];
            for (int j = 0; j < materials.Length; j++)
            {
                materials[j] = material;
            }
            renderer.sharedMaterials = materials;

            Mesh mesh = source.Mesh;
            if (source.Skinned != null)
            {
                mesh = new Mesh { name = "Dash Pose" };
                mesh.MarkDynamic();
                bakedMeshes[i] = mesh;
            }
            renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        return new Ghost(root, renderers, bakedMeshes);
    }

    private bool Capture(Ghost ghost)
    {
        bool hasVisiblePart = false;
        for (int i = 0; i < sources.Length; i++)
        {
            SourcePart source = sources[i];
            Renderer renderer = source.Renderer;
            MeshRenderer copy = ghost.Renderers[i];
            bool visible = renderer != null && renderer.enabled &&
                renderer.gameObject.activeInHierarchy && !renderer.forceRenderingOff;
            copy.enabled = visible;
            if (!visible)
            {
                continue;
            }

            Transform pose = renderer.transform;
            copy.transform.SetPositionAndRotation(pose.position, pose.rotation);
            copy.transform.localScale = pose.lossyScale;
            if (source.Skinned != null)
            {
                // The snapshot renderer already carries the source scale.
                source.Skinned.BakeMesh(ghost.BakedMeshes[i], useScale: false);
            }
            hasVisiblePart = true;
        }

        if (!hasVisiblePart)
        {
            return false;
        }

        ghost.Age = 0f;
        ApplyOpacity(ghost);
        ghost.Root.SetActive(true);
        return true;
    }

    private void ApplyOpacity(Ghost ghost)
    {
        Color color = tint;
        color.a *= Mathf.Clamp01(opacityOverLife.Evaluate(ghost.Age / lifetime));
        properties.SetColor(BaseColorId, color);
        foreach (MeshRenderer renderer in ghost.Renderers)
        {
            if (renderer.enabled)
            {
                renderer.SetPropertyBlock(properties);
            }
        }
    }

    private void ClearTrail()
    {
        hasSample = false;
        if (ghosts == null)
        {
            return;
        }

        foreach (Ghost ghost in ghosts)
        {
            if (ghost.Root != null)
            {
                ghost.Root.SetActive(false);
            }
        }
    }

    private void OnDestroy()
    {
        if (ghosts == null)
        {
            return;
        }

        foreach (Ghost ghost in ghosts)
        {
            foreach (Mesh mesh in ghost.BakedMeshes)
            {
                if (mesh != null)
                {
                    Destroy(mesh);
                }
            }
        }
        if (poolRoot != null)
        {
            Destroy(poolRoot.gameObject);
        }
    }

    private readonly struct SourcePart
    {
        public readonly Renderer Renderer;
        public readonly SkinnedMeshRenderer Skinned;
        public readonly Mesh Mesh;

        public SourcePart(Renderer renderer, SkinnedMeshRenderer skinned, Mesh mesh)
        {
            Renderer = renderer;
            Skinned = skinned;
            Mesh = mesh;
        }
    }

    private sealed class Ghost
    {
        public readonly GameObject Root;
        public readonly MeshRenderer[] Renderers;
        public readonly Mesh[] BakedMeshes;
        public float Age;

        public Ghost(GameObject root, MeshRenderer[] renderers, Mesh[] bakedMeshes)
        {
            Root = root;
            Renderers = renderers;
            BakedMeshes = bakedMeshes;
        }
    }
}
