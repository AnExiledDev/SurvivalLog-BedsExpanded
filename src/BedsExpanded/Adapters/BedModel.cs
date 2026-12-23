using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using ExiledToolkit.Game;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;
using BedsExpanded.Core;
using Numerics = System.Numerics;
using Object = UnityEngine.Object;

namespace BedsExpanded.Adapters;

/// <summary>
/// Gives each bed its own model. Its furniture row names a prefab the game does not have; when the game asks for it, it
/// gets a copy of the Wooden Bed's prefab, so every part the game looks for is there: the collider, the animator and the
/// spots where people and pets lie. The Wooden Bed's mattress is as high as ours, so those stay where they are. The stock
/// meshes are swapped for the bed's, built from the model file inside the DLL. The Heated Bed's glowing parts hang under
/// a part named like the game's grow light, which the game turns on and off with the power. The stock dye palette gets
/// the bed's own cloth on the game's dye shader. If a model cannot be built, the game gets the Wooden Bed's prefab, so
/// the bed still works.
/// </summary>
internal static class BedModel
{
    private const string Folder = "Assets/RuntimeAssets/Prefabs/Furniture/";
    private const string ModelName = "ModBed";

    /// <summary>The model's group of glowing parts, and the name the game looks for when the power goes on or off.</summary>
    private const string LightsName = "Lights";
    private const string PowerLightName = "Plant_Light";

    private static readonly IReadOnlyDictionary<string, Numerics.Vector3> Movers = new Dictionary<string, Numerics.Vector3> { [LightsName] = Numerics.Vector3.UnitY };

    private static readonly Look[] Looks = BedRows.All.Select(kind => new Look(kind.Name, kind.ResName, kind.StockPrefab, kind.ModelFile, kind.DyedMaterial)).ToArray();

    private static Action<string> _log = _ => { };
    private static GameObject? _holder;

    /// <param name="log">For the model's own lines; a hook that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "the beds may look like Wooden Beds";

        _log = log;

