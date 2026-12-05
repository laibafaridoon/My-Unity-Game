using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Builds and wires the 60% Semester Milestone for Whisper Woods: The Forest That Remembers
/// directly inside Level1.unity (Polluted Pond mission, realistic SimpleWaterURP pond, stones,
/// grass & flowers, Lumi fox companion, Tiko turtle NPC, 6 waste items, 3 sorting bins,
/// Forest Gate + Heart Tree teaser, Player CapsuleCollider, and complete HUD).
/// </summary>
[InitializeOnLoad]
public static class WhisperWoods60Builder
{
    private const string PREF_KEY = "WhisperWoods60Builder_Applied_v1";
    private const string SCENE_PATH = "Assets/Scenes/Level1.unity";
    private const string ROOT_SCENE_PATH = "Assets/Level1.unity";

    [InitializeOnLoadMethod]
    private static void AutoRun()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorPrefs.GetBool(PREF_KEY, false))
            {
                EditorPrefs.SetBool(PREF_KEY, true);
                BuildAll();
            }
        };
    }

    [MenuItem("Tools/Build Whisper Woods 60% Milestone (Level1)")]
    public static void BuildAll()
    {
        Debug.Log("==== Starting Whisper Woods 60% Milestone Build ====");

        EnsureDirectories();
        GenerateAllAudioClips();
        Texture2D foamTex = GenerateWaterFoamNoiseTexture("Assets/Images/WaterFoamNoise.png");

        var scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
        Terrain terrain = Object.FindAnyObjectByType<Terrain>();
        if (terrain == null)
        {
            Debug.LogError("No Terrain found in Level1.unity!");
            return;
        }

        // Clean up any previously generated Whisper Woods objects so rebuilds are idempotent
        CleanupGeneratedObjects();

        // 1. Ensure Player has CapsuleCollider + PlayerInteraction + grounded cleanly
        GameObject playerObj = SetupPlayer(terrain);

        // 2. Ensure existing trees have trunk colliders & fix sunken Rock_1
        SetupExistingTreesAndRocks(terrain);

        // 3. Upgrade Pond to realistic SimpleWaterURP + PondBed + Sludge + Restoration Particles
        Vector3 pondCenter = new Vector3(24.5f, 0f, 23.8f);
        float pondRadiusX = 5.4f;
        float pondRadiusZ = 6.6f;
        PondEnvironment pondEnv = BuildRealisticPond(terrain, pondCenter, pondRadiusX, pondRadiusZ, foamTex);

        // 4. Add natural river stones & boulders around the pond shoreline
        BuildPondStones(terrain, pondCenter, pondRadiusX, pondRadiusZ);

        // 5. Add grass & wildflower clumps around the pond shoreline
        Renderer[] grassRenderers = BuildPondGrassAndFlowers(terrain, pondCenter, pondRadiusX, pondRadiusZ);
        pondEnv.shoreGrassRenderers = grassRenderers;

        // 6. Build Lumi (Magical Fox Companion) prefab & place near Player
        LumiCompanion lumi = BuildLumiFox(terrain, playerObj);

        // 7. Build Tiko (Worried -> Happy Turtle NPC) near Pond edge
        TikoNPC tiko = BuildTikoTurtle(terrain, new Vector3(30.8f, 0f, 25.8f), pondCenter, pondEnv.transform.position.y);

        // 8. Build 6 Waste Items around the Pond
        BuildWasteItems(terrain, pondEnv.transform.position.y);

        // 9. Build 3 Color-Coded Sorting Bins (Plastic, Paper, Organic)
        BuildSortingBins(terrain);

        // 10. Build Forest Gate & Heart Tree + Reward Magic Crystals
        ForestGate gate = BuildForestGate(terrain);
        GameObject crystalsRoot = BuildHeartTreeAndCrystals(terrain);

        // 11. Build AudioFeedbackManager & HUD Canvas & GameManager
        AudioFeedbackManager audioMgr = BuildAudioManager();
        WhisperWoodsHUD hud = BuildHUD();
        BuildGameManager(pondEnv, lumi, tiko, gate, hud, crystalsRoot);

        // Wire Pause menu buttons to GameManager
        WirePauseButtons(hud);

        EditorUtility.SetDirty(pondEnv);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        EditorSceneManager.SaveScene(scene, ROOT_SCENE_PATH);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("==== Whisper Woods 60% Milestone Build Completed Successfully! ====");
    }

    private static void EnsureDirectories()
    {
        string[] dirs = { "Assets/Models", "Assets/Materials", "Assets/Prefabs", "Assets/Audio", "Assets/Images" };
        foreach (string d in dirs)
        {
            if (!Directory.Exists(d))
                Directory.CreateDirectory(d);
        }
    }

    private static void CleanupGeneratedObjects()
    {
        string[] generatedNames =
        {
            "PondBed", "PondMudRim", "PondSludgeGroup", "PondRestorationSparkles", "PondMagicLight",
            "PondStones", "PondGrass", "Lumi", "Tiko", "WasteItems", "SortingBins",
            "ForestGateRoot", "HeartTreeArea", "RewardCrystalsRoot",
            "WhisperWoodsManagers", "WhisperWoodsHUD", "AudioFeedbackManager"
        };

        foreach (string name in generatedNames)
        {
            GameObject go = GameObject.Find(name);
            if (go != null)
                Object.DestroyImmediate(go);
        }
    }

    private static float SampleY(Terrain t, float x, float z)
    {
        return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
    }

    // -------------------------------------------------------------------------
    // 1. PLAYER SETUP (CapsuleCollider + PlayerInteraction + Ground Check)
    // -------------------------------------------------------------------------
    private static GameObject SetupPlayer(Terrain terrain)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            player = GameObject.Find("Player");

        if (player == null)
        {
            Debug.LogError("Player GameObject not found in Level1!");
            return null;
        }

        player.tag = "Player";

        // Ensure CharacterController is properly configured
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc == null)
            cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;
        cc.slopeLimit = 45f;

        // Add CapsuleCollider (isTrigger = true so it coexists cleanly with CharacterController
        // without fighting movement physics while visibly providing a Player Collider & trigger volume)
        CapsuleCollider cap = player.GetComponent<CapsuleCollider>();
        if (cap == null)
            cap = player.AddComponent<CapsuleCollider>();
        cap.isTrigger = true;
        cap.height = 1.8f;
        cap.radius = 0.35f;
        cap.center = new Vector3(0f, 0.9f, 0f);

        // Snap Player cleanly to Terrain height at its position
        Vector3 pPos = player.transform.position;
        pPos.y = SampleY(terrain, pPos.x, pPos.z) + 0.05f;
        player.transform.position = pPos;

        // Add PlayerInteraction & Carry Anchor
        PlayerInteraction pi = player.GetComponent<PlayerInteraction>();
        if (pi == null)
            pi = player.AddComponent<PlayerInteraction>();
        pi.interactionRange = 3.2f;

        Transform carry = player.transform.Find("CarryAnchor");
        if (carry == null)
        {
            GameObject carryObj = new GameObject("CarryAnchor");
            carryObj.transform.SetParent(player.transform);
            carryObj.transform.localPosition = Vector3.zero;
            carry = carryObj.transform;
        }
        pi.carryAnchor = carry;

        EditorUtility.SetDirty(player);
        return player;
    }

    // -------------------------------------------------------------------------
    // 2. EXISTING TREES COLLIDERS & SUNKEN ROCK_1 FIX
    // -------------------------------------------------------------------------
    private static void SetupExistingTreesAndRocks(Terrain terrain)
    {
        // Fix Rock_1 which was sitting at y = -20.2 in Level1.unity
        GameObject rock1 = GameObject.Find("Rock_1");
        if (rock1 != null)
        {
            // Detach tree child if nested awkwardly, or place Rock_1 nicely near pond
            Transform[] children = new Transform[rock1.transform.childCount];
            for (int i = 0; i < rock1.transform.childCount; i++)
                children[i] = rock1.transform.GetChild(i);

            foreach (var c in children)
            {
                if (c.name.ToLower().Contains("tree"))
                {
                    c.SetParent(null);
                    Vector3 tp = c.position;
                    tp.y = SampleY(terrain, tp.x, tp.z);
                    c.position = tp;
                }
            }

            Vector3 rp = new Vector3(19.6f, 0f, 20.5f);
            rp.y = SampleY(terrain, rp.x, rp.z) + 0.1f;
            rock1.transform.position = rp;
            rock1.transform.localScale = new Vector3(1.6f, 0.85f, 1.3f);
            MeshFilter mf = rock1.GetComponent<MeshFilter>();
            if (mf != null)
                mf.sharedMesh = CreateOrLoadStoneMesh("Assets/Models/PondStone_0.asset", 42, 0.7f);
            EditorUtility.SetDirty(rock1);
        }

        // Ensure trees have trunk CapsuleColliders so player collides naturally with trunks
        foreach (GameObject go in Object.FindObjectsByType<GameObject>())
        {
            if (go.scene.name != "Level1") continue;
            if (go.transform.parent != null) continue;
            string n = go.name.ToLower();
            if (n.StartsWith("ash") || n.StartsWith("tree"))
            {
                if (go.GetComponentInChildren<Collider>() == null)
                {
                    CapsuleCollider trunkCol = go.AddComponent<CapsuleCollider>();
                    trunkCol.center = new Vector3(0f, 1.8f, 0f);
                    trunkCol.radius = 0.42f;
                    trunkCol.height = 4.0f;
                    EditorUtility.SetDirty(go);
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // 3. REALISTIC POND (SimpleWaterURP + PondBed + Shore Rim + Sludge + VFX)
    // -------------------------------------------------------------------------
    private static PondEnvironment BuildRealisticPond(Terrain terrain, Vector3 center, float radiusX, float radiusZ, Texture2D foamTex)
    {
        // Sample terrain around perimeter to pick a clean water surface height
        float centerY = SampleY(terrain, center.x, center.z);
        float sumEdgeY = 0f;
        for (int i = 0; i < 12; i++)
        {
            float ang = i * Mathf.PI * 2f / 12f;
            float sx = center.x + Mathf.Cos(ang) * radiusX;
            float sz = center.z + Mathf.Sin(ang) * radiusZ;
            sumEdgeY += SampleY(terrain, sx, sz);
        }
        float avgEdgeY = sumEdgeY / 12f;
        float waterSurfaceY = Mathf.Max(centerY + 0.22f, avgEdgeY + 0.14f);

        // Find or create Pond GameObject
        GameObject pondObj = GameObject.Find("Pond");
        if (pondObj == null)
            pondObj = new GameObject("Pond");

        pondObj.transform.SetParent(terrain.transform, true);
        pondObj.transform.position = new Vector3(center.x, waterSurfaceY, center.z);
        pondObj.transform.rotation = Quaternion.identity;
        pondObj.transform.localScale = Vector3.one;

        // Generate subdivided circular water mesh so vertex waves & UV ripples look smooth
        Mesh waterMesh = CreateOrLoadWaterDiskMesh("Assets/Models/PondWaterMesh.asset", radiusX, radiusZ, 36, 12);
        MeshFilter pondMF = pondObj.GetComponent<MeshFilter>();
        if (pondMF == null) pondMF = pondObj.AddComponent<MeshFilter>();
        pondMF.sharedMesh = waterMesh;

        MeshRenderer pondMR = pondObj.GetComponent<MeshRenderer>();
        if (pondMR == null) pondMR = pondObj.AddComponent<MeshRenderer>();

        Material waterMat = CreateOrUpdatePondWaterMaterial(foamTex);
        pondMR.sharedMaterial = waterMat;
        pondMR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Build sunken concave PondBed beneath the water surface so SimpleWaterURP depth works realistically!
        GameObject bedObj = new GameObject("PondBed");
        bedObj.transform.position = new Vector3(center.x, waterSurfaceY, center.z);
        Mesh bedMesh = CreateOrLoadPondBedMesh("Assets/Models/PondBedMesh.asset", radiusX * 1.08f, radiusZ * 1.08f, 36, 10, depth: 0.72f);
        bedObj.AddComponent<MeshFilter>().sharedMesh = bedMesh;
        MeshRenderer bedMR = bedObj.AddComponent<MeshRenderer>();
        Material bedMat = CreateOrUpdateLitMaterial("Assets/Materials/PondBedMat.mat", new Color(0.24f, 0.21f, 0.16f), 0.15f, 0f);
        bedMR.sharedMaterial = bedMat;
        MeshCollider bedCol = bedObj.AddComponent<MeshCollider>();
        bedCol.sharedMesh = bedMesh;

        // Build natural earthy/mossy raised shoreline bank around the water edge
        GameObject rimObj = new GameObject("PondMudRim");
        rimObj.transform.position = new Vector3(center.x, waterSurfaceY - 0.08f, center.z);
        Mesh rimMesh = CreateOrLoadShoreRimMesh("Assets/Models/PondShoreRimMesh.asset", radiusX * 0.92f, radiusZ * 0.92f, radiusX * 1.24f, radiusZ * 1.24f, 40, terrain, center, waterSurfaceY);
        rimObj.AddComponent<MeshFilter>().sharedMesh = rimMesh;
        MeshRenderer rimMR = rimObj.AddComponent<MeshRenderer>();
        Material rimMat = CreateOrUpdateLitMaterial("Assets/Materials/PondShoreMat.mat", new Color(0.29f, 0.34f, 0.18f), 0.2f, 0f);
        rimMR.sharedMaterial = rimMat;
        rimObj.AddComponent<MeshCollider>().sharedMesh = rimMesh;

        // Create floating Polluted Sludge / Algae patches that disappear progressively as waste is sorted
        GameObject sludgeGroup = new GameObject("PondSludgeGroup");
        sludgeGroup.transform.position = new Vector3(center.x, waterSurfaceY + 0.02f, center.z);
        Material sludgeMat = CreateOrUpdateLitMaterial("Assets/Materials/PondSludgeMat.mat", new Color(0.25f, 0.31f, 0.10f), 0.55f, 0f);
        Vector3[] sludgeOffsets =
        {
            new Vector3(-1.5f, 0f, 1.8f),
            new Vector3(1.8f, 0f, -1.2f),
            new Vector3(0.4f, 0f, 2.9f),
            new Vector3(-2.1f, 0f, -2.0f),
            new Vector3(2.2f, 0f, 1.4f),
            new Vector3(-0.3f, 0f, -0.5f)
        };
        for (int i = 0; i < sludgeOffsets.Length; i++)
        {
            GameObject patch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            patch.name = $"AlgaePatch_{i + 1}";
            patch.transform.SetParent(sludgeGroup.transform, false);
            patch.transform.localPosition = sludgeOffsets[i];
            patch.transform.localScale = new Vector3(1.3f + (i % 3) * 0.35f, 0.015f, 1.1f + ((i + 1) % 3) * 0.3f);
            patch.transform.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
            Object.DestroyImmediate(patch.GetComponent<Collider>());
            patch.GetComponent<MeshRenderer>().sharedMaterial = sludgeMat;
        }

        // Magical Restoration Sparkle Particles
        GameObject sparkleObj = new GameObject("PondRestorationSparkles");
        sparkleObj.transform.position = new Vector3(center.x, waterSurfaceY + 0.3f, center.z);
        ParticleSystem ps = sparkleObj.AddComponent<ParticleSystem>();
        ConfigureSparkleParticles(ps, new Color(0.35f, 0.95f, 1f, 1f), radiusX * 0.7f, loop: false);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Magical glow light when restored
        GameObject lightObj = new GameObject("PondMagicLight");
        lightObj.transform.position = new Vector3(center.x, waterSurfaceY + 2.2f, center.z);
        Light pondLight = lightObj.AddComponent<Light>();
        pondLight.type = LightType.Point;
        pondLight.color = new Color(0.42f, 0.92f, 1f);
        pondLight.range = 14f;
        pondLight.intensity = 0f;

        PondEnvironment pondEnv = pondObj.GetComponent<PondEnvironment>();
        if (pondEnv == null) pondEnv = pondObj.AddComponent<PondEnvironment>();
        pondEnv.waterRenderer = pondMR;
        pondEnv.pondBedRenderer = bedMR;
        pondEnv.pollutionSludgeGroup = sludgeGroup;
        pondEnv.restorationParticles = ps;
        pondEnv.pondMagicalLight = pondLight;

        EditorUtility.SetDirty(pondObj);
        return pondEnv;
    }

    private static Material CreateOrUpdatePondWaterMaterial(Texture2D foamTex)
    {
        string matPath = "Assets/Materials/WhisperPondWaterMat.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Shader shader = Shader.Find("Custom/SimpleWaterURP");
        if (shader == null)
        {
            Debug.LogWarning("Custom/SimpleWaterURP not found; falling back to URP Lit.");
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = shader;
        }

        Texture2D normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Houidisoft technology/Simple water/Resources/Normals 1.png");

        if (mat.HasProperty("_NormalMap") && normalMap != null)
            mat.SetTexture("_NormalMap", normalMap);
        if (mat.HasProperty("_FoamNoiseTex") && foamTex != null)
            mat.SetTexture("_FoamNoiseTex", foamTex);

        if (mat.HasProperty("_WaveSpeed")) mat.SetFloat("_WaveSpeed", 1.1f);
        if (mat.HasProperty("_WaveStrength")) mat.SetFloat("_WaveStrength", 0.035f);
        if (mat.HasProperty("_WaveScale")) mat.SetFloat("_WaveScale", 1.8f);
        if (mat.HasProperty("_WaterDepth")) mat.SetFloat("_WaterDepth", 0.65f);
        if (mat.HasProperty("_NormalTiling")) mat.SetFloat("_NormalTiling", 4.5f);
        if (mat.HasProperty("_NormalStrength")) mat.SetFloat("_NormalStrength", 0.25f);
        if (mat.HasProperty("_NormalSpeed")) mat.SetFloat("_NormalSpeed", 0.14f);
        if (mat.HasProperty("_FresnelPower")) mat.SetFloat("_FresnelPower", 3.5f);
        if (mat.HasProperty("_ReflectionStrength")) mat.SetFloat("_ReflectionStrength", 0.45f);
        if (mat.HasProperty("_FoamDistance")) mat.SetFloat("_FoamDistance", 0.35f);
        if (mat.HasProperty("_FoamTiling")) mat.SetFloat("_FoamTiling", 6.0f);
        if (mat.HasProperty("_FoamSpeed")) mat.SetFloat("_FoamSpeed", 0.12f);
        if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", new Color(0.36f, 0.34f, 0.16f, 0.85f));
        if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", new Color(0.14f, 0.16f, 0.08f, 0.96f));
        if (mat.HasProperty("_FoamColor")) mat.SetColor("_FoamColor", new Color(0.65f, 0.62f, 0.38f, 0.85f));

        EditorUtility.SetDirty(mat);
        return mat;
    }

    // -------------------------------------------------------------------------
    // 4. NATURAL STONES AROUND THE POND
    // -------------------------------------------------------------------------
    private static void BuildPondStones(Terrain terrain, Vector3 center, float radiusX, float radiusZ)
    {
        GameObject stonesRoot = new GameObject("PondStones");

        Mesh[] stoneMeshes = new Mesh[]
        {
            CreateOrLoadStoneMesh("Assets/Models/PondStone_0.asset", 101, 0.65f),
            CreateOrLoadStoneMesh("Assets/Models/PondStone_1.asset", 202, 0.78f),
            CreateOrLoadStoneMesh("Assets/Models/PondStone_2.asset", 303, 0.55f),
            CreateOrLoadStoneMesh("Assets/Models/PondStone_3.asset", 404, 0.85f)
        };

        Material rockLight = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/RockMat.mat");
        if (rockLight == null)
            rockLight = CreateOrUpdateLitMaterial("Assets/Materials/RockMat.mat", new Color(0.48f, 0.48f, 0.47f), 0.15f, 0f);
        Material rockWet = CreateOrUpdateLitMaterial("Assets/Materials/PondWetRockMat.mat", new Color(0.30f, 0.32f, 0.29f), 0.45f, 0f);
        Material rockMoss = CreateOrUpdateLitMaterial("Assets/Materials/PondMossRockMat.mat", new Color(0.35f, 0.41f, 0.28f), 0.20f, 0f);
        Material[] rockMats = { rockLight, rockWet, rockMoss };

        System.Random rng = new System.Random(777);
        int stoneCount = 34;

        for (int i = 0; i < stoneCount; i++)
        {
            float baseAngle = (float)i / stoneCount * Mathf.PI * 2f;
            float angleJitter = (float)(rng.NextDouble() - 0.5) * 0.16f;
            float angle = baseAngle + angleJitter;

            float radialFactor = 1.02f + (float)rng.NextDouble() * 0.22f;
            float x = center.x + Mathf.Cos(angle) * radiusX * radialFactor;
            float z = center.z + Mathf.Sin(angle) * radiusZ * radialFactor;
            float y = SampleY(terrain, x, z);

            GameObject stone = new GameObject($"PondStone_{i + 1}");
            stone.transform.SetParent(stonesRoot.transform);
            stone.transform.position = new Vector3(x, y + 0.12f, z);
            stone.transform.rotation = Quaternion.Euler(
                (float)rng.NextDouble() * 25f - 12f,
                (float)rng.NextDouble() * 360f,
                (float)rng.NextDouble() * 25f - 12f
            );

            float sx = 0.55f + (float)rng.NextDouble() * 0.95f;
            float sy = 0.35f + (float)rng.NextDouble() * 0.45f;
            float sz = 0.55f + (float)rng.NextDouble() * 0.95f;
            stone.transform.localScale = new Vector3(sx, sy, sz);

            Mesh chosenMesh = stoneMeshes[i % stoneMeshes.Length];
            stone.AddComponent<MeshFilter>().sharedMesh = chosenMesh;
            stone.AddComponent<MeshRenderer>().sharedMaterial = rockMats[i % rockMats.Length];

            SphereCollider col = stone.AddComponent<SphereCollider>();
            col.radius = 0.48f;

            // Add 1-2 smaller companion pebbles next to major boulders
            if (i % 3 == 0)
            {
                GameObject pebble = new GameObject($"PondPebble_{i + 1}");
                pebble.transform.SetParent(stonesRoot.transform);
                float px = x + Mathf.Cos(angle + 0.3f) * 0.7f;
                float pz = z + Mathf.Sin(angle + 0.3f) * 0.7f;
                pebble.transform.position = new Vector3(px, SampleY(terrain, px, pz) + 0.06f, pz);
                pebble.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                pebble.transform.localScale = new Vector3(0.32f, 0.2f, 0.28f);
                pebble.AddComponent<MeshFilter>().sharedMesh = stoneMeshes[(i + 1) % stoneMeshes.Length];
                pebble.AddComponent<MeshRenderer>().sharedMaterial = rockWet;
            }
        }
    }

    // -------------------------------------------------------------------------
    // 5. GRASS & WILDFLOWERS AROUND THE POND (using ALP_Assets textures)
    // -------------------------------------------------------------------------
    private static Renderer[] BuildPondGrassAndFlowers(Terrain terrain, Vector3 center, float radiusX, float radiusZ)
    {
        GameObject grassRoot = new GameObject("PondGrass");
        Mesh clumpMesh = CreateOrLoadGrassClumpMesh("Assets/Models/GrassClumpMesh.asset");

        string[] texPaths =
        {
            "Assets/ALP_Assets/GrassFlowersFREE/Textures/GrassFlowers/grass01.tga",
            "Assets/ALP_Assets/GrassFlowersFREE/Textures/GrassFlowers/grass02.tga",
            "Assets/ALP_Assets/GrassFlowersFREE/Textures/GrassFlowers/grassFlower01.tga",
            "Assets/ALP_Assets/GrassFlowersFREE/Textures/GrassFlowers/grassFlower02.tga",
            "Assets/ALP_Assets/GrassFlowersFREE/Textures/GrassFlowers/grassFlower03.tga",
            "Assets/ALP_Assets/GrassFlowersFREE/Textures/GrassFlowers/grassFlower05.tga"
        };

        List<Material> grassMats = new List<Material>();
        for (int i = 0; i < texPaths.Length; i++)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPaths[i]);
            if (tex != null)
            {
                string matPath = $"Assets/Materials/PondGrassMat_{i}.mat";
                Material gm = CreateOrUpdateAlphaClipGrassMaterial(matPath, tex);
                grassMats.Add(gm);
            }
        }

        if (grassMats.Count == 0)
        {
            grassMats.Add(CreateOrUpdateLitMaterial("Assets/Materials/FallbackGrassMat.mat", new Color(0.24f, 0.58f, 0.20f), 0.1f, 0f));
        }

        List<Renderer> renderers = new List<Renderer>();
        System.Random rng = new System.Random(909);
        int clumpCount = 86;

        for (int i = 0; i < clumpCount; i++)
        {
            float angle = ((float)i / clumpCount) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.2f;
            float ring = 1.08f + (float)rng.NextDouble() * 0.42f;
            float x = center.x + Mathf.Cos(angle) * radiusX * ring;
            float z = center.z + Mathf.Sin(angle) * radiusZ * ring;
            float y = SampleY(terrain, x, z);

            GameObject tuft = new GameObject($"PondGrass_{i + 1}");
            tuft.transform.SetParent(grassRoot.transform);
            tuft.transform.position = new Vector3(x, y - 0.02f, z);
            tuft.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            float scale = 0.7f + (float)rng.NextDouble() * 0.65f;
            tuft.transform.localScale = new Vector3(scale, scale * (0.85f + (float)rng.NextDouble() * 0.35f), scale);

            tuft.AddComponent<MeshFilter>().sharedMesh = clumpMesh;
            MeshRenderer mr = tuft.AddComponent<MeshRenderer>();
            mr.sharedMaterial = grassMats[i % grassMats.Count];
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tuft.AddComponent<GrassSway>();

            renderers.Add(mr);
        }

        return renderers.ToArray();
    }

    // -------------------------------------------------------------------------
    // 6. LUMI – STYLIZED MAGICAL FOX COMPANION
    // -------------------------------------------------------------------------
    private static LumiCompanion BuildLumiFox(Terrain terrain, GameObject playerObj)
    {
        GameObject lumi = new GameObject("Lumi");
        Vector3 spawnPos = playerObj != null
            ? playerObj.transform.position + new Vector3(-1.7f, 0f, -1.3f)
            : new Vector3(45.2f, 0f, 33.0f);
        spawnPos.y = SampleY(terrain, spawnPos.x, spawnPos.z);
        lumi.transform.position = spawnPos;

        Material furOrange = CreateOrUpdateLitMaterial("Assets/Materials/LumiFurOrange.mat", new Color(0.94f, 0.44f, 0.14f), 0.25f, 0f);
        Material furCream = CreateOrUpdateLitMaterial("Assets/Materials/LumiFurCream.mat", new Color(0.98f, 0.94f, 0.86f), 0.25f, 0f);
        Material furDark = CreateOrUpdateLitMaterial("Assets/Materials/LumiFurDark.mat", new Color(0.14f, 0.11f, 0.10f), 0.35f, 0f);
        Material crystalMat = CreateOrUpdateEmissiveMaterial("Assets/Materials/LumiMagicGem.mat", new Color(0.2f, 0.95f, 1.0f), new Color(0.2f, 0.95f, 1.0f) * 2.2f);

        // Trigger collider for [E] Talk to Lumi
        SphereCollider talkCol = lumi.AddComponent<SphereCollider>();
        talkCol.isTrigger = true;
        talkCol.center = new Vector3(0f, 0.45f, 0f);
        talkCol.radius = 0.65f;

        GameObject bodyRoot = new GameObject("BodyRoot");
        bodyRoot.transform.SetParent(lumi.transform, false);

        // Torso
        CreatePart(PrimitiveType.Capsule, "Torso", bodyRoot.transform, new Vector3(0f, 0.36f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.36f, 0.40f, 0.34f), furOrange);
        // Fluffy Cream Chest Ruff
        CreatePart(PrimitiveType.Sphere, "ChestRuff", bodyRoot.transform, new Vector3(0f, 0.38f, 0.28f), Quaternion.identity, new Vector3(0.32f, 0.30f, 0.26f), furCream);
        // Collar
        CreatePart(PrimitiveType.Cylinder, "MagicCollar", bodyRoot.transform, new Vector3(0f, 0.48f, 0.26f), Quaternion.Euler(55f, 0f, 0f), new Vector3(0.24f, 0.04f, 0.24f), furDark);
        // Glowing Cyan Fox Gem on collar
        CreatePart(PrimitiveType.Sphere, "MagicGem", bodyRoot.transform, new Vector3(0f, 0.43f, 0.39f), Quaternion.identity, new Vector3(0.09f, 0.09f, 0.09f), crystalMat);

        // Head Pivot
        GameObject headPivot = new GameObject("HeadPivot");
        headPivot.transform.SetParent(bodyRoot.transform, false);
        headPivot.transform.localPosition = new Vector3(0f, 0.56f, 0.32f);

        CreatePart(PrimitiveType.Sphere, "Head", headPivot.transform, Vector3.zero, Quaternion.identity, new Vector3(0.34f, 0.30f, 0.34f), furOrange);
        CreatePart(PrimitiveType.Sphere, "CheekLeft", headPivot.transform, new Vector3(-0.12f, -0.04f, 0.06f), Quaternion.identity, new Vector3(0.16f, 0.14f, 0.16f), furCream);
        CreatePart(PrimitiveType.Sphere, "CheekRight", headPivot.transform, new Vector3(0.12f, -0.04f, 0.06f), Quaternion.identity, new Vector3(0.16f, 0.14f, 0.16f), furCream);
        // Snout + Nose
        CreatePart(PrimitiveType.Capsule, "Snout", headPivot.transform, new Vector3(0f, -0.04f, 0.20f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.13f, 0.12f, 0.11f), furCream);
        CreatePart(PrimitiveType.Sphere, "Nose", headPivot.transform, new Vector3(0f, -0.02f, 0.31f), Quaternion.identity, new Vector3(0.055f, 0.045f, 0.055f), furDark);
        // Eyes
        CreatePart(PrimitiveType.Sphere, "EyeLeft", headPivot.transform, new Vector3(-0.09f, 0.04f, 0.14f), Quaternion.identity, new Vector3(0.065f, 0.075f, 0.05f), furDark);
        CreatePart(PrimitiveType.Sphere, "EyeRight", headPivot.transform, new Vector3(0.09f, 0.04f, 0.14f), Quaternion.identity, new Vector3(0.065f, 0.075f, 0.05f), furDark);
        // Pointed Fox Ears
        CreatePart(PrimitiveType.Cube, "EarLeft", headPivot.transform, new Vector3(-0.12f, 0.19f, -0.02f), Quaternion.Euler(0f, 0f, 16f), new Vector3(0.09f, 0.20f, 0.06f), furOrange);
        CreatePart(PrimitiveType.Cube, "EarTipLeft", headPivot.transform, new Vector3(-0.145f, 0.27f, -0.02f), Quaternion.Euler(0f, 0f, 16f), new Vector3(0.06f, 0.07f, 0.05f), furDark);
        CreatePart(PrimitiveType.Cube, "EarRight", headPivot.transform, new Vector3(0.12f, 0.19f, -0.02f), Quaternion.Euler(0f, 0f, -16f), new Vector3(0.09f, 0.20f, 0.06f), furOrange);
        CreatePart(PrimitiveType.Cube, "EarTipRight", headPivot.transform, new Vector3(0.145f, 0.27f, -0.02f), Quaternion.Euler(0f, 0f, -16f), new Vector3(0.06f, 0.07f, 0.05f), furDark);

        // Fluffy Tail Pivot
        GameObject tailPivot = new GameObject("TailPivot");
        tailPivot.transform.SetParent(bodyRoot.transform, false);
        tailPivot.transform.localPosition = new Vector3(0f, 0.36f, -0.34f);
        CreatePart(PrimitiveType.Capsule, "TailBase", tailPivot.transform, new Vector3(0f, 0.08f, -0.22f), Quaternion.Euler(65f, 0f, 0f), new Vector3(0.20f, 0.28f, 0.20f), furOrange);
        CreatePart(PrimitiveType.Sphere, "TailTip", tailPivot.transform, new Vector3(0f, 0.18f, -0.44f), Quaternion.identity, new Vector3(0.18f, 0.18f, 0.22f), furCream);

        // 4 Legs
        Transform[] legs = new Transform[4];
        Vector3[] legPositions =
        {
            new Vector3(-0.11f, 0.26f, 0.20f),
            new Vector3( 0.11f, 0.26f, 0.20f),
            new Vector3(-0.11f, 0.26f, -0.20f),
            new Vector3( 0.11f, 0.26f, -0.20f)
        };
        for (int i = 0; i < 4; i++)
        {
            GameObject legPivot = new GameObject($"LegPivot_{i}");
            legPivot.transform.SetParent(bodyRoot.transform, false);
            legPivot.transform.localPosition = legPositions[i];
            CreatePart(PrimitiveType.Capsule, "LegMesh", legPivot.transform, new Vector3(0f, -0.12f, 0f), Quaternion.identity, new Vector3(0.09f, 0.14f, 0.09f), furOrange);
            CreatePart(PrimitiveType.Sphere, "Paw", legPivot.transform, new Vector3(0f, -0.23f, 0.02f), Quaternion.identity, new Vector3(0.095f, 0.06f, 0.11f), furDark);
            legs[i] = legPivot.transform;
        }

        // Magic Aura Particles around Lumi
        GameObject auraObj = new GameObject("LumiMagicAura");
        auraObj.transform.SetParent(lumi.transform, false);
        auraObj.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        ParticleSystem aura = auraObj.AddComponent<ParticleSystem>();
        ConfigureSparkleParticles(aura, new Color(0.35f, 0.95f, 1f, 0.85f), 0.45f, loop: true);

        LumiCompanion comp = lumi.AddComponent<LumiCompanion>();
        comp.playerTransform = playerObj != null ? playerObj.transform : null;
        comp.bodyRoot = bodyRoot.transform;
        comp.headPivot = headPivot.transform;
        comp.tailPivot = tailPivot.transform;
        comp.legs = legs;
        comp.magicAura = aura;

        PrefabUtility.SaveAsPrefabAssetAndConnect(lumi, "Assets/Prefabs/Lumi.prefab", InteractionMode.AutomatedAction);
        EditorUtility.SetDirty(lumi);
        return comp;
    }

    // -------------------------------------------------------------------------
    // 7. TIKO – FRIENDLY TURTLE NPC BY THE POND
    // -------------------------------------------------------------------------
    private static TikoNPC BuildTikoTurtle(Terrain terrain, Vector3 pos, Vector3 pondCenter, float waterSurfaceY)
    {
        pos.y = Mathf.Max(SampleY(terrain, pos.x, pos.z), waterSurfaceY + 0.05f);
        GameObject tiko = new GameObject("Tiko");
        tiko.transform.position = pos;
        Vector3 lookDir = (pondCenter - pos);
        lookDir.y = 0f;
        tiko.transform.rotation = Quaternion.LookRotation(-lookDir.normalized); // Facing toward approaching player

        SphereCollider col = tiko.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0f, 0.3f, 0f);
        col.radius = 0.9f;

        Material shellMat = CreateOrUpdateLitMaterial("Assets/Materials/TikoShell.mat", new Color(0.32f, 0.25f, 0.14f), 0.35f, 0f);
        Material rimMat = CreateOrUpdateLitMaterial("Assets/Materials/TikoRim.mat", new Color(0.55f, 0.48f, 0.24f), 0.25f, 0f);
        Material skinMat = CreateOrUpdateLitMaterial("Assets/Materials/TikoSkin.mat", new Color(0.28f, 0.66f, 0.30f), 0.25f, 0f);
        Material darkMat = CreateOrUpdateLitMaterial("Assets/Materials/TikoEyes.mat", new Color(0.08f, 0.08f, 0.08f), 0.6f, 0f);

        CreatePart(PrimitiveType.Sphere, "ShellDome", tiko.transform, new Vector3(0f, 0.28f, 0f), Quaternion.identity, new Vector3(0.75f, 0.45f, 0.90f), shellMat);
        CreatePart(PrimitiveType.Cylinder, "ShellRim", tiko.transform, new Vector3(0f, 0.16f, 0f), Quaternion.identity, new Vector3(0.84f, 0.06f, 0.98f), rimMat);

        GameObject headPivot = new GameObject("HeadPivot");
        headPivot.transform.SetParent(tiko.transform, false);
        headPivot.transform.localPosition = new Vector3(0f, 0.25f, 0.45f);
        CreatePart(PrimitiveType.Sphere, "Head", headPivot.transform, new Vector3(0f, 0.04f, 0.12f), Quaternion.identity, new Vector3(0.28f, 0.24f, 0.30f), skinMat);
        CreatePart(PrimitiveType.Sphere, "EyeL", headPivot.transform, new Vector3(-0.09f, 0.10f, 0.22f), Quaternion.identity, new Vector3(0.06f, 0.06f, 0.06f), darkMat);
        CreatePart(PrimitiveType.Sphere, "EyeR", headPivot.transform, new Vector3(0.09f, 0.10f, 0.22f), Quaternion.identity, new Vector3(0.06f, 0.06f, 0.06f), darkMat);

        // 4 Flippers
        CreatePart(PrimitiveType.Sphere, "FlipperFL", tiko.transform, new Vector3(-0.36f, 0.12f, 0.28f), Quaternion.Euler(0f, -25f, 0f), new Vector3(0.28f, 0.10f, 0.18f), skinMat);
        CreatePart(PrimitiveType.Sphere, "FlipperFR", tiko.transform, new Vector3(0.36f, 0.12f, 0.28f), Quaternion.Euler(0f, 25f, 0f), new Vector3(0.28f, 0.10f, 0.18f), skinMat);
        CreatePart(PrimitiveType.Sphere, "FlipperBL", tiko.transform, new Vector3(-0.34f, 0.12f, -0.28f), Quaternion.Euler(0f, 25f, 0f), new Vector3(0.24f, 0.10f, 0.16f), skinMat);
        CreatePart(PrimitiveType.Sphere, "FlipperBR", tiko.transform, new Vector3(0.34f, 0.12f, -0.28f), Quaternion.Euler(0f, -25f, 0f), new Vector3(0.24f, 0.10f, 0.16f), skinMat);

        GameObject happyObj = new GameObject("HappyHearts");
        happyObj.transform.SetParent(tiko.transform, false);
        happyObj.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        ParticleSystem ps = happyObj.AddComponent<ParticleSystem>();
        ConfigureSparkleParticles(ps, new Color(0.45f, 1.0f, 0.55f, 1f), 0.6f, loop: false);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        TikoNPC npc = tiko.AddComponent<TikoNPC>();
        npc.headTransform = headPivot.transform;
        npc.happyHearts = ps;

        PrefabUtility.SaveAsPrefabAssetAndConnect(tiko, "Assets/Prefabs/Tiko.prefab", InteractionMode.AutomatedAction);
        EditorUtility.SetDirty(tiko);
        return npc;
    }

    // -------------------------------------------------------------------------
    // 8. 6 WASTE ITEMS AROUND THE POND
    // -------------------------------------------------------------------------
    private static void BuildWasteItems(Terrain terrain, float waterSurfaceY)
    {
        GameObject wasteRoot = new GameObject("WasteItems");

        Material plasticBlue = CreateOrUpdateLitMaterial("Assets/Materials/WastePlasticBlue.mat", new Color(0.22f, 0.68f, 0.96f), 0.75f, 0.1f);
        Material plasticRed = CreateOrUpdateLitMaterial("Assets/Materials/WastePlasticRed.mat", new Color(0.92f, 0.25f, 0.25f), 0.65f, 0.1f);
        Material paperWhite = CreateOrUpdateLitMaterial("Assets/Materials/WastePaper.mat", new Color(0.92f, 0.90f, 0.82f), 0.1f, 0f);
        Material cardboard = CreateOrUpdateLitMaterial("Assets/Materials/WasteCardboard.mat", new Color(0.68f, 0.48f, 0.28f), 0.1f, 0f);
        Material appleMat = CreateOrUpdateLitMaterial("Assets/Materials/WasteOrganicRed.mat", new Color(0.82f, 0.22f, 0.18f), 0.3f, 0f);
        Material bananaMat = CreateOrUpdateLitMaterial("Assets/Materials/WasteOrganicYellow.mat", new Color(0.95f, 0.82f, 0.18f), 0.35f, 0f);

        var items = new (string name, WasteType type, Vector2 xz, Material mat, PrimitiveType shape, Vector3 scale)[]
        {
            ("Plastic Bottle", WasteType.Plastic, new Vector2(29.5f, 22.0f), plasticBlue, PrimitiveType.Cylinder, new Vector3(0.24f, 0.34f, 0.24f)),
            ("Plastic Cup",    WasteType.Plastic, new Vector2(26.2f, 30.2f), plasticRed,  PrimitiveType.Cylinder, new Vector3(0.28f, 0.22f, 0.28f)),
            ("Newspaper Roll", WasteType.Paper,   new Vector2(21.8f, 30.5f), paperWhite,  PrimitiveType.Cylinder, new Vector3(0.18f, 0.36f, 0.18f)),
            ("Cardboard Box",  WasteType.Paper,   new Vector2(18.8f, 25.5f), cardboard,   PrimitiveType.Cube,     new Vector3(0.45f, 0.35f, 0.45f)),
            ("Apple Core",     WasteType.Organic, new Vector2(20.0f, 18.6f), appleMat,    PrimitiveType.Sphere,   new Vector3(0.32f, 0.36f, 0.32f)),
            ("Banana Peel",    WasteType.Organic, new Vector2(27.6f, 18.2f), bananaMat,   PrimitiveType.Capsule,  new Vector3(0.24f, 0.30f, 0.24f))
        };

        foreach (var it in items)
        {
            GameObject go = new GameObject(it.name);
            go.transform.SetParent(wasteRoot.transform);
            float y = Mathf.Max(SampleY(terrain, it.xz.x, it.xz.y), waterSurfaceY) + 0.25f;
            go.transform.position = new Vector3(it.xz.x, y, it.xz.y);

            SphereCollider trigger = go.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.75f;

            GameObject mesh = GameObject.CreatePrimitive(it.shape);
            mesh.name = "Model";
            mesh.transform.SetParent(go.transform, false);
            mesh.transform.localScale = it.scale;
            if (it.shape == PrimitiveType.Cylinder)
                mesh.transform.localRotation = Quaternion.Euler(20f, 0f, 35f);
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.GetComponent<MeshRenderer>().sharedMaterial = it.mat;

            // Add bottle cap detail on Plastic Bottle
            if (it.name == "Plastic Bottle")
            {
                CreatePart(PrimitiveType.Cylinder, "Cap", mesh.transform, new Vector3(0f, 1.15f, 0f), Quaternion.identity, new Vector3(0.45f, 0.25f, 0.45f), plasticRed);
            }

            WasteItem wi = go.AddComponent<WasteItem>();
            wi.itemName = it.name;
            wi.wasteType = it.type;
        }
    }

    // -------------------------------------------------------------------------
    // 9. 3 COLOR-CODED SORTING BINS
    // -------------------------------------------------------------------------
    private static void BuildSortingBins(Terrain terrain)
    {
        GameObject binsRoot = new GameObject("SortingBins");
        TMP_FontAsset font = LoadDefaultTMPFont();

        var bins = new (string label, WasteType type, Vector2 xz, Color color)[]
        {
            ("PLASTIC", WasteType.Plastic, new Vector2(33.5f, 20.5f), new Color(0.18f, 0.56f, 0.94f)),
            ("PAPER",   WasteType.Paper,   new Vector2(35.3f, 22.1f), new Color(0.95f, 0.76f, 0.18f)),
            ("ORGANIC", WasteType.Organic, new Vector2(37.1f, 23.7f), new Color(0.24f, 0.75f, 0.32f))
        };

        Material lidMat = CreateOrUpdateLitMaterial("Assets/Materials/BinLidMat.mat", new Color(0.22f, 0.22f, 0.24f), 0.3f, 0.2f);

        foreach (var b in bins)
        {
            GameObject binObj = new GameObject($"{b.label} Bin");
            binObj.transform.SetParent(binsRoot.transform);
            float y = SampleY(terrain, b.xz.x, b.xz.y);
            binObj.transform.position = new Vector3(b.xz.x, y, b.xz.y);
            binObj.transform.rotation = Quaternion.Euler(0f, -45f, 0f);

            BoxCollider col = binObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.6f, 0f);
            col.size = new Vector3(0.9f, 1.2f, 0.9f);

            Material bodyMat = CreateOrUpdateLitMaterial($"Assets/Materials/Bin_{b.label}.mat", b.color, 0.35f, 0.05f);
            CreatePart(PrimitiveType.Cylinder, "Body", binObj.transform, new Vector3(0f, 0.55f, 0f), Quaternion.identity, new Vector3(0.85f, 0.55f, 0.85f), bodyMat);
            CreatePart(PrimitiveType.Cylinder, "Rim", binObj.transform, new Vector3(0f, 1.12f, 0f), Quaternion.identity, new Vector3(0.95f, 0.08f, 0.95f), lidMat);

            // Floating 3D Label so children clearly know which bin is which
            GameObject labelObj = new GameObject("Label");
            labelObj.transform.SetParent(binObj.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            TextMeshPro tmp = labelObj.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = b.label;
            tmp.fontSize = 3.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(3f, 1f);

            GameObject burstObj = new GameObject("SortBurst");
            burstObj.transform.SetParent(binObj.transform, false);
            burstObj.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            ParticleSystem burst = burstObj.AddComponent<ParticleSystem>();
            ConfigureSparkleParticles(burst, b.color, 0.45f, loop: false);
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            SortingBin sb = binObj.AddComponent<SortingBin>();
            sb.acceptedType = b.type;
            sb.binLabel = $"{b.label} Bin";
            sb.sortBurst = burst;
        }
    }

    // -------------------------------------------------------------------------
    // 10. FOREST GATE + HEART TREE TEASER & MAGIC CRYSTALS
    // -------------------------------------------------------------------------
    private static ForestGate BuildForestGate(Terrain terrain)
    {
        Vector3 gatePos = new Vector3(16.2f, 0f, 30.8f);
        gatePos.y = SampleY(terrain, gatePos.x, gatePos.z);

        GameObject root = new GameObject("ForestGateRoot");
        root.transform.position = gatePos;
        root.transform.rotation = Quaternion.Euler(0f, -55f, 0f);

        Material woodMat = CreateOrUpdateLitMaterial("Assets/Materials/GateWoodMat.mat", new Color(0.38f, 0.24f, 0.12f), 0.2f, 0f);
        Material barrierMat = CreateOrUpdateEmissiveMaterial("Assets/Materials/GateBarrierMat.mat", new Color(0.3f, 0.85f, 0.9f, 0.45f), new Color(0.2f, 0.7f, 0.85f) * 1.4f, transparent: true);

        // Pillars & Arch
        CreatePart(PrimitiveType.Cube, "LeftPillar", root.transform, new Vector3(-1.8f, 1.6f, 0f), Quaternion.identity, new Vector3(0.45f, 3.2f, 0.45f), woodMat, keepCollider: true);
        CreatePart(PrimitiveType.Cube, "RightPillar", root.transform, new Vector3(1.8f, 1.6f, 0f), Quaternion.identity, new Vector3(0.45f, 3.2f, 0.45f), woodMat, keepCollider: true);
        CreatePart(PrimitiveType.Cube, "TopArch", root.transform, new Vector3(0f, 3.25f, 0f), Quaternion.identity, new Vector3(4.3f, 0.45f, 0.55f), woodMat, keepCollider: true);

        // Swinging Gate Doors
        GameObject leftPivot = new GameObject("LeftDoorPivot");
        leftPivot.transform.SetParent(root.transform, false);
        leftPivot.transform.localPosition = new Vector3(-1.55f, 0f, 0f);
        CreatePart(PrimitiveType.Cube, "LeftDoorLeaf", leftPivot.transform, new Vector3(0.75f, 1.2f, 0f), Quaternion.identity, new Vector3(1.5f, 2.3f, 0.18f), woodMat);

        GameObject rightPivot = new GameObject("RightDoorPivot");
        rightPivot.transform.SetParent(root.transform, false);
        rightPivot.transform.localPosition = new Vector3(1.55f, 0f, 0f);
        CreatePart(PrimitiveType.Cube, "RightDoorLeaf", rightPivot.transform, new Vector3(-0.75f, 1.2f, 0f), Quaternion.identity, new Vector3(1.5f, 2.3f, 0.18f), woodMat);

        GameObject barrier = CreatePart(PrimitiveType.Cube, "MagicBarrier", root.transform, new Vector3(0f, 1.5f, 0f), Quaternion.identity, new Vector3(3.1f, 2.8f, 0.12f), barrierMat);

        BoxCollider blockCol = root.AddComponent<BoxCollider>();
        blockCol.center = new Vector3(0f, 1.5f, 0f);
        blockCol.size = new Vector3(3.3f, 3.0f, 0.5f);

        ForestGate fg = root.AddComponent<ForestGate>();
        fg.leftDoor = leftPivot.transform;
        fg.rightDoor = rightPivot.transform;
        fg.magicBarrier = barrier;
        fg.blockingCollider = blockCol;
        return fg;
    }

    private static GameObject BuildHeartTreeAndCrystals(Terrain terrain)
    {
        GameObject area = new GameObject("HeartTreeArea");
        Vector3 treePos = new Vector3(10.5f, 0f, 34.0f);
        treePos.y = SampleY(terrain, treePos.x, treePos.z);

        GameObject greatTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Realistic Tree/Prefabs/URP/Ash/The Great Ash Tree.prefab");
        if (greatTreePrefab != null)
        {
            GameObject heartTree = (GameObject)PrefabUtility.InstantiatePrefab(greatTreePrefab);
            heartTree.name = "HeartTree_Preview";
            heartTree.transform.SetParent(area.transform, true);
            heartTree.transform.position = treePos;
            heartTree.transform.localScale = Vector3.one * 0.85f;
        }

        GameObject treeLightObj = new GameObject("HeartTreeGlow");
        treeLightObj.transform.SetParent(area.transform, false);
        treeLightObj.transform.position = treePos + Vector3.up * 3.5f;
        Light hl = treeLightObj.AddComponent<Light>();
        hl.type = LightType.Point;
        hl.color = new Color(1.0f, 0.85f, 0.35f);
        hl.range = 12f;
        hl.intensity = 2.5f;

        // Reward Magic Crystals unlocked when Pond is Restored
        GameObject crystalsRoot = new GameObject("RewardCrystalsRoot");
        Material crystalMat = CreateOrUpdateEmissiveMaterial("Assets/Materials/MagicCrystalMat.mat", new Color(0.25f, 0.92f, 1.0f), new Color(0.25f, 0.92f, 1.0f) * 2.0f);

        Vector2[] crystalSpots =
        {
            new Vector2(14.5f, 31.8f),
            new Vector2(12.8f, 32.8f),
            new Vector2(11.6f, 31.5f)
        };

        for (int i = 0; i < crystalSpots.Length; i++)
        {
            GameObject crystal = new GameObject($"MagicCrystal_{i + 1}");
            crystal.transform.SetParent(crystalsRoot.transform);
            float cy = SampleY(terrain, crystalSpots[i].x, crystalSpots[i].y) + 0.9f;
            crystal.transform.position = new Vector3(crystalSpots[i].x, cy, crystalSpots[i].y);

            SphereCollider col = crystal.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.8f;

            CreatePart(PrimitiveType.Cube, "CrystalCore", crystal.transform, Vector3.zero, Quaternion.Euler(45f, 0f, 45f), new Vector3(0.4f, 0.65f, 0.4f), crystalMat);
            crystal.AddComponent<MagicCrystal>();
        }

        return crystalsRoot;
    }

    // -------------------------------------------------------------------------
    // 11. AUDIO FEEDBACK MANAGER, HUD CANVAS & GAME MANAGER
    // -------------------------------------------------------------------------
    private static AudioFeedbackManager BuildAudioManager()
    {
        GameObject go = new GameObject("AudioFeedbackManager");

        AudioSource sfx = go.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        AudioSource music = go.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = true;
        music.volume = 0.22f;
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/echobrainz-upbeat-indie-rock-624221.mp3");

        AudioSource ambience = go.AddComponent<AudioSource>();
        ambience.loop = true;
        ambience.playOnAwake = true;
        ambience.volume = 0.16f;
        ambience.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_pond_ambience.wav");

        AudioFeedbackManager mgr = go.AddComponent<AudioFeedbackManager>();
        mgr.sfxSource = sfx;
        mgr.musicSource = music;
        mgr.ambienceSource = ambience;
        mgr.pickupClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_pickup.wav");
        mgr.successClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_success.wav");
        mgr.hintClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hint.wav");
        mgr.rewardClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_reward.wav");
        mgr.unlockClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_unlock.wav");
        mgr.dialogueClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/button_click.wav");

        return mgr;
    }

    private static WhisperWoodsHUD BuildHUD()
    {
        TMP_FontAsset font = LoadDefaultTMPFont();

        GameObject canvasObj = new GameObject("WhisperWoodsHUD");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        WhisperWoodsHUD hud = canvasObj.AddComponent<WhisperWoodsHUD>();

        // Ensure EventSystem exists in Level1 so Pause UI buttons are clickable!
        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // --- TOP-LEFT STATS PANEL ---
        GameObject statsPanel = CreateUIPanel("StatsPanel", canvasObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(390f, 155f), new Color(0.10f, 0.16f, 0.12f, 0.85f));

        TMP_Text healthTxt = CreateUIText("HealthText", statsPanel.transform, font, "Forest Health: 25%", 22, new Vector2(18f, -18f), new Vector2(350f, 32f), TextAlignmentOptions.Left, Color.white);
        Slider healthSlider = CreateUIHealthBar(statsPanel.transform, new Vector2(18f, -54f), new Vector2(350f, 22f), out Image fillImg);
        TMP_Text xpTxt = CreateUIText("XPText", statsPanel.transform, font, "XP: 0", 22, new Vector2(18f, -92f), new Vector2(160f, 32f), TextAlignmentOptions.Left, new Color(1f, 0.88f, 0.35f));
        TMP_Text crystalsTxt = CreateUIText("CrystalsText", statsPanel.transform, font, "Crystals: 0", 22, new Vector2(190f, -92f), new Vector2(180f, 32f), TextAlignmentOptions.Left, new Color(0.45f, 0.94f, 1f));

        hud.forestHealthText = healthTxt;
        hud.forestHealthSlider = healthSlider;
        hud.forestHealthFill = fillImg;
        hud.xpText = xpTxt;
        hud.crystalsText = crystalsTxt;

        // --- HELD ITEM BADGE ---
        GameObject heldPanel = CreateUIPanel("HeldItemPanel", canvasObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -195f), new Vector2(390f, 54f), new Color(0.14f, 0.22f, 0.28f, 0.92f));
        GameObject badgeObj = CreateUIPanel("HeldBadge", heldPanel.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(24f, 24f), Color.cyan);
        badgeObj.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
        TMP_Text heldTxt = CreateUIText("HeldItemText", heldPanel.transform, font, "Carrying: None", 20, new Vector2(50f, -12f), new Vector2(325f, 32f), TextAlignmentOptions.Left, Color.white);
        hud.heldItemPanel = heldPanel;
        hud.heldItemBadge = badgeObj.GetComponent<Image>();
        hud.heldItemText = heldTxt;

        // --- TOP-RIGHT MISSION OBJECTIVE PANEL ---
        GameObject objPanel = CreateUIPanel("ObjectivePanel", canvasObj.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(500f, 125f), new Color(0.10f, 0.16f, 0.12f, 0.85f));
        CreateUIText("ObjHeader", objPanel.transform, font, "MISSION OBJECTIVE", 18, new Vector2(18f, -14f), new Vector2(460f, 26f), TextAlignmentOptions.Left, new Color(0.55f, 0.95f, 0.62f));
        TMP_Text objTxt = CreateUIText("ObjBody", objPanel.transform, font, "Investigate the Polluted Pond!", 21, new Vector2(18f, -44f), new Vector2(464f, 68f), TextAlignmentOptions.TopLeft, Color.white);
        hud.objectiveText = objTxt;

        // --- CONTROLS HINT BAR (Bottom-Right) ---
        GameObject ctrlPanel = CreateUIPanel("ControlsPanel", canvasObj.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(430f, 44f), new Color(0.08f, 0.10f, 0.10f, 0.72f));
        CreateUIText("ControlsText", ctrlPanel.transform, font, "WASD: Move | Shift: Run | E: Interact | H: Lumi Hint | Esc: Pause", 15, new Vector2(12f, -10f), new Vector2(406f, 26f), TextAlignmentOptions.Center, new Color(0.9f, 0.9f, 0.9f));

        // --- INTERACTION PROMPT (Bottom-Center above dialogue) ---
        GameObject promptObj = CreateUIPanel("InteractionPrompt", canvasObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 185f), new Vector2(440f, 52f), new Color(0.15f, 0.35f, 0.22f, 0.94f));
        promptObj.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        TMP_Text promptTxt = CreateUIText("PromptText", promptObj.transform, font, "[E] Interact", 24, Vector2.zero, new Vector2(420f, 44f), TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.72f), centeredAnchor: true);
        hud.interactionPromptObj = promptObj;
        hud.interactionPromptText = promptTxt;

        // --- DIALOGUE BOX (Bottom-Center) ---
        GameObject dlgPanel = CreateUIPanel("DialoguePanel", canvasObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(880f, 130f), new Color(0.12f, 0.09f, 0.06f, 0.93f));
        dlgPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        GameObject speakerBadge = CreateUIPanel("SpeakerBadge", dlgPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(160f, 34f), new Color(0.95f, 0.52f, 0.16f));
        TMP_Text speakerName = CreateUIText("SpeakerName", speakerBadge.transform, font, "Lumi", 21, Vector2.zero, new Vector2(150f, 30f), TextAlignmentOptions.Center, Color.white, centeredAnchor: true);
        TMP_Text dlgBody = CreateUIText("DialogueBody", dlgPanel.transform, font, "...", 23, new Vector2(22f, -54f), new Vector2(836f, 66f), TextAlignmentOptions.TopLeft, new Color(0.98f, 0.96f, 0.90f));
        hud.dialoguePanel = dlgPanel;
        hud.speakerBadge = speakerBadge.GetComponent<Image>();
        hud.speakerNameText = speakerName;
        hud.dialogueBodyText = dlgBody;

        // --- RESTORATION CELEBRATION BANNER ---
        GameObject banner = CreateUIPanel("CelebrationBanner", canvasObj.transform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(720f, 110f), new Color(0.14f, 0.45f, 0.25f, 0.95f));
        banner.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        CreateUIText("BannerTitle", banner.transform, font, "POND RESTORED! (+100 XP, +3 Magic Crystals)\nThe Forest Gate to the Heart Tree is now OPEN!", 26, Vector2.zero, new Vector2(690f, 96f), TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.55f), centeredAnchor: true);
        hud.celebrationBanner = banner;

        // --- PAUSE MENU PANEL ---
        GameObject pausePanel = CreateUIPanel("PausePanel", canvasObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 340f), new Color(0.10f, 0.15f, 0.11f, 0.96f));
        pausePanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        CreateUIText("PauseTitle", pausePanel.transform, font, "GAME PAUSED", 34, new Vector2(0f, 115f), new Vector2(360f, 50f), TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.4f), centeredAnchor: true);
        CreateUIButton("ResumeButton", pausePanel.transform, font, "Resume", new Vector2(0f, 35f), new Color(0.22f, 0.62f, 0.30f));
        CreateUIButton("RestartButton", pausePanel.transform, font, "Restart Pond", new Vector2(0f, -35f), new Color(0.75f, 0.55f, 0.18f));
        CreateUIButton("MenuButton", pausePanel.transform, font, "Main Menu", new Vector2(0f, -105f), new Color(0.68f, 0.26f, 0.22f));
        hud.pausePanel = pausePanel;

        // Hide runtime-only popups in Edit Mode so Scene/Game view stays clean
        heldPanel.SetActive(false);
        promptObj.SetActive(false);
        dlgPanel.SetActive(false);
        banner.SetActive(false);
        pausePanel.SetActive(false);

        return hud;
    }

    private static void BuildGameManager(PondEnvironment pond, LumiCompanion lumi, TikoNPC tiko, ForestGate gate, WhisperWoodsHUD hud, GameObject crystalsRoot)
    {
        GameObject mgrRoot = new GameObject("WhisperWoodsManagers");
        GameManager gm = mgrRoot.AddComponent<GameManager>();
        gm.pondEnvironment = pond;
        gm.lumi = lumi;
        gm.tiko = tiko;
        gm.forestGate = gate;
        gm.hud = hud;
        gm.rewardCrystalsRoot = crystalsRoot;
        gm.totalWasteItems = 6;
    }

    private static void WirePauseButtons(WhisperWoodsHUD hud)
    {
        if (hud == null || hud.pausePanel == null) return;
        GameManager gm = Object.FindAnyObjectByType<GameManager>();
        if (gm == null) return;

        Transform p = hud.pausePanel.transform;
        Button resumeBtn = p.Find("ResumeButton")?.GetComponent<Button>();
        Button restartBtn = p.Find("RestartButton")?.GetComponent<Button>();
        Button menuBtn = p.Find("MenuButton")?.GetComponent<Button>();

        if (resumeBtn != null) UnityEditor.Events.UnityEventTools.AddPersistentListener(resumeBtn.onClick, gm.ResumeGame);
        if (restartBtn != null) UnityEditor.Events.UnityEventTools.AddPersistentListener(restartBtn.onClick, gm.RestartLevel);
        if (menuBtn != null) UnityEditor.Events.UnityEventTools.AddPersistentListener(menuBtn.onClick, gm.ReturnToMainMenu);
    }

    // =========================================================================
    // PROCEDURAL MESHES, MATERIALS, TEXTURES & AUDIO HELPERS
    // =========================================================================

    private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat, bool keepCollider = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        if (!keepCollider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static Material CreateOrUpdateLitMaterial(string path, Color color, float smoothness, float metallic)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null)
        {
            mat = new Material(s);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = s;
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateEmissiveMaterial(string path, Color baseCol, Color emissiveCol, bool transparent = false)
    {
        Material mat = CreateOrUpdateLitMaterial(path, baseCol, 0.75f, 0.1f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emissiveCol);
        if (transparent)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateAlphaClipGrassMaterial(string path, Texture2D tex)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null)
        {
            mat = new Material(s);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = s;
        }

        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", new Color(0.62f, 0.62f, 0.42f, 1f));
        mat.SetFloat("_AlphaClip", 1f);
        mat.SetFloat("_Cutoff", 0.38f);
        mat.SetFloat("_Cull", 0f); // Double-sided blades
        mat.SetFloat("_Smoothness", 0.1f);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Mesh CreateOrLoadWaterDiskMesh(string assetPath, float rx, float rz, int segs, int rings)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null) AssetDatabase.DeleteAsset(assetPath);

        Mesh m = new Mesh { name = "PondWaterMesh" };
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        verts.Add(Vector3.zero);
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int r = 1; r <= rings; r++)
        {
            float t = (float)r / rings;
            for (int s = 0; s < segs; s++)
            {
                float a = (float)s / segs * Mathf.PI * 2f;
                float organic = 1f + 0.08f * Mathf.Sin(a * 3f) + 0.05f * Mathf.Cos(a * 5f);
                float x = Mathf.Cos(a) * rx * t * organic;
                float z = Mathf.Sin(a) * rz * t * organic;
                verts.Add(new Vector3(x, 0f, z));
                uvs.Add(new Vector2(0.5f + x / (rx * 2.2f), 0.5f + z / (rz * 2.2f)));
            }
        }

        for (int s = 0; s < segs; s++)
        {
            int next = (s + 1) % segs;
            tris.Add(0);
            tris.Add(1 + next);
            tris.Add(1 + s);
        }

        for (int r = 1; r < rings; r++)
        {
            int innerStart = 1 + (r - 1) * segs;
            int outerStart = 1 + r * segs;
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                tris.Add(innerStart + s);
                tris.Add(innerStart + next);
                tris.Add(outerStart + next);

                tris.Add(innerStart + s);
                tris.Add(outerStart + next);
                tris.Add(outerStart + s);
            }
        }

        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, assetPath);
        return m;
    }

    private static Mesh CreateOrLoadPondBedMesh(string assetPath, float rx, float rz, int segs, int rings, float depth)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null) AssetDatabase.DeleteAsset(assetPath);

        Mesh m = new Mesh { name = "PondBedMesh" };
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        verts.Add(new Vector3(0f, -depth, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int r = 1; r <= rings; r++)
        {
            float t = (float)r / rings;
            float y = -depth * (1f - t * t) - 0.06f;
            for (int s = 0; s < segs; s++)
            {
                float a = (float)s / segs * Mathf.PI * 2f;
                float organic = 1f + 0.08f * Mathf.Sin(a * 3f) + 0.05f * Mathf.Cos(a * 5f);
                float x = Mathf.Cos(a) * rx * t * organic;
                float z = Mathf.Sin(a) * rz * t * organic;
                verts.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(0.5f + x / (rx * 2f), 0.5f + z / (rz * 2f)));
            }
        }

        for (int s = 0; s < segs; s++)
        {
            int next = (s + 1) % segs;
            tris.Add(0);
            tris.Add(1 + next);
            tris.Add(1 + s);
        }

        for (int r = 1; r < rings; r++)
        {
            int innerStart = 1 + (r - 1) * segs;
            int outerStart = 1 + r * segs;
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                tris.Add(innerStart + s);
                tris.Add(innerStart + next);
                tris.Add(outerStart + next);
                tris.Add(innerStart + s);
                tris.Add(outerStart + next);
                tris.Add(outerStart + s);
            }
        }

        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, assetPath);
        return m;
    }

    private static Mesh CreateOrLoadShoreRimMesh(string assetPath, float inRx, float inRz, float outRx, float outRz, int segs, Terrain terrain, Vector3 center, float waterSurfaceY)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null) AssetDatabase.DeleteAsset(assetPath);

        Mesh m = new Mesh { name = "PondShoreRimMesh" };
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int s = 0; s < segs; s++)
        {
            float a = (float)s / segs * Mathf.PI * 2f;
            float organic = 1f + 0.08f * Mathf.Sin(a * 3f) + 0.05f * Mathf.Cos(a * 5f);

            float ix = Mathf.Cos(a) * inRx * organic;
            float iz = Mathf.Sin(a) * inRz * organic;
            float ox = Mathf.Cos(a) * outRx * organic;
            float oz = Mathf.Sin(a) * outRz * organic;

            float mx = (ix + ox) * 0.5f;
            float mz = (iz + oz) * 0.5f;
            float outerTerrY = SampleY(terrain, center.x + ox, center.z + oz) - (waterSurfaceY - 0.08f) - 0.05f;

            verts.Add(new Vector3(ix, -0.15f, iz));
            verts.Add(new Vector3(mx, 0.14f, mz));
            verts.Add(new Vector3(ox, outerTerrY, oz));

            float u = (float)s / segs;
            uvs.Add(new Vector2(u, 0f));
            uvs.Add(new Vector2(u, 0.5f));
            uvs.Add(new Vector2(u, 1f));
        }

        for (int s = 0; s < segs; s++)
        {
            int next = (s + 1) % segs;
            int i0 = s * 3;
            int n0 = next * 3;

            tris.Add(i0); tris.Add(n0); tris.Add(n0 + 1);
            tris.Add(i0); tris.Add(n0 + 1); tris.Add(i0 + 1);

            tris.Add(i0 + 1); tris.Add(n0 + 1); tris.Add(n0 + 2);
            tris.Add(i0 + 1); tris.Add(n0 + 2); tris.Add(i0 + 2);
        }

        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, assetPath);
        return m;
    }

    private static Mesh CreateOrLoadStoneMesh(string assetPath, int seed, float flatness)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null) AssetDatabase.DeleteAsset(assetPath);

        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
        Mesh m = Object.Instantiate(src);
        m.name = Path.GetFileNameWithoutExtension(assetPath);
        Object.DestroyImmediate(temp);

        Vector3[] v = m.vertices;
        float ox = seed * 1.37f;
        float oy = seed * 2.13f;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i];
            float n1 = Mathf.PerlinNoise(p.x * 2.2f + ox, p.z * 2.2f + oy);
            float n2 = Mathf.PerlinNoise(p.y * 2.8f + oy, p.x * 2.1f + ox);
            float disp = 0.78f + (n1 * 0.35f + n2 * 0.25f);
            p *= disp;
            p.y *= flatness;
            v[i] = p;
        }

        m.vertices = v;
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, assetPath);
        return m;
    }

    private static Mesh CreateOrLoadGrassClumpMesh(string assetPath)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null) AssetDatabase.DeleteAsset(assetPath);

        Mesh m = new Mesh { name = "GrassClumpMesh" };
        // Three intersecting double-sided quads at 0, 60, 120 degrees for lush 3D grass volume
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        float w = 0.55f;
        float h = 0.85f;
        for (int i = 0; i < 3; i++)
        {
            float ang = i * 60f * Mathf.Deg2Rad;
            Vector3 right = new Vector3(Mathf.Cos(ang) * w, 0f, Mathf.Sin(ang) * w);
            int start = verts.Count;

            verts.Add(-right);
            verts.Add(right);
            verts.Add(right + Vector3.up * h);
            verts.Add(-right + Vector3.up * h);

            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(0f, 1f));

            tris.Add(start + 0); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start + 0); tris.Add(start + 2); tris.Add(start + 3);
        }

        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, assetPath);
        return m;
    }

    private static Texture2D GenerateWaterFoamNoiseTexture(string path)
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size * 6f;
                float v = (float)y / size * 6f;
                float n = Mathf.PerlinNoise(u, v) * 0.65f + Mathf.PerlinNoise(u * 2.3f, v * 2.3f) * 0.35f;
                float val = Mathf.Clamp01((n - 0.35f) * 2.2f);
                tex.SetPixel(x, y, new Color(val, val, val, 1f));
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void ConfigureSparkleParticles(ParticleSystem ps, Color col, float radius, bool loop)
    {
        var main = ps.main;
        main.loop = loop;
        main.playOnAwake = loop;
        main.duration = 2.0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startColor = col;

        var emission = ps.emission;
        emission.rateOverTime = loop ? 10f : 32f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        Material pMat = CreateOrUpdateEmissiveMaterial("Assets/Materials/SparkleParticleMat.mat", col, col * 1.8f, transparent: true);
        renderer.sharedMaterial = pMat;
    }

    // -------------------------------------------------------------------------
    // UI FACTORY HELPERS
    // -------------------------------------------------------------------------
    private static TMP_FontAsset LoadDefaultTMPFont()
    {
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    }

    private static GameObject CreateUIPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = anchorMin;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    private static TMP_Text CreateUIText(string name, Transform parent, TMP_FontAsset font, string text, float size, Vector2 pos, Vector2 boxSize, TextAlignmentOptions align, Color color, bool centeredAnchor = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        if (centeredAnchor)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
        }
        else
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
        }
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        return tmp;
    }

    private static Slider CreateUIHealthBar(Transform parent, Vector2 pos, Vector2 size, out Image fillImage)
    {
        GameObject sliderObj = new GameObject("ForestHealthSlider");
        sliderObj.transform.SetParent(parent, false);
        RectTransform rt = sliderObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.interactable = false;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.25f;

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRt = bg.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.sizeDelta = Vector2.zero;
        bg.AddComponent<Image>().color = new Color(0.18f, 0.18f, 0.18f, 0.9f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one; faRt.sizeDelta = new Vector2(-4f, -4f);

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fRt = fill.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one; fRt.sizeDelta = Vector2.zero;
        fillImage = fill.AddComponent<Image>();
        fillImage.color = new Color(0.75f, 0.52f, 0.18f, 1f);

        slider.fillRect = fRt;
        return slider;
    }

    private static Button CreateUIButton(string name, Transform parent, TMP_FontAsset font, string label, Vector2 pos, Color bgColor)
    {
        GameObject go = CreateUIPanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(240f, 52f), bgColor);
        go.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        Button btn = go.AddComponent<Button>();
        CreateUIText("Text", go.transform, font, label, 22, Vector2.zero, new Vector2(220f, 44f), TextAlignmentOptions.Center, Color.white, centeredAnchor: true);
        return btn;
    }

    // -------------------------------------------------------------------------
    // PROCEDURAL WAV SFX GENERATOR
    // -------------------------------------------------------------------------
    private static void GenerateAllAudioClips()
    {
        CreateToneWav("Assets/Audio/sfx_pickup.wav", 520f, 780f, 0.14f, 0.35f);
        CreateChordWav("Assets/Audio/sfx_success.wav", new float[] { 523.25f, 659.25f, 783.99f }, 0.32f, 0.35f);
        CreateToneWav("Assets/Audio/sfx_hint.wav", 330f, 260f, 0.18f, 0.25f);
        CreateChordWav("Assets/Audio/sfx_reward.wav", new float[] { 659.25f, 783.99f, 1046.5f }, 0.40f, 0.35f);
        CreateChordWav("Assets/Audio/sfx_unlock.wav", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.65f, 0.38f);
        CreateWaterAmbienceWav("Assets/Audio/sfx_pond_ambience.wav", 2.0f, 0.12f);
        AssetDatabase.Refresh();
    }

    private static void CreateToneWav(string path, float fStart, float fEnd, float duration, float amp)
    {
        if (File.Exists(path)) return;
        int sr = 44100;
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(fStart, fEnd, t);
            float env = Mathf.Sin(t * Mathf.PI);
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * ((float)i / sr)) * amp * env;
        }
        WriteWavFile(path, data, sr);
    }

    private static void CreateChordWav(string path, float[] freqs, float duration, float amp)
    {
        if (File.Exists(path)) return;
        int sr = 44100;
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = (1f - t) * Mathf.Min(1f, t * 15f);
            float sum = 0f;
            for (int f = 0; f < freqs.Length; f++)
            {
                float delay = f * 0.15f;
                if (t >= delay)
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * ((float)i / sr));
            }
            data[i] = (sum / freqs.Length) * amp * env;
        }
        WriteWavFile(path, data, sr);
    }

    private static void CreateWaterAmbienceWav(string path, float duration, float amp)
    {
        if (File.Exists(path)) return;
        int sr = 22050;
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        System.Random rng = new System.Random(1234);
        float lp = 0f;
        for (int i = 0; i < samples; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = lp * 0.92f + white * 0.08f;
            float wave = 0.6f + 0.4f * Mathf.Sin((float)i / samples * Mathf.PI * 2f);
            data[i] = lp * amp * wave;
        }
        WriteWavFile(path, data, sr);
    }

    private static void WriteWavFile(string path, float[] samples, int sampleRate)
    {
        using (var fs = new FileStream(path, FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            int byteCount = samples.Length * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + byteCount);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(byteCount);
            for (int i = 0; i < samples.Length; i++)
            {
                short val = (short)Mathf.Clamp(samples[i] * 32767f, -32767f, 32767f);
                bw.Write(val);
            }
        }
    }
}