        hooks.Patch(typeof(BedModel), typeof(BattleResource), "LoadOfficialPrefab", new[] { typeof(string) }, prefix: nameof(GiveOurModel), consequence: ifMissed);
        hooks.Patch(typeof(BedModel), typeof(PreLoaderDataExtension), "AddChild", prefix: nameof(SkipPreloadingOurModel), consequence: ifMissed);
    }

    /// <summary>The bed whose prefab is at <paramref name="path"/>, or null.</summary>
    private static Look? LookAt(string? path)
    {
        for (var i = 0; i < Looks.Length; i++)
            if (Looks[i].Path == path) return Looks[i];

        return null;
    }

    private static bool GiveOurModel(string __0, ref GameObject __result)
    {
        if (LookAt(__0) is not { } look) return true;

        try
        {
            __result = Template(look) ?? BattleResource.LoadPrefabWithFallback(look.StockPath);
        }
        catch (Exception ex)
        {
            if (!look.HasFailed) _log($"the {look.Name}'s model could not be built, so it has the game's look: {ex}");

            look.HasFailed = true;
            __result = BattleResource.LoadPrefabWithFallback(look.StockPath);
        }

        return false;
    }

    /// <summary>The game preloads every furniture prefab a level uses from its asset bundles, and ours are in none.</summary>
    private static bool SkipPreloadingOurModel(string __1) => LookAt(__1) == null;

    private static GameObject? Template(Look look)
    {
        if (look.Template != null && !look.Template.WasCollected) return look.Template;

        if (look.HasFailed) return null;

        var stock = BattleResource.LoadPrefabWithFallback(look.StockPath);

        if (stock == null)
        {
            _log($"the prefab {look.StockPath} is missing, so the {look.Name} has no model");
            look.HasFailed = true;

            return null;
        }

        look.Model ??= Glb.Read(Resource(look.ModelFile), Movers);

        if (_holder == null || _holder.WasCollected)
        {
            _holder = new GameObject("BedsExpanded models");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }

        var copy = Object.Instantiate(stock, _holder.transform);

        copy.name = look.ResName;
        Build(copy, look, look.Model);
        look.Template = copy;

        return copy;
    }

    private static void Build(GameObject copy, Look look, Model model)
    {
        var root = copy.transform;
        var renderers = copy.GetComponentsInChildren<MeshRenderer>(true);
        var stockMaterial = renderers.Select(renderer => renderer.sharedMaterial).FirstOrDefault(material => material != null);
        var layer = renderers.Length > 0 ? renderers[0].gameObject.layer : copy.layer;

        _log($"building the {look.Name} on {look.StockPath}: {renderers.Length} mesh renderers, layer {layer}, shader {(stockMaterial == null ? "none" : stockMaterial.shader.name)}");

        if (stockMaterial == null) throw new InvalidOperationException("the stock prefab has no material to copy");

        // Only the stock meshes go; everything else on the prefab stays, so the game finds what it looks for.
        foreach (var renderer in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(renderer);

        foreach (var renderer in renderers) Object.DestroyImmediate(renderer);

        foreach (var filter in copy.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(filter);

        var materials = model.Materials.Select(material => MakeMaterial(stockMaterial, material, model.Images)).ToArray();
        var ours = new GameObject(ModelName);
        var scale = root.lossyScale;

        ours.layer = layer;
        ours.transform.SetParent(root, false);
        ours.transform.localRotation = Quaternion.identity;
        ours.transform.localScale = new UnityEngine.Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        var made = new List<MeshRenderer>();
        var holders = Pivots(ours.transform, model, layer);

        foreach (var part in model.Parts)
            for (var i = 0; i < part.Meshes.Count; i++) made.Add(MakeMesh(holders[part.Name], $"{part.Name}_{i}", part.Meshes[i], materials[part.Meshes[i].Material], layer));

        // The model's middle is the middle of the bed's spot, and its feet go on the floor.
        var (min, _) = model.Bounds();

        ours.transform.localPosition = Divide(new UnityEngine.Vector3(0f, -min.Y, 0f), scale);
        HangLights(root, holders);

        var animator = copy.GetComponent<ModelAnimator>();

        if (animator != null)
        {
            var list = new Il2CppSystem.Collections.Generic.List<MeshRenderer>();

            foreach (var renderer in made) list.Add(renderer);

            animator.Renderers = list;
            animator.Skinneds = new Il2CppSystem.Collections.Generic.List<SkinnedMeshRenderer>();
        }
        else
        {
            _log($"the stock prefab has no model animator; the {look.Name} may not light up when picked");
        }

        SetDyes(copy, look, model, materials, made);

        _log($"{look.Name} model built: {model.TriangleCount} triangles, {made.Count} meshes, {model.Materials.Count} materials");
    }

    /// <summary>
    /// Hangs the model's glowing parts under a part named Plant_Light. When a piece of furniture gains or loses power,
    /// the game looks for a part with that name and shows or hides it (AgentModel.OnFurnitureIsPoweredChanged).
    /// </summary>
    private static void HangLights(Transform root, Dictionary<string, Transform> holders)
    {
        if (!holders.TryGetValue(LightsName, out var lights) || lights == holders[Glb.BodyName]) return;

        var powered = new GameObject(PowerLightName) { layer = lights.gameObject.layer };

        powered.transform.SetParent(root, false);
        lights.SetParent(powered.transform, true);
    }

    /// <summary>
    /// A holder for each separate part of the model (the lit parts) at its own origin, hung on the part it belongs to.
    /// The body's meshes hang straight on the model.
    /// </summary>
    private static Dictionary<string, Transform> Pivots(Transform model, Model source, int layer)
    {
        var holders = new Dictionary<string, Transform> { [Glb.BodyName] = model };

        foreach (var part in source.Parts.Where(part => part.Name != Glb.BodyName))
        {
            var pivot = new GameObject(part.Name) { layer = layer };

            pivot.transform.SetParent(model, false);
            pivot.transform.localPosition = Unity(part.Pivot);
            holders[part.Name] = pivot.transform;
        }

        foreach (var part in source.Parts)
            if (part.Parent != null && holders.TryGetValue(part.Parent, out var parent)) holders[part.Name].SetParent(parent, true);

        return holders;
    }

    private static MeshRenderer MakeMesh(Transform parent, string name, ModelMesh source, Material material, int layer)
    {
        var piece = new GameObject(name) { layer = layer };

        piece.transform.SetParent(parent, false);

        var mesh = new Mesh { name = name };

        if (source.Positions.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;

        mesh.vertices = source.Positions.Select(Unity).ToArray();
        mesh.normals = source.Normals.Select(Unity).ToArray();
        mesh.uv = source.Uvs.Select(uv => new UnityEngine.Vector2(uv.X, uv.Y)).ToArray();
        mesh.triangles = source.Triangles;
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);

        piece.AddComponent<MeshFilter>().sharedMesh = mesh;

        var renderer = piece.AddComponent<MeshRenderer>();

        renderer.sharedMaterial = material;

        return renderer;
    }

    /// <summary>
    /// Fills the stock dye palette with the bed's own. The bed's dyed cloth gets one copy per dye on the game's dye
    /// shader (SL/LitDye, taken from the stock dyed materials), sharing one grey base map and one mask
    /// (<see cref="Paint"/>), so the game colours the bed the way it colours its own furniture. The game swaps them in
    /// when the player dyes it. The colours come from the stock palette.
    /// </summary>
    private static void SetDyes(GameObject copy, Look look, Model model, Material[] materials, List<MeshRenderer> made)
    {
        var name = look.Name;
        var palette = copy.GetComponent<FurnitureDyePalette>();
        var stock = palette?.Entries != null && palette.Entries.Length > 0 ? palette.Entries[0]?.Variants : null;
        var shader = stock != null && stock.Length > 0 ? stock[0]?.shader : null;

        if (palette == null || stock == null || shader == null)
        {
            _log($"the stock prefab has no dyed materials, so the {name} cannot be dyed");

            return;
        }

        var colours = new List<Color>();

        for (var i = 0; i < stock.Length; i++)
        {
            var dyed = stock[i];

            if (dyed == null || !dyed.HasProperty("_DyeColor"))
            {
                _log($"the stock dye {i + 1} has no colour, so the {name} cannot be dyed");

                return;
            }

            colours.Add(dyed.GetColor("_DyeColor"));
        }

        var entries = new List<FurnitureDyePalette.DyeEntry>();

        for (var m = 0; m < model.Materials.Count; m++)
        {
            if (model.Materials[m].Name != look.DyedMaterial || model.Materials[m].Image is not int image) continue;

            var picture = Png.Decode(model.Images[image]);
            var cloth = Paint.FullMask(picture);
            var materialName = model.Materials[m].Name;
            var greyBase = MakeTexture(materialName + "_DyeBase", Paint.DyeBase(picture, cloth));
            var mask = MakeTexture(materialName + "_DyeMask", cloth, linear: true);
            var variants = new Il2CppReferenceArray<Material>(colours.Count);

            for (var slot = 0; slot < colours.Count; slot++)
            {
                // Swapping the shader keeps every property both shaders share: our maps, colours and keywords.
                var variant = new Material(materials[m]) { name = $"{materials[m].name}_Dye{slot + 1:00}", shader = shader };

                foreach (var map in new[] { "_BaseMap", "_MainTex" })
                    if (variant.HasProperty(map)) variant.SetTexture(map, greyBase);

                variant.SetTexture("_DyeMask", mask);
                variant.SetColor("_DyeColor", colours[slot]);
                variants[slot] = variant;
            }

            entries.Add(new FurnitureDyePalette.DyeEntry { BaseMaterial = materials[m], Variants = variants });
        }

        palette.Entries = new Il2CppReferenceArray<FurnitureDyePalette.DyeEntry>(entries.ToArray());
        palette.Targets = new Il2CppReferenceArray<Renderer>(made.Count);

        for (var i = 0; i < made.Count; i++) palette.Targets[i] = made[i];

        _log($"{name} dyes: {entries.Count} dyed materials on {shader.name}, {colours.Count} colours each");
    }

    private static Material MakeMaterial(Material stock, ModelMaterial source, IReadOnlyList<byte[]> images)
    {
        var material = new Material(stock) { name = ModelName + "_" + source.Name };

        foreach (var map in new[] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap", "_DetailAlbedoMap", "_DetailNormalMap", "_SpecGlossMap" })
            if (material.HasProperty(map)) material.SetTexture(map, null);

        foreach (var keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_EMISSION", "_DETAIL_MULX2", "_SPECGLOSSMAP" }) material.DisableKeyword(keyword);

        Texture texture = source.Image is int image ? MakeTexture(source.Name, Png.Decode(images[image])) : Texture2D.whiteTexture;

        foreach (var map in new[] { "_BaseMap", "_MainTex" })
        {
            if (!material.HasProperty(map)) continue;

            material.SetTexture(map, texture);
            material.SetTextureScale(map, UnityEngine.Vector2.one);
            material.SetTextureOffset(map, UnityEngine.Vector2.zero);
        }

        // glTF colours are linear; Unity takes material colours as sRGB and converts them itself.
        var colour = new Color(source.BaseColor.X, source.BaseColor.Y, source.BaseColor.Z, source.BaseColor.W).gamma;

        foreach (var name in new[] { "_BaseColor", "_Color" })
            if (material.HasProperty(name)) material.SetColor(name, colour);

        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", source.Metallic);

        foreach (var name in new[] { "_Smoothness", "_Glossiness" })
            if (material.HasProperty(name)) material.SetFloat(name, 1f - source.Roughness);

        // The lights glow. glTF gives a linear colour times a strength; Unity wants the sRGB colour and converts it, so
        // the colour is converted at full brightness and then scaled.
        var bright = Math.Max(source.Emissive.X, Math.Max(source.Emissive.Y, source.Emissive.Z));

        if (bright > 0f && material.HasProperty("_EmissionColor"))
        {
            var glow = new Color(source.Emissive.X / bright, source.Emissive.Y / bright, source.Emissive.Z / bright).gamma * bright;

            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", glow);
        }

        return material;
    }

    /// <summary>
    /// Png rows run from the top down and Unity's from the bottom up, and glTF's uvs start at the top while Unity's
    /// start at the bottom: the two flips cancel, so the rows go in as they are.
    /// </summary>
    private static Texture2D MakeTexture(string name, Picture picture, bool linear = false)
    {
        // A mask is data, not colour, so it is stored linear; colour maps are sRGB.
        var texture = new Texture2D(picture.Width, picture.Height, TextureFormat.RGBA32, true, linear)
        {
            name = ModelName + "_" + name,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
        };
        var pixels = new Il2CppStructArray<Color32>(picture.Width * picture.Height);

        for (var p = 0; p < pixels.Length; p++)
            pixels[p] = new Color32(picture.Rgba[p * 4], picture.Rgba[p * 4 + 1], picture.Rgba[p * 4 + 2], picture.Rgba[p * 4 + 3]);

        texture.SetPixels32(pixels);
        texture.Apply(true, true);

        return texture;
    }

    private static UnityEngine.Vector3 Divide(UnityEngine.Vector3 v, UnityEngine.Vector3 by) => new(v.x / by.x, v.y / by.y, v.z / by.z);

    private static UnityEngine.Vector3 Unity(Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>One bed's model: where the game asks for it, the stock prefab it is built on, and the copy once built.</summary>
    private sealed class Look
    {
        public Look(string name, string resName, string stockPrefab, string modelFile, string dyedMaterial)
        {
            Name = name;
            ResName = resName;
            ModelFile = modelFile;
            DyedMaterial = dyedMaterial;
            Path = Folder + resName;
            StockPath = Folder + stockPrefab;
        }

        public string Name { get; }

        public string ResName { get; }

        public string ModelFile { get; }

        public string DyedMaterial { get; }

        public string Path { get; }

        public string StockPath { get; }

        public GameObject? Template { get; set; }

        public Model? Model { get; set; }

        public bool HasFailed { get; set; }
    }

    internal static byte[] Resource(string name)
    {
        using var stream = typeof(BedModel).Assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException("the mod's DLL is missing " + name);
        using var copy = new MemoryStream();

        stream.CopyTo(copy);

        return copy.ToArray();
    }
}
