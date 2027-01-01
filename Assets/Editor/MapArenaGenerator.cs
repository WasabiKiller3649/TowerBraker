using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// PolygonFantasyKingdomを参照して円形アリーナを生成する。
/// <para>旧経路(接尾辞なし)は既存アセットを再利用するだけで上書きしない。V2経路は接尾辞付きのファイルだけを作成・更新する。</para>
/// </summary>
public static class MapArenaGenerator
{
    private const string PREFAB_ROOT = "Assets/ExternalAssets/PolygonFantasyKingdom/Prefabs/";
    private const string MATERIAL_ROOT = "Assets/ExternalAssets/PolygonFantasyKingdom/Materials/";
    private const string VOLUME_PROFILE_PATH = "Assets/Settings/DefaultVolumeProfile.asset";
    private const string SCENE_FOLDER = "Assets/Scenes/MapArenaA";
    private const string GENERATOR_PATH = "Assets/Editor/MapArenaGenerator.cs";
    private const string GATE_SCRIPT_PATH = "Assets/Scripts/Map/StairGate.cs";
    private const string LEGACY_WORK_FOLDER = "/home/hatch/workspace/your_files/towerbraker-map-rough";
    private const string V2_SUFFIX = "_V2";
    private const string TOWER_SCENE_NAME = "MapTower_Stack10";
    private const string OUTPUT_PREF_KEY = "TowerBraker.MapArena.OutputFolder";
    private const string OUTPUT_ENV_KEY = "TOWERBRAKER_MAP_OUTPUT";

    private const float DEFAULT_RADIUS = 22f;
    private const float DEFAULT_FLOOR_SPACING = 12.95f;
    private const int FLOOR_COUNT = 10;
    private const int INITIAL_DETAIL_FLOOR_COUNT = 2;
    private const int WALL_SEGMENTS = 28;
    private const int SEGMENTS_PER_GATE = 7;
    private const float WALL_TIER_HEIGHT = 5f;
    private const float FLOOR_SURFACE_Y = 0.05f;
    private const float SPAWN_RADIUS = 18.5f;
    private const float ARRIVAL_RADIUS = 20.2f;

    // 階段塔。南東(135度)に外付けする。
    private const float STAIR_ANGLE = 135f;
    private const int STAIR_SEGMENT_BEFORE = 10;
    private const int STAIR_SEGMENT_AFTER = 11;
    private const float STAIR_OPENING_WIDTH = 5f;
    private const float STAIR_DOOR_HEIGHT = 4.2f;
    private const float TOWER_WIDTH = 9.4f;
    private const float TOWER_DEPTH = 19.2f;
    private const float TOWER_GAP_FROM_RING = 0.6f;
    private const float TOWER_WALL_THICKNESS = 0.3f;
    private const float STAIR_TARGET_RISER = 0.18f;
    private const float STAIR_TREAD = 0.32f;
    private const float STAIR_SPINE_WIDTH = 0.4f;

    // 1Fで階段の下の低い場所へ入り込まないための仕切り。
    private const float UNDER_STAIR_WALL_OFFSET = 7f;
    private const float UNDER_STAIR_WALL_HEIGHT = 3.7f;
    private const float TOP_BARRIER_HEIGHT = 2f;
    // 1F〜9Fの舗装上面を段壇から浮かせる量と、重なる石のちらつきを防ぐ段差。
    private const float PAVING_TOP_CLEARANCE = 0.03f;
    private const float PAVING_LAYER_STEP = 0.003f;
    private const int DAIS_SIDES = 48;

    // 実機確認で調整する当たり判定の値。
    private const float STAIR_RAMP_THICKNESS = 0.3f;
    private const float STAIR_RAMP_OFFSET_Y = 0f;
    private const float FENCE_COLLIDER_LENGTH = 2.47f;
    private const float FENCE_COLLIDER_HEIGHT = 1.4f;
    private const float FENCE_COLLIDER_THICKNESS = 0.3f;

    // 階段塔の外装。すべて歩行範囲の外側に置き、判定は付けない。
    private const float CLADDING_ROW_HEIGHT = 5.5f;
    private const float CLADDING_COLUMN_WIDTH = 6.5f;
    private const float CLADDING_GAP = 0.03f;
    private const float TURRET_DIAMETER = 1.6f;
    private const float ROOF_HEIGHT = 6f;
    private const float ROOF_OVERHANG = 0.3f;
    private const float CAP_HEIGHT = 6f;
    private const float GATE_RETRACT_BOTTOM = 4.3f;
    private const float GATE_RETRACT_SCALE = 0.14f;

    private static readonly string[] directionNames = { "N", "E", "S", "W", };
    private static readonly int[] standaloneFloors = { 1, 5, 7, 10, };
    private static readonly int[] towerOnlyFloors = { 2, 3, 4, 6, 8, 9, };

    /// <summary>生成する階の役割。</summary>
    private enum FloorKind
    {
        Normal,
        CoreDefense,
        Boss,
    }

    /// <summary>配置物の当たり判定の扱い。旧経路ではPrefabのまま変更しない。</summary>
    private enum ColliderPolicy
    {
        Solid,
        Decoration,
    }

    /// <summary>出力先と寸法の組。</summary>
    private sealed class GenerationProfile
    {
        public bool IsRevised { get; set; }
        public string SceneFolder { get; set; }
        public string MaterialFolder { get; set; }
        public string MeshFolder { get; set; }
        public string NameSuffix { get; set; }
        public string RenderFolder { get; set; }
        public float Radius { get; set; }
        public float FloorSpacing { get; set; }
    }

    /// <summary>1階分の生成中に共有する情報。</summary>
    private sealed class FloorScope
    {
        public int Floor { get; set; }
        public FloorKind Kind { get; set; }
        public bool IsStandalone { get; set; }
        public bool IsTopFloor { get; set; }
        public Palette Palette { get; set; }
        public Transform Root { get; set; }
        public Transform Environment { get; set; }
        public Transform Walls { get; set; }
        public Transform Props { get; set; }
        public Transform Spawns { get; set; }
        public Transform Global { get; set; }
        public Material Stone { get; set; }
        public Material Accent { get; set; }
        public Material PlayerMark { get; set; }
        public Material EnemyMark { get; set; }
        public Material Core { get; set; }

        /// <summary>配置差分。単体シーンがある階は0、塔だけの階は1と2を交互に使う。</summary>
        public int Variation
        {
            get
            {
                int index = System.Array.IndexOf(towerOnlyFloors, Floor);
                return index < 0 ? 0 : index % 2 + 1;
            }
        }
    }

    /// <summary>階ごとの色と照明。</summary>
    private struct Palette
    {
        public Color Sky { get; set; }
        public Color Sun { get; set; }
        public float SunIntensity { get; set; }
        public Vector3 SunEuler { get; set; }
        public Color Ambient { get; set; }
        public Color Fog { get; set; }
        public float FogDensity { get; set; }
        public Color Accent { get; set; }
        public float LampIntensity { get; set; }
        public int OrbCount { get; set; }
    }

    private static GenerationProfile _profile;
    private static float _baseY;

    // ───────── メニュー ─────────

    /// <summary>旧仕様の単体4階を生成する。既存シーンがある場合は中止する。</summary>
    [MenuItem("Tools/TowerBraker/Generate Arena Map (1F/5F/7F/10F)")]
    public static void Run()
    {
        _profile = CreateLegacyProfile();
        var scenePaths = new List<string>();
        foreach (int floor in standaloneFloors)
        {
            scenePaths.Add(ScenePath(GetSceneName(floor, GetKind(floor))));
        }

        if (!CanStartLegacy(scenePaths))
        {
            return;
        }

        PrepareFolders();
        foreach (int floor in standaloneFloors)
        {
            BuildStandalone(floor);
        }

        Debug.Log("MAPARENA DONE");
    }

    /// <summary>旧仕様の塔4階を生成する。既存シーンがある場合は中止する。</summary>
    [MenuItem("Tools/TowerBraker/Generate Tower Stack (4 floors)")]
    public static void RunStack()
    {
        _profile = CreateLegacyProfile();
        if (!CanStartLegacy(new List<string> { ScenePath("MapTower_Stack4"), }))
        {
            return;
        }

        PrepareFolders();
        BuildLegacyTower();
    }

    /// <summary>V2の5シーンをすべて生成する。</summary>
    [MenuItem("Tools/TowerBraker/Map V2/Generate All (5 scenes)")]
    public static void RunRevisedAll()
    {
        if (!BeginRevised())
        {
            return;
        }

        foreach (int floor in standaloneFloors)
        {
            BuildStandalone(floor);
        }

        BuildRevisedTower();
        Debug.Log("MAPARENA V2 all done");
    }

    /// <summary>V2の単体1Fを生成する。</summary>
    [MenuItem("Tools/TowerBraker/Map V2/Generate F01")]
    public static void RunRevisedF01()
    {
        RunRevisedSingle(1);
    }

    /// <summary>V2の単体5Fを生成する。</summary>
    [MenuItem("Tools/TowerBraker/Map V2/Generate F05 Core Defense")]
    public static void RunRevisedF05()
    {
        RunRevisedSingle(5);
    }

    /// <summary>V2の単体7Fを生成する。</summary>
    [MenuItem("Tools/TowerBraker/Map V2/Generate F07")]
    public static void RunRevisedF07()
    {
        RunRevisedSingle(7);
    }

    /// <summary>V2の単体10Fを生成する。</summary>
    [MenuItem("Tools/TowerBraker/Map V2/Generate F10 Boss")]
    public static void RunRevisedF10()
    {
        RunRevisedSingle(10);
    }

    /// <summary>V2の塔10階を生成する。</summary>
    [MenuItem("Tools/TowerBraker/Map V2/Generate Tower Stack (10 floors)")]
    public static void RunRevisedStack()
    {
        if (BeginRevised())
        {
            BuildRevisedTower();
        }
    }

    /// <summary>画像とUnityPackageの出力先をこのPCの設定として保存する。</summary>
    [MenuItem("Tools/TowerBraker/Map V2/Set Output Folder")]
    public static void SelectOutputFolder()
    {
        string folder = EditorUtility.OpenFolderPanel("Map output folder", GetOutputFolder(), string.Empty);
        if (!string.IsNullOrEmpty(folder))
        {
            EditorPrefs.SetString(OUTPUT_PREF_KEY, folder);
        }
    }

    /// <summary>旧仕様のファイルだけを列挙して書き出す。V2のファイルは含めない。</summary>
    [MenuItem("Tools/TowerBraker/Export Arena Map UnityPackage")]
    public static void ExportUnityPackage()
    {
        var assetPaths = new List<string> { GENERATOR_PATH, };
        // 生成器がStairGateを参照するため、同梱しないと取り込み先でコンパイルできない。
        assetPaths.Add(GATE_SCRIPT_PATH);
        foreach (string file in Directory.GetFiles(SCENE_FOLDER))
        {
            string path = file.Replace('\\', '/');
            string stem = Path.GetFileNameWithoutExtension(path);
            if (!path.EndsWith(".meta") && !stem.EndsWith(V2_SUFFIX) && stem != TOWER_SCENE_NAME)
            {
                assetPaths.Add(path);
            }
        }

        Export(assetPaths, Path.Combine(LEGACY_WORK_FOLDER, "TowerBraker-MapArenaA.unitypackage"));
    }

    /// <summary>V2の対象ファイルを列挙して書き出す。不足がある場合は中止する。</summary>
    [MenuItem("Tools/TowerBraker/Map V2/Export UnityPackage")]
    public static void ExportRevisedUnityPackage()
    {
        _profile = CreateRevisedProfile();
        var assetPaths = new List<string> { GENERATOR_PATH, GATE_SCRIPT_PATH, };
        foreach (int floor in standaloneFloors)
        {
            assetPaths.Add(ScenePath(GetSceneName(floor, GetKind(floor))));
        }

        assetPaths.Add(ScenePath(TOWER_SCENE_NAME));
        foreach (string path in assetPaths)
        {
            if (!File.Exists(path))
            {
                Debug.LogError($"MAPARENA export aborted. missing: {path}");
                return;
            }
        }

        AddSuffixedFiles(assetPaths, _profile.MaterialFolder, "*.mat");
        AddSuffixedFiles(assetPaths, _profile.MeshFolder, "*.asset");
        Export(assetPaths, Path.Combine(GetOutputFolder(), "TowerBraker-MapArenaA_V2.unitypackage"));
    }

    // ───────── 準備と共通処理 ─────────

    /// <summary>旧経路の設定を作る。</summary>
    private static GenerationProfile CreateLegacyProfile()
    {
        return new GenerationProfile
        {
            SceneFolder = SCENE_FOLDER,
            MaterialFolder = SCENE_FOLDER,
            MeshFolder = SCENE_FOLDER,
            NameSuffix = string.Empty,
            RenderFolder = LEGACY_WORK_FOLDER + "/detailed",
            Radius = DEFAULT_RADIUS,
            FloorSpacing = DEFAULT_FLOOR_SPACING,
        };
    }

    /// <summary>V2経路の設定を作る。</summary>
    private static GenerationProfile CreateRevisedProfile()
    {
        return new GenerationProfile
        {
            IsRevised = true,
            SceneFolder = SCENE_FOLDER,
            MaterialFolder = SCENE_FOLDER + "/Materials",
            MeshFolder = SCENE_FOLDER + "/Meshes",
            NameSuffix = V2_SUFFIX,
            RenderFolder = Path.Combine(GetOutputFolder(), "detailed_V2"),
            Radius = DEFAULT_RADIUS,
            FloorSpacing = DEFAULT_FLOOR_SPACING,
        };
    }

    /// <summary>環境変数、EditorPrefs、プロジェクト直下の順で作業用フォルダを決める。</summary>
    private static string GetOutputFolder()
    {
        string fromEnvironment = System.Environment.GetEnvironmentVariable(OUTPUT_ENV_KEY);
        if (!string.IsNullOrEmpty(fromEnvironment))
        {
            return fromEnvironment;
        }

        string projectFolder = Path.GetDirectoryName(Application.dataPath);
        return EditorPrefs.GetString(OUTPUT_PREF_KEY, Path.Combine(projectFolder, "MapArenaOutput"));
    }

    /// <summary>未保存のシーンは新規シーン作成で失われるため、ある場合は開始しない。</summary>
    private static bool HasUnsavedScene()
    {
        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            if (SceneManager.GetSceneAt(index).isDirty)
            {
                Debug.LogError("MAPARENA aborted. save or discard the open scene first.");
                return true;
            }
        }

        return false;
    }

    /// <summary>旧経路は既存シーンを上書きしないことを確認する。</summary>
    private static bool CanStartLegacy(List<string> scenePaths)
    {
        foreach (string path in scenePaths)
        {
            if (File.Exists(path))
            {
                Debug.LogError($"MAPARENA aborted. legacy scene already exists and is protected: {path}");
                return false;
            }
        }

        return !HasUnsavedScene();
    }

    /// <summary>V2経路の開始準備をする。</summary>
    private static bool BeginRevised()
    {
        _profile = CreateRevisedProfile();
        if (HasUnsavedScene())
        {
            return false;
        }

        PrepareFolders();
        return true;
    }

    /// <summary>V2の単体シーンを1件生成する。</summary>
    private static void RunRevisedSingle(int floor)
    {
        if (BeginRevised())
        {
            BuildStandalone(floor);
        }
    }

    /// <summary>出力フォルダを用意する。</summary>
    private static void PrepareFolders()
    {
        Directory.CreateDirectory(_profile.RenderFolder);
        EnsureAssetFolder(_profile.SceneFolder);
        EnsureAssetFolder(_profile.MaterialFolder);
        EnsureAssetFolder(_profile.MeshFolder);
    }

    /// <summary>Assets配下のフォルダを親から順に作る。</summary>
    private static void EnsureAssetFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureAssetFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    /// <summary>接尾辞付きのファイルだけを書き出し対象へ加える。</summary>
    private static void AddSuffixedFiles(List<string> assetPaths, string folder, string pattern)
    {
        foreach (string file in Directory.GetFiles(folder, pattern))
        {
            if (Path.GetFileNameWithoutExtension(file).EndsWith(V2_SUFFIX))
            {
                assetPaths.Add(file.Replace('\\', '/'));
            }
        }
    }

    /// <summary>列挙したファイルだけを書き出す。依存アセットは含めない。</summary>
    private static void Export(List<string> assetPaths, string outputPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        AssetDatabase.ExportPackage(assetPaths.ToArray(), outputPath, ExportPackageOptions.Default);
        Debug.Log($"MAPARENA exported {outputPath} files={assetPaths.Count}");
    }

    /// <summary>階番号から役割を返す。</summary>
    private static FloorKind GetKind(int floor)
    {
        switch (floor)
        {
            case 5:
                return FloorKind.CoreDefense;
            case 10:
                return FloorKind.Boss;
            default:
                return FloorKind.Normal;
        }
    }

    /// <summary>単体シーン名を返す。</summary>
    private static string GetSceneName(int floor, FloorKind kind)
    {
        string baseName = $"MapArena_F{floor:D2}";
        if (kind == FloorKind.CoreDefense)
        {
            baseName += "_CoreDefense";
        }
        else if (kind == FloorKind.Boss)
        {
            baseName += "_Boss";
        }

        return baseName + _profile.NameSuffix;
    }

    /// <summary>シーンの保存先を返す。</summary>
    private static string ScenePath(string sceneName)
    {
        return $"{_profile.SceneFolder}/{sceneName}.unity";
    }

    /// <summary>朝、夕方、夜、深紅の基準点を階数で補間する。</summary>
    private static Palette PaletteForFloor(int floor)
    {
        var dawn = new Palette
        {
            Sky = new Color(0.62f, 0.78f, 0.95f), Sun = new Color(1f, 0.95f, 0.85f), SunIntensity = 1.9f,
            SunEuler = new Vector3(48f, -30f, 0f), Ambient = new Color(0.50f, 0.54f, 0.60f),
            Fog = new Color(0.70f, 0.80f, 0.92f), FogDensity = 0.0022f,
            Accent = new Color(1f, 0.55f, 0.20f), LampIntensity = 0f, OrbCount = 0,
        };
        var dusk = new Palette
        {
            Sky = new Color(0.98f, 0.60f, 0.36f), Sun = new Color(1f, 0.70f, 0.45f), SunIntensity = 1.7f,
            SunEuler = new Vector3(32f, -55f, 0f), Ambient = new Color(0.46f, 0.38f, 0.38f),
            Fog = new Color(0.88f, 0.55f, 0.36f), FogDensity = 0.0038f,
            Accent = new Color(1f, 0.50f, 0.16f), LampIntensity = 14f, OrbCount = 4,
        };
        var night = new Palette
        {
            Sky = new Color(0.07f, 0.11f, 0.23f), Sun = new Color(0.65f, 0.78f, 1f), SunIntensity = 1.1f,
            SunEuler = new Vector3(42f, 110f, 0f), Ambient = new Color(0.26f, 0.30f, 0.42f),
            Fog = new Color(0.08f, 0.12f, 0.23f), FogDensity = 0.0052f,
            Accent = new Color(0.30f, 0.80f, 0.90f), LampIntensity = 26f, OrbCount = 8,
        };
        var boss = new Palette
        {
            Sky = new Color(0.24f, 0.07f, 0.09f), Sun = new Color(1f, 0.45f, 0.35f), SunIntensity = 1.4f,
            SunEuler = new Vector3(28f, 160f, 0f), Ambient = new Color(0.36f, 0.24f, 0.26f),
            Fog = new Color(0.28f, 0.09f, 0.10f), FogDensity = 0.0058f,
            Accent = new Color(1f, 0.28f, 0.18f), LampIntensity = 20f, OrbCount = 6,
        };

        if (floor <= 1)
        {
            return dawn;
        }

        if (floor <= 4)
        {
            return Lerp(dawn, dusk, (floor - 1) / 3f);
        }

        if (floor <= 7)
        {
            return Lerp(dusk, night, (floor - 4) / 3f);
        }

        if (floor <= 9)
        {
            return Lerp(night, boss, (floor - 7) / 3f * 0.6f);
        }

        return boss;
    }

    /// <summary>2つの配色を補間する。</summary>
    private static Palette Lerp(Palette from, Palette to, float t)
    {
        return new Palette
        {
            Sky = Color.Lerp(from.Sky, to.Sky, t), Sun = Color.Lerp(from.Sun, to.Sun, t),
            SunIntensity = Mathf.Lerp(from.SunIntensity, to.SunIntensity, t),
            SunEuler = Vector3.Lerp(from.SunEuler, to.SunEuler, t),
            Ambient = Color.Lerp(from.Ambient, to.Ambient, t),
            Fog = Color.Lerp(from.Fog, to.Fog, t), FogDensity = Mathf.Lerp(from.FogDensity, to.FogDensity, t),
            Accent = Color.Lerp(from.Accent, to.Accent, t),
            LampIntensity = Mathf.Lerp(from.LampIntensity, to.LampIntensity, t),
            OrbCount = Mathf.RoundToInt(Mathf.Lerp(from.OrbCount, to.OrbCount, t)),
        };
    }

    // ───────── アセット ─────────

    /// <summary>
    /// マテリアルを取得する。
    /// <para>旧経路は既存アセットを変更せず再利用する。V2経路は接尾辞付きのアセットを更新する。</para>
    /// </summary>
    private static Material MakeMat(string tag, string name, Color color, Color? emission = null, bool isDoubleSided = false)
    {
        string path = $"{_profile.MaterialFolder}/{tag}_{name}{_profile.NameSuffix}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = material == null;
        if (!isNew && !_profile.IsRevised)
        {
            return material;
        }

        if (isNew)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader);
        }

        material.color = color;
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.25f);
        }

        if (isDoubleSided && material.HasProperty("_Cull"))
        {
            material.SetFloat("_Cull", 0f);
        }

        if (emission.HasValue)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission.Value);
        }

        if (isNew)
        {
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        return material;
    }

    /// <summary>頂点と三角形からメッシュアセットを保存する。旧経路は既存アセットを再利用する。</summary>
    private static Mesh SaveMesh(string name, List<Vector3> vertices, List<int> triangles, List<Vector2> uvs = null)
    {
        string fileName = name + _profile.NameSuffix;
        string path = $"{_profile.MeshFolder}/{fileName}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null && !_profile.IsRevised)
        {
            return existing;
        }

        var mesh = existing != null ? existing : new Mesh();
        mesh.Clear();
        mesh.name = fileName;
        mesh.indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        if (uvs != null)
        {
            mesh.SetUVs(0, uvs);
        }

        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
        }
        else
        {
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
        }

        return mesh;
    }

    /// <summary>表から見て左下、左上、右上、右下の順の四角形を追加する。</summary>
    private static void AddQuad(List<Vector3> vertices, List<int> triangles,
        Vector3 bottomLeft, Vector3 topLeft, Vector3 topRight, Vector3 bottomRight)
    {
        int start = vertices.Count;
        vertices.Add(bottomLeft);
        vertices.Add(topLeft);
        vertices.Add(topRight);
        vertices.Add(bottomRight);
        triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3, });
    }

    /// <summary>軸に平行な直方体を追加する。</summary>
    private static void AddBox(List<Vector3> vertices, List<int> triangles, Vector3 min, Vector3 max)
    {
        var p000 = new Vector3(min.x, min.y, min.z);
        var p001 = new Vector3(min.x, min.y, max.z);
        var p010 = new Vector3(min.x, max.y, min.z);
        var p011 = new Vector3(min.x, max.y, max.z);
        var p100 = new Vector3(max.x, min.y, min.z);
        var p101 = new Vector3(max.x, min.y, max.z);
        var p110 = new Vector3(max.x, max.y, min.z);
        var p111 = new Vector3(max.x, max.y, max.z);
        AddQuad(vertices, triangles, p000, p010, p110, p100);
        AddQuad(vertices, triangles, p101, p111, p011, p001);
        AddQuad(vertices, triangles, p001, p011, p010, p000);
        AddQuad(vertices, triangles, p100, p110, p111, p101);
        AddQuad(vertices, triangles, p010, p011, p111, p110);
        AddQuad(vertices, triangles, p001, p000, p100, p101);
    }

    /// <summary>円弧状の帯を追加する。角度は北が0、東が90。</summary>
    private static void AddArc(List<Vector3> vertices, List<int> triangles,
        float innerRadius, float outerRadius, float bottom, float top, float fromAngle, float toAngle)
    {
        const float MAX_STEP_ANGLE = 6f;
        int steps = Mathf.Max(1, Mathf.CeilToInt((toAngle - fromAngle) / MAX_STEP_ANGLE));
        float step = (toAngle - fromAngle) / steps;
        for (int index = 0; index < steps; index++)
        {
            float start = fromAngle + step * index;
            float end = start + step;
            AddQuad(vertices, triangles, Polar(end, outerRadius, bottom), Polar(end, outerRadius, top),
                Polar(start, outerRadius, top), Polar(start, outerRadius, bottom));
            AddQuad(vertices, triangles, Polar(start, innerRadius, bottom), Polar(start, innerRadius, top),
                Polar(end, innerRadius, top), Polar(end, innerRadius, bottom));
            AddQuad(vertices, triangles, Polar(start, innerRadius, top), Polar(start, outerRadius, top),
                Polar(end, outerRadius, top), Polar(end, innerRadius, top));
            AddQuad(vertices, triangles, Polar(start, outerRadius, bottom), Polar(start, innerRadius, bottom),
                Polar(end, innerRadius, bottom), Polar(end, outerRadius, bottom));
        }
    }

    // ───────── 配置の基本操作 ─────────

    /// <summary>北を0度とする極座標を返す。</summary>
    private static Vector3 Polar(float angleDeg, float radius, float y = 0f)
    {
        float radian = angleDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(radian) * radius, y, Mathf.Cos(radian) * radius);
    }

    /// <summary>子を持たない空オブジェクトを作る。座標はワールド座標。</summary>
    private static Transform CreateNode(string name, Transform parent, Vector3 position = default, float rotY = 0f)
    {
        var node = new GameObject(name).transform;
        node.SetParent(parent, false);
        node.position = position;
        node.rotation = Quaternion.Euler(0f, rotY, 0f);
        return node;
    }

    /// <summary>Renderer境界のxz中心をposition、下端をgroundYに合わせる。</summary>
    private static GameObject Place(string relativePath, Vector3 position, float rotY, Transform parent,
        ColliderPolicy policy, float scale = 1f, float groundY = 0f)
    {
        position.y += _baseY;
        groundY += _baseY;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + relativePath + ".prefab");
        if (prefab == null)
        {
            Debug.LogWarning($"MAPARENA missing prefab {relativePath}");
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.position = position;
        instance.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        instance.transform.localScale = Vector3.one * scale;
        var bounds = CalcBounds(instance);
        instance.transform.position += new Vector3(
            position.x - bounds.center.x, groundY - bounds.min.y, position.z - bounds.center.z);
        if (_profile.IsRevised)
        {
            ApplyColliderPolicy(instance, policy);
        }

        return instance;
    }

    /// <summary>子を含むRendererの境界を返す。</summary>
    private static Bounds CalcBounds(GameObject target)
    {
        var bounds = new Bounds(target.transform.position, Vector3.zero);
        bool isFirst = true;
        foreach (var renderer in target.GetComponentsInChildren<Renderer>())
        {
            if (isFirst)
            {
                bounds = renderer.bounds;
                isFirst = false;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return bounds;
    }

    /// <summary>装飾は判定を外し、障害物に判定がなければメッシュ境界の箱を付ける。</summary>
    private static void ApplyColliderPolicy(GameObject target, ColliderPolicy policy)
    {
        var colliders = target.GetComponentsInChildren<Collider>(true);
        if (policy == ColliderPolicy.Decoration)
        {
            foreach (var collider in colliders)
            {
                Object.DestroyImmediate(collider);
            }

            return;
        }

        if (colliders.Length > 0)
        {
            return;
        }

        foreach (var filter in target.GetComponentsInChildren<MeshFilter>(true))
        {
            filter.gameObject.AddComponent<BoxCollider>();
        }
    }

    /// <summary>基本形状を配置する。yは現在の階の高さからの相対値。</summary>
    private static GameObject Prim(PrimitiveType type, string name, Vector3 position, Vector3 scale,
        Material material, Transform parent, ColliderPolicy policy, float rotY = 0f)
    {
        position.y += _baseY;
        var primitive = GameObject.CreatePrimitive(type);
        primitive.name = name;
        primitive.transform.SetParent(parent, false);
        primitive.transform.position = position;
        primitive.transform.localScale = scale;
        primitive.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        primitive.GetComponent<Renderer>().sharedMaterial = material;
        primitive.isStatic = true;
        if (!_profile.IsRevised)
        {
            return primitive;
        }

        if (policy == ColliderPolicy.Decoration)
        {
            Object.DestroyImmediate(primitive.GetComponent<Collider>());
        }
        else if (type == PrimitiveType.Cylinder)
        {
            // 円柱の既定判定はカプセルで、扁平に拡大すると巨大な球になるためメッシュ判定に替える。
            Object.DestroyImmediate(primitive.GetComponent<Collider>());
            primitive.AddComponent<MeshCollider>().sharedMesh = primitive.GetComponent<MeshFilter>().sharedMesh;
        }

        return primitive;
    }

    /// <summary>生成メッシュを持つオブジェクトを作る。当たり判定は付けない。</summary>
    private static GameObject CreateMeshObject(string name, Mesh mesh, Material material, Transform parent)
    {
        var target = CreateNode(name, parent).gameObject;
        target.AddComponent<MeshFilter>().sharedMesh = mesh;
        target.AddComponent<MeshRenderer>().sharedMaterial = material;
        target.isStatic = true;
        return target;
    }

    /// <summary>描画を持たない箱の当たり判定を作る。</summary>
    private static void CreateBoxCollider(string name, Vector3 center, Quaternion rotation, Vector3 size, Transform parent)
    {
        var target = CreateNode(name, parent, center).gameObject;
        target.transform.rotation = rotation;
        target.AddComponent<BoxCollider>().size = size;
        target.isStatic = true;
    }

    /// <summary>点光源を置く。強度がほぼ0の場合は作らない。</summary>
    private static void PointLight(FloorScope scope, Vector3 position, Color color, float intensity, string name)
    {
        if (intensity <= 0.1f)
        {
            return;
        }

        var target = CreateNode(name, scope.Environment, position + new Vector3(0f, _baseY, 0f)).gameObject;
        var light = target.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = 14f;
        light.shadows = LightShadows.None;
    }

    /// <summary>床の目印と位置用の空オブジェクトを置く。</summary>
    private static void Marker(FloorScope scope, Vector3 position, Material material, string name, float rotY = 0f)
    {
        var discPosition = new Vector3(position.x, 0.06f, position.z);
        var discScale = new Vector3(1.6f, 0.06f, 1.6f);
        if (!_profile.IsRevised)
        {
            Prim(PrimitiveType.Cylinder, name + "_Mark", discPosition, discScale, material,
                scope.Spawns, ColliderPolicy.Decoration);
            CreateNode(name, scope.Spawns, new Vector3(position.x, _baseY, position.z));
            return;
        }

        var marker = CreateNode(name, scope.Spawns, new Vector3(position.x, _baseY + FLOOR_SURFACE_Y, position.z), rotY);
        Prim(PrimitiveType.Cylinder, "Mark", discPosition, discScale, material, marker, ColliderPolicy.Decoration);
    }

    // ───────── 階の生成 ─────────

    /// <summary>単体シーンを生成、撮影、保存する。</summary>
    private static void BuildStandalone(int floor)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        _baseY = 0f;
        var scope = BuildFloor(floor, 0f, true, false);
        if (_profile.IsRevised)
        {
            BuildStandaloneExtras(scope);
        }

        var camera = CreateViewCamera(scope.Global, scope.Palette, 400f);
        // V2は階段塔が南東の視界を遮るため、南西から撮影する。
        var overview = new Vector3(_profile.IsRevised ? -30f : 30f, 30f, -34f);
        string tag = $"F{floor:D2}";
        Shoot(camera, new Vector3(2f, 2.6f, -15.5f), new Vector3(0f, 2.5f, 10f), $"{tag}_eye{_profile.NameSuffix}.png");
        Shoot(camera, overview, Vector3.zero, $"{tag}_overview{_profile.NameSuffix}.png");
        SaveScene(GetSceneName(floor, scope.Kind));
    }

    /// <summary>単体シーンにも塔と同じ階層(階段塔、外殻)を用意する。</summary>
    private static void BuildStandaloneExtras(FloorScope scope)
    {
        var stone = MakeMat("Tower", "Stone", new Color(0.52f, 0.49f, 0.50f), null, true);
        var tower = CreateNode("StairTower", null);
        bool isLast = scope.Floor == FLOOR_COUNT;
        BuildStairSection(tower, stone, scope.Floor, 0f, !isLast);
        if (!isLast)
        {
            // 上り切った先で落下しないよう、単体シーンだけ最上部に閉じた踊り場を置く。
            BuildStairCap(tower, stone, _profile.FloorSpacing);
        }

        float exteriorHeight = isLast ? WALL_TIER_HEIGHT * 2f : _profile.FloorSpacing + CAP_HEIGHT;
        DecorateStairTower(tower, 0f, exteriorHeight, true);
        BuildStairRoof(tower, exteriorHeight);

        var shellRoot = CreateNode("Shell", null);
        BuildShell(shellRoot, stone, scope.Floor, 0f).SetActive(false);
    }

    /// <summary>1階分を生成する。yOffsetはワールド座標の床高さ。</summary>
    private static FloorScope BuildFloor(int floor, float yOffset, bool isStandalone, bool isTopFloor)
    {
        _baseY = yOffset;
        var scope = CreateScope(floor, isStandalone, isTopFloor);
        if (isStandalone)
        {
            BuildLighting(scope.Global, scope.Palette, scope.Palette.Ambient, scope.Palette.FogDensity);
        }

        BuildGround(scope);
        BuildPaths(scope);
        BuildRingWall(scope);
        BuildCornerTowers(scope);
        BuildContainment(scope);
        BuildCenter(scope);
        BuildPillars(scope);
        BuildCover(scope);
        BuildGateDecorations(scope);
        if (scope.Kind == FloorKind.CoreDefense)
        {
            BuildCoreLanes(scope);
        }

        if (isStandalone)
        {
            BuildScenery(scope);
        }

        BuildOrbs(scope);
        BuildSpawns(scope);
        if (_profile.IsRevised)
        {
            BuildStairGate(scope);
            if (scope.Kind == FloorKind.Boss)
            {
                BuildBossPoints(scope);
            }
        }

        Debug.Log($"MAPARENA built floor={floor} y={yOffset} kind={scope.Kind}");
        return scope;
    }

    /// <summary>階の親とマテリアルを用意する。旧経路は分類の親をシーン直下に置く。</summary>
    private static FloorScope CreateScope(int floor, bool isStandalone, bool isTopFloor)
    {
        string tag = $"F{floor:D2}";
        var palette = PaletteForFloor(floor);
        var root = _profile.IsRevised ? CreateNode($"Floor{floor:D2}", null) : null;
        var scope = new FloorScope
        {
            Floor = floor,
            Kind = GetKind(floor),
            IsStandalone = isStandalone,
            IsTopFloor = isTopFloor,
            Palette = palette,
            Root = root,
            Environment = CreateNode("Environment", root),
            Walls = CreateNode("Walls", root),
            Props = CreateNode("Props", root),
            Spawns = CreateNode("Spawns", root),
            Stone = MakeMat(tag, "Stone", new Color(0.40f, 0.39f, 0.41f), null, true),
            Accent = MakeMat(tag, "Accent", palette.Accent, palette.Accent * 0.9f),
            PlayerMark = MakeMat(tag, "PlayerMark", new Color(0.15f, 0.45f, 0.95f), new Color(0.02f, 0.15f, 0.55f)),
            EnemyMark = MakeMat(tag, "EnemyMark", new Color(0.90f, 0.18f, 0.18f), new Color(0.55f, 0.04f, 0.04f)),
            Core = MakeMat(tag, "Core", new Color(0.25f, 0.85f, 0.90f), new Color(0.05f, 0.55f, 0.60f)),
        };
        // 非アクティブ階の切替に太陽や地面が巻き込まれないよう、V2は全体用の親を分ける。
        scope.Global = scope.Environment;
        if (_profile.IsRevised && isStandalone)
        {
            scope.Global = CreateNode("Global", null);
        }

        return scope;
    }

    /// <summary>太陽、環境光、霧、Volumeを設定する。</summary>
    private static void BuildLighting(Transform parent, Palette palette, Color ambient, float fogDensity)
    {
        var sunObject = CreateNode("Sun", parent).gameObject;
        var sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = palette.Sun;
        sun.intensity = palette.SunIntensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sunObject.transform.rotation = Quaternion.Euler(palette.SunEuler);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = palette.Fog;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.skybox = null;

        var volume = CreateNode(_profile.IsRevised ? "GlobalVolume" : "Global Volume", parent).gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VOLUME_PROFILE_PATH);
    }

    /// <summary>外部アセットの地面マテリアルを参照する。</summary>
    private static Material LoadGroundMaterial(string kind)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(
            $"{MATERIAL_ROOT}Ground_Mat/PolygonFantasyKingdom_Mat_Ground_{kind}_01.mat");
    }

    /// <summary>地面と床スラブを作る。積み上げ階は厚いスラブにする。</summary>
    private static void BuildGround(FloorScope scope)
    {
        float diameter = (_profile.Radius + 1.5f) * 2f;
        var sand = LoadGroundMaterial("Sand");
        if (scope.IsStandalone)
        {
            Prim(PrimitiveType.Cylinder, "GroundGrass", new Vector3(0f, -0.55f, 0f), new Vector3(170f, 0.5f, 170f),
                LoadGroundMaterial("Grass"), scope.Global, ColliderPolicy.Decoration);
            Prim(PrimitiveType.Cylinder, "ArenaFloor", new Vector3(0f, -0.45f, 0f),
                new Vector3(diameter, 0.5f, diameter), sand, scope.Environment, ColliderPolicy.Solid);
            return;
        }

        Prim(PrimitiveType.Cylinder, "ArenaFloor", new Vector3(0f, -1.45f, 0f),
            new Vector3(diameter, 1.5f, diameter), scope.Stone, scope.Environment, ColliderPolicy.Solid);
        Prim(PrimitiveType.Cylinder, "ArenaFloorTop", new Vector3(0f, -0.02f, 0f),
            new Vector3(diameter, 0.06f, diameter), sand, scope.Environment, ColliderPolicy.Decoration);
    }

    /// <summary>門から中央への石畳と中央の輪を敷く。</summary>
    private static void BuildPaths(FloorScope scope)
    {
        const string BRICK = "Props/Paths/SM_Prop_Path_Brick_Group_01";
        for (int gate = 0; gate < 4; gate++)
        {
            float angle = gate * 90f;
            var direction = Polar(angle, 1f);
            var side = new Vector3(direction.z, 0f, -direction.x);
            for (float distance = 9.5f; distance <= 20.5f; distance += 2.36f)
            {
                foreach (float sideOffset in new[] { -1.25f, 0f, 1.25f, })
                {
                    Place(BRICK, direction * distance + side * sideOffset, angle, scope.Environment,
                        ColliderPolicy.Decoration, 1f, 0.02f);
                }
            }
        }

        for (int index = 0; index < 28; index++)
        {
            float angle = index * (360f / 28f);
            Place(BRICK, Polar(angle, 8.9f), angle + 90f, scope.Environment, ColliderPolicy.Decoration, 1f, 0.02f);
        }
    }

    /// <summary>28区画の城壁を作る。四方は門、V2の南東2区画は階段入口。</summary>
    private static void BuildRingWall(FloorScope scope)
    {
        for (int index = 0; index < WALL_SEGMENTS; index++)
        {
            float angle = index * (360f / WALL_SEGMENTS);
            bool isGate = index % SEGMENTS_PER_GATE == 0;
            var position = Polar(angle, _profile.Radius);
            if (IsStairSegment(index))
            {
                BuildStairWallVisual(scope, index);
            }
            else
            {
                string lower = isGate ? "Castle/SM_Bld_Castle_Wall_Archway_01" : "Castle/SM_Bld_Castle_Wall_04";
                Place(lower, position, angle, scope.Walls, ColliderPolicy.Solid);
            }

            BuildUpperWall(scope, index, position, angle);
            if (isGate)
            {
                BuildGate(scope, index / SEGMENTS_PER_GATE, angle);
            }
            else if (!IsStairSegment(index) && index % 2 == (scope.Variation > 0 ? scope.Floor % 2 : 0))
            {
                BuildBanner(scope, angle);
            }
        }
    }

    /// <summary>V2で階段入口に置き換える区画かどうか。</summary>
    private static bool IsStairSegment(int index)
    {
        return _profile.IsRevised && (index == STAIR_SEGMENT_BEFORE || index == STAIR_SEGMENT_AFTER);
    }

    /// <summary>上段壁と胸壁を置く。到達できないためV2では判定を外す。</summary>
    private static void BuildUpperWall(FloorScope scope, int index, Vector3 position, float angle)
    {
        if (!scope.IsStandalone)
        {
            string upper = index % 2 == 0
                ? "Castle/SM_Bld_Castle_Wall_Archway_01"
                : "Castle/SM_Bld_Castle_Wall_Arrowslit_01";
            Place(upper, position, angle, scope.Walls, ColliderPolicy.Decoration, 1f, WALL_TIER_HEIGHT);
        }

        if (scope.IsStandalone || scope.IsTopFloor)
        {
            float height = scope.IsStandalone ? WALL_TIER_HEIGHT : WALL_TIER_HEIGHT * 2f;
            Place("Castle/SM_Bld_Castle_Battlements_01", position, angle, scope.Walls,
                ColliderPolicy.Decoration, 1f, height);
        }
    }

    /// <summary>内壁の旗を置く。</summary>
    private static void BuildBanner(FloorScope scope, float angle)
    {
        var position = Polar(angle, _profile.Radius - 0.85f);
        var banner = Place("Props/Banners/SM_Prop_Banner_01", position, angle + 180f, scope.Props,
            ColliderPolicy.Decoration, 1.6f, 2.6f);
        if (banner != null)
        {
            banner.transform.position = new Vector3(position.x, 5.6f + _baseY, position.z);
        }
    }

    /// <summary>門の封鎖物または出現マーカー、篝火、灯りを置く。</summary>
    private static void BuildGate(FloorScope scope, int gateIndex, float angle)
    {
        float radius = _profile.Radius;
        if (scope.Kind == FloorKind.CoreDefense && gateIndex == 2)
        {
            Place("Vehicles/SM_Veh_Cart_01", Polar(angle, radius - 1.2f), angle + 90f, scope.Props, ColliderPolicy.Solid);
            Place("Props/SM_Prop_Crate_Stack_01", Polar(angle, radius - 2.6f), angle, scope.Props, ColliderPolicy.Solid);
            Place("Props/SM_Prop_Barrel_Stack_01", Polar(angle + 6f, radius - 2.2f), angle + 30f, scope.Props,
                ColliderPolicy.Solid);
        }
        else if (_profile.IsRevised)
        {
            Marker(scope, Polar(angle, SPAWN_RADIUS), scope.EnemyMark,
                $"EnemySpawn_{directionNames[gateIndex]}", angle + 180f);
        }
        else
        {
            Marker(scope, Polar(angle, radius - 3.5f), scope.EnemyMark, $"EnemySpawn_{gateIndex}");
        }

        var direction = Polar(angle, 1f);
        var side = new Vector3(direction.z, 0f, -direction.x);
        foreach (float sign in new[] { -1f, 1f, })
        {
            Place("Props/BattleGround/SM_Prop_Camp_Brazier_01", direction * (radius - 2.2f) + side * (sign * 3.4f),
                angle, scope.Props, ColliderPolicy.Decoration, 1.6f);
        }

        PointLight(scope, Polar(angle, radius - 2.5f, 2.2f), scope.Palette.Accent, scope.Palette.LampIntensity,
            $"GateLight_{gateIndex}");
    }

    /// <summary>対角の塔を置く。V2の南東は階段塔に置き換える。</summary>
    private static void BuildCornerTowers(FloorScope scope)
    {
        foreach (float angle in new[] { 45f, 135f, 225f, 315f, })
        {
            if (_profile.IsRevised && Mathf.Approximately(angle, STAIR_ANGLE))
            {
                continue;
            }

            Place("Castle/SM_Bld_Castle_Wall_Tower_L_01", Polar(angle, _profile.Radius + 0.6f), angle + 180f,
                scope.Walls, ColliderPolicy.Decoration, 1.15f);
        }
    }

    /// <summary>移動を制限する不可視の輪を作る。10Fの四方は壁当て対象として命名する。</summary>
    private static void BuildContainment(FloorScope scope)
    {
        for (int index = 0; index < WALL_SEGMENTS; index++)
        {
            float angle = index * (360f / WALL_SEGMENTS);
            if (IsStairSegment(index))
            {
                GetStairSideArc(index, out float from, out float to);
                float middle = (from + to) * 0.5f;
                float length = Vector3.Distance(Polar(from, _profile.Radius), Polar(to, _profile.Radius));
                var center = Polar(middle, _profile.Radius * Mathf.Cos((to - from) * 0.5f * Mathf.Deg2Rad),
                    2.5f + _baseY);
                CreateBoxCollider($"WallCollider_{index}", center, Quaternion.Euler(0f, middle, 0f),
                    new Vector3(length, WALL_TIER_HEIGHT, 1.4f), scope.Walls);
                continue;
            }

            string name = $"WallCollider_{index}";
            if (_profile.IsRevised && scope.Kind == FloorKind.Boss && index % SEGMENTS_PER_GATE == 0)
            {
                name = $"BossWall_{directionNames[index / SEGMENTS_PER_GATE]}";
            }

            CreateBoxCollider(name, Polar(angle, _profile.Radius, 2.5f + _baseY), Quaternion.Euler(0f, angle, 0f),
                new Vector3(5.2f, WALL_TIER_HEIGHT, 1.4f), scope.Walls);
        }
    }

    /// <summary>入口の半角を度で返す。</summary>
    private static float StairOpeningHalfAngle()
    {
        return Mathf.Asin(STAIR_OPENING_WIDTH * 0.5f / _profile.Radius) * Mathf.Rad2Deg;
    }

    /// <summary>入口の脇に残す壁の角度範囲を返す。</summary>
    private static void GetStairSideArc(int index, out float from, out float to)
    {
        float segmentAngle = 360f / WALL_SEGMENTS;
        if (index == STAIR_SEGMENT_BEFORE)
        {
            from = (index - 0.5f) * segmentAngle;
            to = STAIR_ANGLE - StairOpeningHalfAngle();
            return;
        }

        from = STAIR_ANGLE + StairOpeningHalfAngle();
        to = (index + 0.5f) * segmentAngle;
    }

    /// <summary>入口脇の壁と入口上部を生成メッシュで作る。</summary>
    private static void BuildStairWallVisual(FloorScope scope, int index)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        GetStairSideArc(index, out float from, out float to);
        float inner = _profile.Radius - 0.6f;
        float outer = _profile.Radius + 0.6f;
        AddArc(vertices, triangles, inner, outer, 0f, WALL_TIER_HEIGHT, from, to);
        float half = StairOpeningHalfAngle();
        float lintelFrom = index == STAIR_SEGMENT_BEFORE ? STAIR_ANGLE - half : STAIR_ANGLE;
        AddArc(vertices, triangles, inner, outer, STAIR_DOOR_HEIGHT, WALL_TIER_HEIGHT, lintelFrom, lintelFrom + half);
        string side = index == STAIR_SEGMENT_BEFORE ? "East" : "South";
        var mesh = SaveMesh($"StairEntranceWall{side}", vertices, triangles);
        var wall = CreateMeshObject($"StairEntranceWall{side}", mesh, scope.Stone, scope.Walls);
        wall.transform.position = new Vector3(0f, _baseY, 0f);
    }

    /// <summary>歩いて上れる緩い斜面の中央段壇を作る。</summary>
    private static void BuildDais(FloorScope scope, Material material, float topRadius, float bottomRadius, float height)
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int i = 0; i < DAIS_SIDES; i++)
        {
            float radian = i * Mathf.PI * 2f / DAIS_SIDES;
            vertices.Add(new Vector3(Mathf.Sin(radian) * bottomRadius, 0f, Mathf.Cos(radian) * bottomRadius));
            uvs.Add(new Vector2(i / (float)DAIS_SIDES * 8f, 0f));
        }

        for (int i = 0; i < DAIS_SIDES; i++)
        {
            float radian = i * Mathf.PI * 2f / DAIS_SIDES;
            vertices.Add(new Vector3(Mathf.Sin(radian) * topRadius, height, Mathf.Cos(radian) * topRadius));
            uvs.Add(new Vector2(i / (float)DAIS_SIDES * 8f, 1f));
        }

        int center = vertices.Count;
        vertices.Add(new Vector3(0f, height, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < DAIS_SIDES; i++)
        {
            int next = (i + 1) % DAIS_SIDES;
            triangles.AddRange(new[] { i, next, DAIS_SIDES + i, });
            triangles.AddRange(new[] { next, DAIS_SIDES + next, DAIS_SIDES + i, });
            triangles.AddRange(new[] { DAIS_SIDES + i, DAIS_SIDES + next, center, });
        }

        var mesh = SaveMesh($"F{scope.Floor:D2}_DaisMesh", vertices, triangles, uvs);
        var dais = CreateMeshObject("Dais_SmoothSlope", mesh, material, scope.Environment);
        dais.transform.position = new Vector3(0f, _baseY, 0f);
        dais.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    /// <summary>中央の段壇とコアまたは祠を作る。</summary>
    private static void BuildCenter(FloorScope scope)
    {
        if (_profile.IsRevised && scope.Kind == FloorKind.Boss)
        {
            var daisBase = MakeMat($"F{scope.Floor:D2}", "DaisBase", new Color(0.24f, 0.17f, 0.17f), null, true);
            BuildDais(scope, daisBase, 5f, 8f, 0.6f);
            PaveBossDais(scope, 5f, 8f, 0.6f);
        }
        else if (_profile.IsRevised)
        {
            var daisBase = MakeMat($"F{scope.Floor:D2}", "DaisBase", new Color(0.24f, 0.17f, 0.17f), null, true);
            BuildDais(scope, daisBase, 5f, 8f, 0.6f);
            PaveConformingDais(scope, 5f, 8f, 0.6f);
        }
        else
        {
            BuildDais(scope, scope.Stone, 5f, 8f, 0.6f);
        }

        var palette = scope.Palette;
        if (scope.Kind == FloorKind.CoreDefense)
        {
            Place("Environments/SM_Env_Fountain_01", Vector3.zero, 0f, scope.Environment, ColliderPolicy.Solid, 1f, 0.6f);
            Prim(PrimitiveType.Sphere, "Core", new Vector3(0f, 4.3f, 0f), Vector3.one * 1.6f, scope.Core,
                scope.Environment, ColliderPolicy.Decoration);
            PointLight(scope, new Vector3(0f, 4.4f, 0f), new Color(0.3f, 0.85f, 0.9f),
                Mathf.Max(palette.LampIntensity, 16f), "CoreLight");
            return;
        }

        // V2のボス階は中央を空けるため、台座と騎士像を置かない。
        if (!_profile.IsRevised || scope.Kind != FloorKind.Boss)
        {
            Place("Props/SM_Prop_Statue_Plinth_01", Vector3.zero, 0f, scope.Environment,
                ColliderPolicy.Solid, 1.2f, 0.6f);
            Place("Props/SM_Prop_Statue_Knight_01", Vector3.zero, 180f, scope.Environment,
                ColliderPolicy.Decoration, 1.25f, 0.6f + 1.87f * 1.2f);
        }

        Prim(PrimitiveType.Sphere, "ShrineOrb", new Vector3(0f, 6.9f, 0f), Vector3.one * 0.9f, scope.Accent,
            scope.Environment, ColliderPolicy.Decoration);
        PointLight(scope, new Vector3(0f, 6.9f, 0f), palette.Accent, palette.LampIntensity * 0.8f, "ShrineLight");
    }

    /// <summary>
    /// ボス階の段壇を石畳で同心円状に覆う。
    /// <para>障害物を増やさないため判定のない平らな舗装だけを使う。</para>
    /// </summary>
    private static void PaveBossDais(FloorScope scope, float topRadius, float bottomRadius, float height)
    {
        const string BRICK = "Props/Paths/SM_Prop_Path_Brick_Group_01";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + BRICK + ".prefab");
        if (prefab == null)
        {
            Debug.LogWarning($"MAPARENA missing prefab {BRICK}");
            return;
        }

        var size = MeasurePrefab(BRICK);
        // 寸法が極端に小さい場合に配置数が膨らまないよう下限を持たせる。
        float width = Mathf.Max(size.x, 1f);
        float depth = Mathf.Max(size.z, 1f);
        float slope = Mathf.Atan2(height, bottomRadius - topRadius) * Mathf.Rad2Deg;
        var paving = CreateNode("BossDaisPaving", scope.Environment);

        for (float radius = depth * 0.5f; radius < bottomRadius; radius += depth)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(2f * Mathf.PI * radius / width));
            bool isOnSlope = radius > topRadius;
            float surface = isOnSlope
                ? height * (bottomRadius - radius) / (bottomRadius - topRadius)
                : height;
            for (int i = 0; i < count; i++)
            {
                float angle = i * (360f / count);
                var tile = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                tile.transform.SetParent(paving, false);
                tile.transform.rotation = Quaternion.Euler(isOnSlope ? slope : 0f, angle, 0f);
                var target = Polar(angle, radius, _baseY + surface + 0.02f);
                tile.transform.position += target - CalcBounds(tile).center;
                ApplyColliderPolicy(tile, ColliderPolicy.Decoration);
            }
        }
    }

    /// <summary>
    /// 10Fと同じ石と並びで、頂点を段壇の面に沿わせた舗装メッシュを作る。
    /// <para>像や噴水の下に隠れる輪は省く。当たり判定は付けない。</para>
    /// </summary>
    private static void PaveConformingDais(FloorScope scope, float topRadius, float bottomRadius, float height)
    {
        const string BRICK = "Props/Paths/SM_Prop_Path_Brick_Group_01";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + BRICK + ".prefab");
        if (prefab == null)
        {
            Debug.LogWarning($"MAPARENA missing prefab {BRICK}");
            return;
        }

        bool isCore = scope.Kind == FloorKind.CoreDefense;
        var centerSize = isCore
            ? MeasurePrefab("Environments/SM_Env_Fountain_01")
            : MeasurePrefab("Props/SM_Prop_Statue_Plinth_01") * 1.2f;
        float hiddenRadius = Mathf.Min(centerSize.x, centerSize.z) * 0.5f;

        var sample = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        sample.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var bounds = CalcBounds(sample);
        float width = Mathf.Max(bounds.size.x, 1f);
        float depth = Mathf.Max(bounds.size.z, 1f);
        var pivot = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        string baseName = isCore ? "DaisPavingCore" : "DaisPavingShrine";
        var renderers = GetDetailedRenderers(sample);
        int partIndex = 0;
        foreach (var renderer in renderers)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                continue;
            }

            var source = filter.sharedMesh;
            for (int subMesh = 0; subMesh < source.subMeshCount; subMesh++)
            {
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                int ring = 0;
                for (float radius = depth * 0.5f; radius < bottomRadius; radius += depth)
                {
                    ring++;
                    if (radius + depth * 0.5f <= hiddenRadius)
                    {
                        continue;
                    }

                    int count = Mathf.Max(1, Mathf.CeilToInt(2f * Mathf.PI * radius / width));
                    // 隣り合う石が必ず違う高さになるよう偶数にする。
                    count += count % 2;
                    for (int i = 0; i < count; i++)
                    {
                        float angle = i * (360f / count);
                        int layer = ring % 2 * 2 + i % 2;
                        var placement = Matrix4x4.TRS(Polar(angle, radius), Quaternion.Euler(0f, angle, 0f), Vector3.one)
                            * Matrix4x4.Translate(-pivot) * filter.transform.localToWorldMatrix;
                        AppendConformed(source, subMesh, placement,
                            PAVING_TOP_CLEARANCE + layer * PAVING_LAYER_STEP,
                            new Vector3(topRadius, bottomRadius, height), vertices, uvs, triangles);
                    }
                }

                var materials = renderer.sharedMaterials;
                var material = materials[Mathf.Min(subMesh, materials.Length - 1)];
                var mesh = SaveMesh($"{baseName}_{partIndex}", vertices, triangles,
                    uvs.Count == vertices.Count ? uvs : null);
                var paving = CreateMeshObject("DaisPaving", mesh, material, scope.Environment);
                paving.transform.position = new Vector3(0f, _baseY, 0f);
                partIndex++;
            }
        }

        Object.DestroyImmediate(sample);
    }

    /// <summary>LODがある場合は最も詳細な段だけを返し、形状の重複を避ける。</summary>
    private static Renderer[] GetDetailedRenderers(GameObject target)
    {
        var lodGroup = target.GetComponentInChildren<LODGroup>();
        if (lodGroup != null && lodGroup.lodCount > 0)
        {
            return lodGroup.GetLODs()[0].renderers;
        }

        return target.GetComponentsInChildren<Renderer>();
    }

    /// <summary>石1個分を追加し、各頂点の高さを段壇の面へ合わせる。</summary>
    /// <param name="daisShape">xが上面半径、yが下端半径、zが高さ。</param>
    private static void AppendConformed(Mesh source, int subMesh, Matrix4x4 placement, float lift, Vector3 daisShape,
        List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
    {
        var sourceVertices = source.vertices;
        var sourceUvs = source.uv;
        var indexMap = new Dictionary<int, int>();
        foreach (int index in source.GetTriangles(subMesh))
        {
            if (!indexMap.TryGetValue(index, out int mapped))
            {
                mapped = vertices.Count;
                indexMap.Add(index, mapped);
                var point = placement.MultiplyPoint3x4(sourceVertices[index]);
                // point.yは石の上面を0とした深さ。
                point.y += DaisSurfaceHeight(point.x, point.z, daisShape) + lift;
                vertices.Add(point);
                if (index < sourceUvs.Length)
                {
                    uvs.Add(sourceUvs[index]);
                }
            }

            triangles.Add(mapped);
        }
    }

    /// <summary>多角形の段壇面の高さを返す。床より低い裾では床の高さを返す。</summary>
    private static float DaisSurfaceHeight(float x, float z, Vector3 daisShape)
    {
        float sideAngle = 360f / DAIS_SIDES;
        float angle = Mathf.Atan2(x, z) * Mathf.Rad2Deg;
        float offset = Mathf.Repeat(angle, sideAngle) - sideAngle * 0.5f;
        // 面の法線方向の距離で測ると、多角形の辺の上でも面と一致する。
        float distance = Mathf.Sqrt(x * x + z * z) * Mathf.Cos(offset * Mathf.Deg2Rad);
        float apothemScale = Mathf.Cos(sideAngle * 0.5f * Mathf.Deg2Rad);
        float top = daisShape.x * apothemScale;
        float bottom = daisShape.y * apothemScale;
        float surface = daisShape.z * Mathf.Clamp01((bottom - distance) / (bottom - top));
        return Mathf.Max(surface, FLOOR_SURFACE_Y);
    }

    /// <summary>中間域の柱8本と篝火を置く。</summary>
    private static void BuildPillars(FloorScope scope)
    {
        const string PILLAR = "Castle/SM_Bld_Castle_Pillar_Stone_Round_01";
        float brazierRadius = scope.Variation == 2 ? 16.1f : 12.9f;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f + 22.5f;
            var position = Polar(angle, 14.5f);
            if (scope.Kind == FloorKind.Boss && (i == 1 || i == 5))
            {
                var pillar = Place(PILLAR, position, angle, scope.Props, ColliderPolicy.Solid, 1f, -2.4f);
                if (pillar != null)
                {
                    pillar.transform.rotation = Quaternion.Euler(0f, angle, 9f);
                }

                if (!_profile.IsRevised)
                {
                    Place("Environments/SM_Env_Rock_Chunk_01", Polar(angle + 8f, 12.8f), angle + 40f, scope.Props,
                        ColliderPolicy.Solid, 1.4f);
                }

                continue;
            }

            Place(PILLAR, position, angle, scope.Props, ColliderPolicy.Solid);
            Place("Props/BattleGround/SM_Prop_Camp_Brazier_01", Polar(angle, brazierRadius), angle, scope.Props,
                ColliderPolicy.Decoration, 1.4f);
        }
    }

    /// <summary>外周の遮蔽物と北門の像を置く。</summary>
    private static void BuildCover(FloorScope scope)
    {
        bool isOpenBoss = _profile.IsRevised && scope.Kind == FloorKind.Boss;
        // 出現点から離れる向きにだけ広げる。
        float spread = 11f + scope.Variation * 2f;
        float cartShift = scope.Variation > 0 ? (scope.Variation - 1.5f) * 10f : 0f;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            if (i % 2 == 0)
            {
                if (!isOpenBoss)
                {
                    Place("Props/SM_Prop_Crate_Stack_01", Polar(angle + spread, 17.6f), angle + 20f, scope.Props,
                        ColliderPolicy.Solid);
                    Place("Props/SM_Prop_Barrel_Stack_01", Polar(angle - spread, 17.6f), angle - 35f, scope.Props,
                        ColliderPolicy.Solid);
                }

                continue;
            }

            float cartAngle = angle + cartShift;
            if (_profile.IsRevised && i == 3)
            {
                if (isOpenBoss)
                {
                    continue;
                }

                // 階段入口の正面を空ける。
                cartAngle = 118f;
            }

            Place("Vehicles/SM_Veh_Cart_01", Polar(cartAngle, 17.8f), cartAngle + 90f, scope.Props, ColliderPolicy.Solid);
        }

        if (isOpenBoss)
        {
            return;
        }

        foreach (float sign in new[] { -1f, 1f, })
        {
            var position = new Vector3(sign * 4.6f, 0f, 16.5f);
            Place("Props/SM_Prop_Statue_Plinth_01", position, 180f, scope.Props, ColliderPolicy.Solid);
            Place("Props/SM_Prop_Statue_Knight_01", position, 180f, scope.Props, ColliderPolicy.Decoration, 1f, 1.87f);
        }
    }

    /// <summary>門の近くの街灯を置く。</summary>
    private static void BuildGateDecorations(FloorScope scope)
    {
        for (int gate = 0; gate < 4; gate++)
        {
            float angle = gate * 90f + 14f;
            Place("Props/SM_Prop_Street_Lamp_01", Polar(angle, _profile.Radius - 2.4f), angle + 180f, scope.Props,
                ColliderPolicy.Decoration);
        }
    }

    /// <summary>北、東、西の門からコアへ向かうレーンを作る。</summary>
    private static void BuildCoreLanes(FloorScope scope)
    {
        foreach (float angle in new[] { 0f, 90f, 270f, })
        {
            var direction = Polar(angle, 1f);
            var side = new Vector3(direction.z, 0f, -direction.x);
            foreach (float sign in new[] { -1f, 1f, })
            {
                var offset = side * (sign * 3.4f);
                BuildLaneFence(scope, direction, offset, angle);
                foreach (float distance in new[] { 13f, 18f, })
                {
                    Place("Castle/SM_Bld_Castle_Wall_Panel_Stone_01", direction * distance + offset, angle - 90f,
                        scope.Props, ColliderPolicy.Solid);
                }

                Place("Props/BattleGround/SM_Prop_Spike_Fortification_01", direction * 20.6f + side * (sign * 3.6f),
                    angle, scope.Props, ColliderPolicy.Solid, 1.3f);
                Place("Props/Banners/SM_Prop_Battle_Banner_03", direction * 10.6f + side * (sign * 3.6f),
                    angle + 180f, scope.Props, ColliderPolicy.Decoration, 1.3f);
            }
        }
    }

    /// <summary>レーン片側の柵を置く。V2の判定は調整できる箱にする。</summary>
    private static void BuildLaneFence(FloorScope scope, Vector3 direction, Vector3 offset, float angle)
    {
        for (float distance = 11.5f; distance <= 19.5f; distance += 2.47f)
        {
            var position = direction * distance + offset;
            Place("Props/SM_Prop_Fence_01", position, angle + 90f, scope.Props, ColliderPolicy.Decoration, 1.25f);
            if (_profile.IsRevised)
            {
                CreateBoxCollider("FenceCollider",
                    position + new Vector3(0f, _baseY + FENCE_COLLIDER_HEIGHT * 0.5f, 0f),
                    Quaternion.Euler(0f, angle, 0f),
                    new Vector3(FENCE_COLLIDER_THICKNESS, FENCE_COLLIDER_HEIGHT, FENCE_COLLIDER_LENGTH), scope.Props);
            }
        }
    }

    /// <summary>V2で景観が階段塔と重なる位置かどうか。</summary>
    private static bool IsInStairArea(float angle, float radius)
    {
        return _profile.IsRevised && radius < 50f && Mathf.Abs(Mathf.DeltaAngle(angle, STAIR_ANGLE)) < 18f;
    }

    /// <summary>単体シーンの外周景観を置く。</summary>
    private static void BuildScenery(FloorScope scope)
    {
        var random = new System.Random(1234 + scope.Floor);
        for (int i = 0; i < 42; i++)
        {
            float angle = (float)random.NextDouble() * 360f;
            float radius = 29f + (float)random.NextDouble() * 16f;
            float rotation = (float)random.NextDouble() * 360f;
            float scale = 0.85f + (float)random.NextDouble() * 0.5f;
            string prefab = "Environments/SM_Env_Tree_Round_01";
            if (scope.Kind == FloorKind.Boss)
            {
                prefab = i % 2 == 0 ? "Bonus/SM_Env_Tree_Burnt_01" : "Environments/SM_Env_Tree_Dead_01";
            }
            else if (i % 3 == 0)
            {
                prefab = "Environments/SM_Env_Bush_01";
                scale *= 0.8f;
            }

            if (!IsInStairArea(angle, radius))
            {
                Place(prefab, Polar(angle, radius), rotation, scope.Global, ColliderPolicy.Decoration, scale);
            }
        }

        for (int i = 0; i < 16; i++)
        {
            float angle = (float)random.NextDouble() * 360f;
            float radius = 27f + (float)random.NextDouble() * 20f;
            float rotation = (float)random.NextDouble() * 360f;
            float scale = 1.2f + (float)random.NextDouble() * 1.6f;
            if (!IsInStairArea(angle, radius))
            {
                Place("Environments/SM_Env_Rock_Chunk_01", Polar(angle, radius), rotation, scope.Global,
                    ColliderPolicy.Decoration, scale);
            }
        }

        for (int i = 0; i < 7; i++)
        {
            float angle = i * (360f / 7f) + 18f;
            Place("Generic/SM_Generic_Mountains_Grass_01", Polar(angle, 92f), angle + 180f, scope.Global,
                ColliderPolicy.Decoration, 1.7f);
        }
    }

    /// <summary>中層以上の浮遊球を置く。</summary>
    private static void BuildOrbs(FloorScope scope)
    {
        int count = scope.Palette.OrbCount;
        for (int i = 0; i < count; i++)
        {
            float angle = i * (360f / count) + 30f;
            Prim(PrimitiveType.Sphere, $"FloatOrb_{i}", Polar(angle, 18f, 8.5f + (i % 2) * 1.8f), Vector3.one * 1.1f,
                scope.Accent, scope.Environment, ColliderPolicy.Decoration);
        }
    }

    /// <summary>プレイヤー出現、身長目安、V2の到着点を置く。</summary>
    private static void BuildSpawns(FloorScope scope)
    {
        Marker(scope, new Vector3(0f, 0f, -16f), scope.PlayerMark, "PlayerSpawn");
        string guideName = _profile.IsRevised ? "DELETE_ME_HeightGuide_1.8m" : "PlayerScale_1.8m";
        var guide = Prim(PrimitiveType.Capsule, guideName, new Vector3(0f, 0.9f, -16f), new Vector3(0.6f, 0.9f, 0.6f),
            scope.PlayerMark, scope.Spawns, ColliderPolicy.Decoration);
        guide.isStatic = false;
        if (!_profile.IsRevised)
        {
            return;
        }

        guide.SetActive(false);
        CreateNode("FloorArrival", scope.Spawns,
            Polar(STAIR_ANGLE, ARRIVAL_RADIUS, _baseY + FLOOR_SURFACE_Y), STAIR_ANGLE + 180f);
    }

    /// <summary>ボスの接続点を置く。大きさや攻撃範囲は持たせない。</summary>
    private static void BuildBossPoints(FloorScope scope)
    {
        CreateNode("BossSpawn", scope.Spawns, new Vector3(0f, _baseY + 0.6f, 3f), 180f);
        // 中心からのz距離が各領域の境界半径を表す。
        CreateNode("BossRangeCenter", scope.Spawns, new Vector3(0f, _baseY, 8f));
        CreateNode("BossRangeMiddle", scope.Spawns, new Vector3(0f, _baseY, 15.5f));
        CreateNode("BossRangeOuter", scope.Spawns, new Vector3(0f, _baseY, _profile.Radius));

        var bossProps = CreateNode("BossProps", scope.Props);
        var introCamera = CreateNode("BossIntroCamera", bossProps, new Vector3(0f, _baseY + 4f, -12f));
        introCamera.LookAt(new Vector3(0f, _baseY + 2f, 3f));
        CreateNode("StairOpenPoint", bossProps,
            Polar(STAIR_ANGLE, _profile.Radius - 1f, _baseY + FLOOR_SURFACE_Y), STAIR_ANGLE);
    }

    /// <summary>階段入口の扉を作る。初期状態は開放。</summary>
    private static void BuildStairGate(FloorScope scope)
    {
        var closedMesh = CreateGateMesh("StairGateGrille", 0f, 1f);
        var retractedMesh = CreateGateMesh("StairGateRetracted", GATE_RETRACT_BOTTOM, GATE_RETRACT_SCALE);
        var iron = MakeMat("Tower", "GateIron", new Color(0.12f, 0.12f, 0.14f));
        var gate = CreateMeshObject($"StairGate_F{scope.Floor:D2}", closedMesh, iron, scope.Walls);
        gate.isStatic = false;
        gate.transform.position = Polar(STAIR_ANGLE,
            _profile.Radius * Mathf.Cos(StairOpeningHalfAngle() * Mathf.Deg2Rad), _baseY + FLOOR_SURFACE_Y);
        gate.transform.rotation = Quaternion.Euler(0f, STAIR_ANGLE, 0f);
        var collider = gate.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, STAIR_DOOR_HEIGHT * 0.5f, 0f);
        collider.size = new Vector3(STAIR_OPENING_WIDTH + 0.1f, STAIR_DOOR_HEIGHT, 0.3f);

        var stairGate = gate.AddComponent<StairGate>();
        stairGate.SetMeshes(closedMesh, retractedMesh);
        stairGate.Open();
        var renderer = gate.GetComponent<MeshRenderer>();
        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(collider);
        EditorUtility.SetDirty(stairGate);
        Debug.Log($"MAPARENA {gate.name} closed={stairGate.IsClosed} renderer={renderer.enabled} "
            + $"collider={collider.enabled} mesh={gate.GetComponent<MeshFilter>().sharedMesh.name}");

        // 入口の位置が分かるよう、開口部の両脇に旗を立てる。
        foreach (float sign in new[] { -1f, 1f, })
        {
            Place("Props/Banners/SM_Prop_Battle_Banner_03", TowerPoint(sign * (STAIR_OPENING_WIDTH * 0.5f + 0.8f), 0f, -1.5f), STAIR_ANGLE + 180f,
                scope.Props, ColliderPolicy.Decoration, 1.3f);
        }
    }

    /// <summary>格子のメッシュを作る。bottomとheightScaleで退避形状にする。</summary>
    private static Mesh CreateGateMesh(string name, float bottom, float heightScale)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        float half = STAIR_OPENING_WIDTH * 0.5f;
        for (float x = -half + 0.1f; x <= half; x += 0.4f)
        {
            AddBox(vertices, triangles, new Vector3(x - 0.05f, 0f, -0.05f), new Vector3(x + 0.05f, STAIR_DOOR_HEIGHT, 0.05f));
        }

        for (float y = 0.4f; y < STAIR_DOOR_HEIGHT; y += 0.9f)
        {
            AddBox(vertices, triangles, new Vector3(-half, y, -0.08f), new Vector3(half, y + 0.1f, 0.08f));
        }

        for (int i = 0; i < vertices.Count; i++)
        {
            var vertex = vertices[i];
            vertices[i] = new Vector3(vertex.x, bottom + vertex.y * heightScale, vertex.z);
        }

        return SaveMesh(name, vertices, triangles);
    }

    // ───────── 階段塔 ─────────

    /// <summary>塔の局所座標(x=接線方向、z=外向き)をワールド座標にする。</summary>
    private static Vector3 TowerPoint(float x, float y, float z)
    {
        var origin = Polar(STAIR_ANGLE, _profile.Radius + TOWER_GAP_FROM_RING);
        return origin + Quaternion.Euler(0f, STAIR_ANGLE, 0f) * new Vector3(x, 0f, z) + Vector3.up * y;
    }

    /// <summary>塔の局所座標の範囲を埋める箱を作る。描画しない場合は判定だけにする。</summary>
    private static void CreateTowerBox(string name, Transform parent, Vector3 min, Vector3 max, Material material)
    {
        var center = (min + max) * 0.5f;
        var size = max - min;
        var position = TowerPoint(center.x, center.y, center.z);
        var rotation = Quaternion.Euler(0f, STAIR_ANGLE, 0f);
        if (material == null)
        {
            CreateBoxCollider(name, position, rotation, size, parent);
            return;
        }

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.SetPositionAndRotation(position, rotation);
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        box.isStatic = true;
    }

    /// <summary>蹴上げの段数を返す(半階分)。</summary>
    private static int StairStepCount()
    {
        return Mathf.RoundToInt(_profile.FloorSpacing * 0.5f / STAIR_TARGET_RISER);
    }

    /// <summary>踊り場の奥行きを返す。階段の水平長の残りを両端で分ける。</summary>
    private static float StairLandingDepth()
    {
        return (TOWER_DEPTH - (StairStepCount() - 1) * STAIR_TREAD) * 0.5f;
    }

    /// <summary>半階分の階段の描画メッシュを作る。</summary>
    private static Mesh CreateFlightMesh(float width)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        int steps = StairStepCount();
        float riser = _profile.FloorSpacing * 0.5f / steps;
        float left = -width * 0.5f;
        float right = width * 0.5f;
        for (int i = 0; i < steps; i++)
        {
            float z = i * STAIR_TREAD;
            float low = i * riser;
            float high = low + riser;
            AddQuad(vertices, triangles, new Vector3(left, low, z), new Vector3(left, high, z),
                new Vector3(right, high, z), new Vector3(right, low, z));
            if (i < steps - 1)
            {
                AddQuad(vertices, triangles, new Vector3(left, high, z), new Vector3(left, high, z + STAIR_TREAD),
                    new Vector3(right, high, z + STAIR_TREAD), new Vector3(right, high, z));
            }
        }

        float run = (steps - 1) * STAIR_TREAD;
        float topUnderside = steps * riser - STAIR_RAMP_THICKNESS;
        AddQuad(vertices, triangles, new Vector3(left, topUnderside, run), new Vector3(left, -STAIR_RAMP_THICKNESS, 0f),
            new Vector3(right, -STAIR_RAMP_THICKNESS, 0f), new Vector3(right, topUnderside, run));
        return SaveMesh("StairFlight", vertices, triangles);
    }

    /// <summary>半階分の階段と斜面判定を置く。directionは外向きが1、内向きが-1。</summary>
    private static void BuildFlight(Transform parent, Material material, string name, float x, float startY,
        float startZ, float direction)
    {
        float width = TOWER_WIDTH * 0.5f - STAIR_SPINE_WIDTH * 0.5f;
        var flight = CreateMeshObject(name, CreateFlightMesh(width), material, parent);
        float yaw = direction > 0f ? STAIR_ANGLE : STAIR_ANGLE + 180f;
        flight.transform.SetPositionAndRotation(TowerPoint(x, startY, startZ), Quaternion.Euler(0f, yaw, 0f));

        // 段鼻を結ぶ斜面にするため、始点を踏面1段分手前に置く。
        var start = TowerPoint(x, startY, startZ - direction * STAIR_TREAD);
        var end = TowerPoint(x, startY + _profile.FloorSpacing * 0.5f,
            startZ + direction * (StairStepCount() - 1) * STAIR_TREAD);
        var rotation = Quaternion.LookRotation(end - start, Vector3.up);
        var center = (start + end) * 0.5f - rotation * Vector3.up * (STAIR_RAMP_THICKNESS * 0.5f)
            + Vector3.up * STAIR_RAMP_OFFSET_Y;
        CreateBoxCollider(name + "Ramp", center, rotation,
            new Vector3(width, STAIR_RAMP_THICKNESS, Vector3.Distance(start, end)), parent);
    }

    /// <summary>塔の左右と外側の壁を作る。</summary>
    private static void BuildTowerWalls(Transform parent, Material material, float bottom, float height)
    {
        float half = TOWER_WIDTH * 0.5f;
        float top = bottom + height;
        CreateTowerBox("SideWallLeft", parent, new Vector3(-half - TOWER_WALL_THICKNESS, bottom, 0f),
            new Vector3(-half, top, TOWER_DEPTH), material);
        CreateTowerBox("SideWallRight", parent, new Vector3(half, bottom, 0f),
            new Vector3(half + TOWER_WALL_THICKNESS, top, TOWER_DEPTH), material);
        CreateTowerBox("FarWall", parent, new Vector3(-half - TOWER_WALL_THICKNESS, bottom, TOWER_DEPTH),
            new Vector3(half + TOWER_WALL_THICKNESS, top, TOWER_DEPTH + TOWER_WALL_THICKNESS), material);
    }

    /// <summary>上り階段がない踊り場で、吹き抜け側への落下を防ぐ。</summary>
    private static void BuildTopBarrier(Transform parent, Material material, float surfaceY)
    {
        float depth = StairLandingDepth();
        CreateTowerBox("TopBarrier", parent, new Vector3(STAIR_SPINE_WIDTH * 0.5f, surfaceY, depth),
            new Vector3(TOWER_WIDTH * 0.5f, surfaceY + TOP_BARRIER_HEIGHT, depth + 0.2f), material);
    }

    /// <summary>1階分の階段塔を作る。上り階段がない場合は踊り場を柵で閉じる。</summary>
    private static void BuildStairSection(Transform tower, Material material, int floor, float baseY, bool hasUpFlight)
    {
        var section = CreateNode($"Section_F{floor:D2}", tower);
        float half = TOWER_WIDTH * 0.5f;
        float depth = StairLandingDepth();
        float rise = _profile.FloorSpacing * 0.5f;
        float surface = baseY + FLOOR_SURFACE_Y + 0.005f;
        float height = hasUpFlight ? _profile.FloorSpacing : WALL_TIER_HEIGHT * 2f;

        // 最下段と1Fは吹き抜けの下にも床を敷く。
        float landingDepth = Mathf.Approximately(baseY, 0f) ? TOWER_DEPTH : depth;
        CreateTowerBox("EntranceLanding", section, new Vector3(-half, surface - 0.3f, 0f),
            new Vector3(half, surface, landingDepth), material);
        BuildTowerWalls(section, material, baseY, height);

        float openingHalf = STAIR_OPENING_WIDTH * 0.5f;
        foreach (float sign in new[] { -1f, 1f, })
        {
            float inner = sign * openingHalf;
            float outer = sign * half;
            CreateTowerBox("FrontWall", section,
                new Vector3(Mathf.Min(inner, outer), baseY, -TOWER_WALL_THICKNESS),
                new Vector3(Mathf.Max(inner, outer), baseY + WALL_TIER_HEIGHT, 0f), material);
            // 城壁と塔の隙間から落ちないよう、通路の両脇を塞ぐ。
            float edge = sign * (openingHalf + TOWER_WALL_THICKNESS);
            CreateTowerBox("PassageGuard", section,
                new Vector3(Mathf.Min(inner, edge), baseY, -1.2f),
                new Vector3(Mathf.Max(inner, edge), baseY + WALL_TIER_HEIGHT, 0f), null);
        }

        CreateTowerBox("FrontWallUpper", section,
            new Vector3(-half, baseY + WALL_TIER_HEIGHT, -TOWER_WALL_THICKNESS),
            new Vector3(half, baseY + height, 0f), material);

        float spineHalf = STAIR_SPINE_WIDTH * 0.5f;
        CreateTowerBox("CenterSpine", section, new Vector3(-spineHalf, baseY, depth),
            new Vector3(spineHalf, baseY + height, TOWER_DEPTH - depth), material);

        if (!hasUpFlight)
        {
            BuildTopBarrier(section, material, surface);
            return;
        }

        float flightX = TOWER_WIDTH * 0.25f + spineHalf * 0.5f;
        CreateTowerBox("HalfLanding", section, new Vector3(-half, surface + rise - 0.3f, TOWER_DEPTH - depth),
            new Vector3(half, surface + rise, TOWER_DEPTH), material);
        BuildFlight(section, material, "FlightLower", flightX, surface, depth, 1f);
        BuildFlight(section, material, "FlightUpper", -flightX, surface + rise, TOWER_DEPTH - depth, -1f);
        if (Mathf.Approximately(baseY, 0f))
        {
            float wallZ = depth + UNDER_STAIR_WALL_OFFSET;
            CreateTowerBox("UnderStairWall", section, new Vector3(spineHalf, surface, wallZ),
                new Vector3(half, surface + UNDER_STAIR_WALL_HEIGHT, wallZ + 0.2f), material);
        }
    }

    /// <summary>単体シーン用の閉じた最上部を作る。</summary>
    private static void BuildStairCap(Transform tower, Material material, float baseY)
    {
        var cap = CreateNode("Cap", tower);
        float half = TOWER_WIDTH * 0.5f;
        float surface = baseY + FLOOR_SURFACE_Y + 0.005f;
        CreateTowerBox("CapLanding", cap, new Vector3(-half, surface - 0.3f, 0f),
            new Vector3(half, surface, StairLandingDepth()), material);
        CreateTowerBox("CapFrontWall", cap, new Vector3(-half, baseY, -TOWER_WALL_THICKNESS),
            new Vector3(half, baseY + CAP_HEIGHT, 0f), material);
        BuildTowerWalls(cap, material, baseY, CAP_HEIGHT);
        BuildTopBarrier(cap, material, surface);
    }

    // ───────── 階段塔の外装 ─────────

    /// <summary>外壁、隅の丸柱、水平帯、旗で階段塔を城郭風にする。</summary>
    private static void DecorateStairTower(Transform tower, float bottom, float height, bool hasFrontFace)
    {
        _baseY = 0f;
        var exterior = CreateNode("Exterior", tower);
        float sideX = TOWER_WIDTH * 0.5f + TOWER_WALL_THICKNESS;
        float farZ = TOWER_DEPTH + TOWER_WALL_THICKNESS;
        float cladDepth = CladdingDepth();
        foreach (float sign in new[] { -1f, 1f, })
        {
            CladWall(exterior, new Vector3(sign * sideX, bottom, 0f), new Vector3(sign * sideX, bottom, farZ),
                sign * 90f, height);
        }

        CladWall(exterior, new Vector3(-sideX, bottom, farZ), new Vector3(sideX, bottom, farZ), 0f, height);
        // 塔シーンでは上段城壁が手前面を隠すため、単体シーンだけ張る。
        if (hasFrontFace)
        {
            float frontY = bottom + WALL_TIER_HEIGHT;
            CladWall(exterior, new Vector3(-sideX, frontY, -TOWER_WALL_THICKNESS),
                new Vector3(sideX, frontY, -TOWER_WALL_THICKNESS), 180f, height - WALL_TIER_HEIGHT);
        }

        // 内側へはみ出さないよう、丸柱の中心は半径以上外へ置く。
        float turretX = sideX + Mathf.Max(cladDepth * 0.5f, TURRET_DIAMETER * 0.5f);
        foreach (float sign in new[] { -1f, 1f, })
        {
            foreach (float z in new[] { 1f, farZ + cladDepth * 0.5f, })
            {
                PlaceFitted("Castle/SM_Bld_Castle_Pillar_Stone_Round_01",
                    TowerPoint(sign * turretX, bottom + height * 0.5f, z), STAIR_ANGLE,
                    new Vector3(TURRET_DIAMETER, height, TURRET_DIAMETER), exterior);
            }
        }

        var stone = MakeMat("Tower", "Stone", new Color(0.52f, 0.49f, 0.50f), null, true);
        float band = cladDepth + 0.25f;
        foreach (float y in new[] { bottom, bottom + height * 0.5f, })
        {
            CreateDecorationBox("BandLeft", exterior, new Vector3(-sideX - band, y, 0f),
                new Vector3(-sideX, y + 0.35f, farZ), stone);
            CreateDecorationBox("BandRight", exterior, new Vector3(sideX, y, 0f),
                new Vector3(sideX + band, y + 0.35f, farZ), stone);
            CreateDecorationBox("BandFar", exterior, new Vector3(-sideX - band, y, farZ),
                new Vector3(sideX + band, y + 0.35f, farZ + band), stone);
        }

        Place("Props/Banners/SM_Prop_Banner_01", TowerPoint(0f, 0f, farZ + cladDepth + 0.3f), STAIR_ANGLE, exterior,
            ColliderPolicy.Decoration, 2f, bottom + height * 0.5f + 0.6f);
    }

    /// <summary>面の長さから列数を決め、壁Prefabの引き伸ばしを抑えて覆う。</summary>
    private static void CladWall(Transform parent, Vector3 from, Vector3 to, float localYaw, float height)
    {
        float length = Vector3.Distance(from, to);
        int columns = Mathf.Max(1, Mathf.RoundToInt(length / CLADDING_COLUMN_WIDTH));
        for (int column = 0; column < columns; column++)
        {
            CladFace(parent, Vector3.Lerp(from, to, (column + 0.5f) / columns), localYaw, length / columns, height);
        }
    }

    /// <summary>1面を段に分けて壁Prefabで覆う。上の段は矢狭間と灯りのある窓にする。</summary>
    private static void CladFace(Transform parent, Vector3 localBase, float localYaw, float width, float height)
    {
        int rows = Mathf.Max(1, Mathf.RoundToInt(height / CLADDING_ROW_HEIGHT));
        float rowHeight = height / rows;
        float yaw = STAIR_ANGLE + localYaw;
        var normal = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        var window = MakeWindowMaterial();
        for (int row = 0; row < rows; row++)
        {
            bool hasWindow = row % 2 == 1 || rows == 1;
            var center = TowerPoint(localBase.x, localBase.y + rowHeight * (row + 0.5f), localBase.z);
            string prefab = hasWindow
                ? "Castle/SM_Bld_Castle_Wall_Arrowslit_01"
                : "Castle/SM_Bld_Castle_Wall_04";
            PlaceFitted(prefab, center + normal * CLADDING_GAP, yaw, new Vector3(width, rowHeight, 0f), parent, normal);
            if (!hasWindow)
            {
                continue;
            }

            var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pane.name = "WindowPane";
            pane.transform.SetParent(parent, false);
            pane.transform.SetPositionAndRotation(center + normal * 0.015f, Quaternion.Euler(0f, yaw, 0f));
            pane.transform.localScale = new Vector3(0.8f, 1.8f, 0.02f);
            pane.GetComponent<Renderer>().sharedMaterial = window;
            pane.isStatic = true;
            Object.DestroyImmediate(pane.GetComponent<Collider>());
        }
    }

    /// <summary>
    /// Prefabの実寸を測り、指定寸法に合わせて配置する。判定は外す。
    /// <para>sizeのzが0なら奥行きは変えない。outwardを指定すると背面をpointに合わせる。</para>
    /// </summary>
    private static void PlaceFitted(string relativePath, Vector3 point, float yaw, Vector3 size, Transform parent,
        Vector3 outward = default)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + relativePath + ".prefab");
        if (prefab == null)
        {
            Debug.LogWarning($"MAPARENA missing prefab {relativePath}");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var natural = CalcBounds(instance).size;
        if (natural.x < 0.01f || natural.y < 0.01f || natural.z < 0.01f)
        {
            Debug.LogWarning($"MAPARENA unusable bounds {relativePath}");
            Object.DestroyImmediate(instance);
            return;
        }

        float depthScale = size.z > 0f ? size.z / natural.z : 1f;
        instance.transform.localScale = Vector3.Scale(instance.transform.localScale,
            new Vector3(size.x / natural.x, size.y / natural.y, depthScale));
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var target = point + outward * (natural.z * depthScale * 0.5f);
        instance.transform.position += target - CalcBounds(instance).center;
        ApplyColliderPolicy(instance, ColliderPolicy.Decoration);
    }

    /// <summary>外装に使う壁Prefabの奥行きを返す。</summary>
    private static float CladdingDepth()
    {
        return MeasurePrefab("Castle/SM_Bld_Castle_Wall_04").z;
    }

    /// <summary>回転も拡大もしない状態のPrefabの実寸を返す。見つからない場合はゼロ。</summary>
    private static Vector3 MeasurePrefab(string relativePath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + relativePath + ".prefab");
        if (prefab == null)
        {
            Debug.LogWarning($"MAPARENA missing prefab {relativePath}");
            return Vector3.zero;
        }

        var sample = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        sample.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var size = CalcBounds(sample).size;
        Object.DestroyImmediate(sample);
        return size;
    }

    /// <summary>塔の局所座標の範囲を埋める装飾用の箱を作る。</summary>
    private static void CreateDecorationBox(string name, Transform parent, Vector3 min, Vector3 max, Material material)
    {
        var center = (min + max) * 0.5f;
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.SetPositionAndRotation(TowerPoint(center.x, center.y, center.z),
            Quaternion.Euler(0f, STAIR_ANGLE, 0f));
        box.transform.localScale = max - min;
        box.GetComponent<Renderer>().sharedMaterial = material;
        box.isStatic = true;
        Object.DestroyImmediate(box.GetComponent<Collider>());
    }

    /// <summary>階段塔の頂部に切妻屋根と旗を載せる。</summary>
    private static void BuildStairRoof(Transform tower, float topY)
    {
        _baseY = 0f;
        float overhang = CladdingDepth() + ROOF_OVERHANG;
        float x = TOWER_WIDTH * 0.5f + TOWER_WALL_THICKNESS + overhang;
        float near = -TOWER_WALL_THICKNESS - overhang;
        float far = TOWER_DEPTH + TOWER_WALL_THICKNESS + overhang;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        AddQuad(vertices, triangles, new Vector3(-x, 0f, far), new Vector3(0f, ROOF_HEIGHT, far),
            new Vector3(0f, ROOF_HEIGHT, near), new Vector3(-x, 0f, near));
        AddQuad(vertices, triangles, new Vector3(x, 0f, near), new Vector3(0f, ROOF_HEIGHT, near),
            new Vector3(0f, ROOF_HEIGHT, far), new Vector3(x, 0f, far));
        AddTriangle(vertices, triangles, new Vector3(-x, 0f, near), new Vector3(0f, ROOF_HEIGHT, near),
            new Vector3(x, 0f, near));
        AddTriangle(vertices, triangles, new Vector3(x, 0f, far), new Vector3(0f, ROOF_HEIGHT, far),
            new Vector3(-x, 0f, far));

        var material = MakeMat("Tower", "Roof", new Color(0.45f, 0.15f, 0.12f), null, true);
        var roof = CreateMeshObject("StairRoof", SaveMesh("StairRoof", vertices, triangles), material, tower);
        roof.transform.SetPositionAndRotation(TowerPoint(0f, topY, 0f), Quaternion.Euler(0f, STAIR_ANGLE, 0f));
        Place("Props/Banners/SM_Prop_Battle_Banner_03", TowerPoint(0f, 0f, TOWER_DEPTH * 0.5f), STAIR_ANGLE, tower,
            ColliderPolicy.Decoration, 2f, topY + ROOF_HEIGHT - 0.2f);
    }

    /// <summary>表から見て時計回りの三角形を追加する。</summary>
    private static void AddTriangle(List<Vector3> vertices, List<int> triangles, Vector3 left, Vector3 top, Vector3 right)
    {
        int start = vertices.Count;
        vertices.Add(left);
        vertices.Add(top);
        vertices.Add(right);
        triangles.AddRange(new[] { start, start + 1, start + 2, });
    }

    /// <summary>窓の発光マテリアルを返す。</summary>
    private static Material MakeWindowMaterial()
    {
        return MakeMat("Tower", "Window", new Color(1f, 0.72f, 0.30f), new Color(0.85f, 0.45f, 0.10f), true);
    }

    // ───────── 外殻 ─────────

    /// <summary>非アクティブ階用の外殻(外周壁、床の縁、窓帯)を作る。内装、灯り、判定はない。</summary>
    private static GameObject BuildShell(Transform shellRoot, Material stone, int floor, float baseY)
    {
        var shell = CreateNode($"Shell_F{floor:D2}", shellRoot);
        float radius = _profile.Radius;
        float half = StairOpeningHalfAngle();
        float from = STAIR_ANGLE + half;
        float to = STAIR_ANGLE + 360f - half;

        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        AddArc(vertices, triangles, radius - 0.5f, radius + 0.5f, 0f, WALL_TIER_HEIGHT, from, to);
        AddArc(vertices, triangles, radius - 0.5f, radius + 0.5f, WALL_TIER_HEIGHT, WALL_TIER_HEIGHT * 2f, 0f, 360f);
        CreateMeshObject("ShellWall", SaveMesh("ShellWall", vertices, triangles), stone, shell);

        vertices = new List<Vector3>();
        triangles = new List<int>();
        AddArc(vertices, triangles, radius, radius + 1.5f, -2.95f, FLOOR_SURFACE_Y, 0f, 360f);
        CreateMeshObject("ShellSlabEdge", SaveMesh("ShellSlabEdge", vertices, triangles), stone, shell);

        vertices = new List<Vector3>();
        triangles = new List<int>();
        for (int i = 0; i < WALL_SEGMENTS; i++)
        {
            float angle = i * (360f / WALL_SEGMENTS);
            AddArc(vertices, triangles, radius + 0.5f, radius + 0.56f, 6.4f, 8f, angle - 1.5f, angle + 1.5f);
        }

        CreateMeshObject("ShellWindows", SaveMesh("ShellWindows", vertices, triangles), MakeWindowMaterial(), shell);
        shell.position = new Vector3(0f, baseY, 0f);
        return shell.gameObject;
    }

    // ───────── 塔 ─────────

    /// <summary>塔シーン共通の照明、地面、遠景を作る。</summary>
    private static void BuildTowerBackdrop(Transform parent, Palette palette)
    {
        BuildLighting(parent, palette, palette.Ambient * 1.45f, 0.0016f);
        _baseY = 0f;
        Prim(PrimitiveType.Cylinder, "GroundGrass", new Vector3(0f, -0.55f, 0f), new Vector3(190f, 0.5f, 190f),
            LoadGroundMaterial("Grass"), parent, ColliderPolicy.Decoration);
        var random = new System.Random(777);
        for (int i = 0; i < 40; i++)
        {
            float angle = (float)random.NextDouble() * 360f;
            float radius = 34f + (float)random.NextDouble() * 26f;
            float rotation = (float)random.NextDouble() * 360f;
            float scale = 0.9f + (float)random.NextDouble() * 0.5f;
            if (!IsInStairArea(angle, radius))
            {
                Place("Environments/SM_Env_Tree_Round_01", Polar(angle, radius), rotation, parent,
                    ColliderPolicy.Decoration, scale);
            }
        }

        for (int i = 0; i < 7; i++)
        {
            float angle = i * (360f / 7f) + 18f;
            Place("Generic/SM_Generic_Mountains_Grass_01", Polar(angle, 98f), angle + 180f, parent,
                ColliderPolicy.Decoration, 1.8f);
        }
    }

    /// <summary>階の下面と、次の階まで届く控え柱を作る。</summary>
    private static void BuildTerraceSupport(Transform parent, Material stone, float levelY, bool hasPillars)
    {
        _baseY = 0f;
        Prim(PrimitiveType.Cylinder, "TerraceUnderside", new Vector3(0f, levelY - 2.6f, 0f),
            new Vector3(45f, 0.8f, 45f), stone, parent, ColliderPolicy.Decoration);
        if (!hasPillars)
        {
            return;
        }

        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f + 22.5f;
            Place("Castle/SM_Bld_Castle_Pillar_Stone_Round_01", Polar(angle, _profile.Radius + 1.6f), angle, parent,
                ColliderPolicy.Decoration, _profile.FloorSpacing / 5f, levelY);
        }
    }

    /// <summary>旧仕様の4階積み上げを生成する。</summary>
    private static void BuildLegacyTower()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var palette = PaletteForFloor(5);
        var tower = CreateNode("Tower", null);
        var stone = MakeMat("Tower", "Stone", new Color(0.52f, 0.49f, 0.50f));
        MakeMat("Tower", "Window", new Color(1f, 0.72f, 0.30f), new Color(0.85f, 0.45f, 0.10f));
        BuildTowerBackdrop(tower, palette);

        float spacing = _profile.FloorSpacing;
        for (int level = 0; level < standaloneFloors.Length; level++)
        {
            BuildTerraceSupport(tower, stone, level * spacing, level < standaloneFloors.Length - 1);
        }

        for (int level = 0; level < standaloneFloors.Length; level++)
        {
            BuildFloor(standaloneFloors[level], level * spacing, false, level == standaloneFloors.Length - 1);
        }

        var camera = CreateViewCamera(tower, palette, 500f);
        Shoot(camera, new Vector3(2f, spacing + 2.6f, -15.5f), new Vector3(0f, spacing + 2.5f, 10f), "Tower4_F05eye.png");
        Shoot(camera, new Vector3(54f, 86f, -62f), new Vector3(0f, 20f, 0f), "Tower4_oblique.png");
        Shoot(camera, new Vector3(74f, 40f, -98f), new Vector3(0f, 26f, 0f), "Tower4_side.png");
        SaveScene("MapTower_Stack4");
    }

    /// <summary>V2の10階塔を生成する。初期表示は1Fと2Fだけ詳細。</summary>
    private static void BuildRevisedTower()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var palette = PaletteForFloor(5);
        var global = CreateNode("Global", null);
        var shellRoot = CreateNode("Shell", null);
        var structure = CreateNode("Structure", shellRoot);
        var stairTower = CreateNode("StairTower", null);
        var stone = MakeMat("Tower", "Stone", new Color(0.52f, 0.49f, 0.50f), null, true);
        BuildTowerBackdrop(global, palette);

        for (int floor = 1; floor <= FLOOR_COUNT; floor++)
        {
            float levelY = (floor - 1) * _profile.FloorSpacing;
            bool isTop = floor == FLOOR_COUNT;
            bool isDetailed = floor <= INITIAL_DETAIL_FLOOR_COUNT;
            BuildTerraceSupport(structure, stone, levelY, !isTop);
            var scope = BuildFloor(floor, levelY, false, isTop);
            scope.Root.gameObject.SetActive(isDetailed);
            BuildShell(shellRoot, stone, floor, levelY).SetActive(!isDetailed);
            BuildStairSection(stairTower, stone, floor, levelY, !isTop);
            float exteriorHeight = isTop ? WALL_TIER_HEIGHT * 2f : _profile.FloorSpacing;
            DecorateStairTower(stairTower, levelY, exteriorHeight, false);
            if (isTop)
            {
                BuildStairRoof(stairTower, levelY + exteriorHeight);
            }
        }

        _baseY = 0f;
        float height = _profile.FloorSpacing * FLOOR_COUNT;
        var target = new Vector3(0f, height * 0.45f, 0f);
        var camera = CreateViewCamera(global, palette, 800f);
        Shoot(camera, new Vector3(2f, 2.6f, -15.5f), new Vector3(0f, 2.5f, 10f), "Tower10_F01eye_V2.png");
        Shoot(camera, new Vector3(130f, 110f, -150f), target, "Tower10_oblique_V2.png");
        Shoot(camera, new Vector3(160f, 70f, -160f), target, "Tower10_side_V2.png");
        SaveScene(TOWER_SCENE_NAME);
    }

    // ───────── 撮影と保存 ─────────

    /// <summary>確認用カメラを作る。MainCameraタグは付けない。</summary>
    private static Camera CreateViewCamera(Transform parent, Palette palette, float farClip)
    {
        var camera = CreateNode("MapCamera", parent).gameObject.AddComponent<Camera>();
        camera.fieldOfView = 50f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = palette.Sky;
        camera.farClipPlane = farClip;
        return camera;
    }

    /// <summary>カメラを移動して撮影する。最後の位置がシーンに保存される。</summary>
    private static void Shoot(Camera camera, Vector3 position, Vector3 target, string fileName)
    {
        camera.transform.position = position;
        camera.transform.LookAt(target);
        Render(camera, fileName);
    }

    /// <summary>画像を書き出し、マテリアル欠落を示すピンク画素数を記録する。</summary>
    private static void Render(Camera camera, string fileName)
    {
        const int WIDTH = 1280;
        const int HEIGHT = 720;
        var renderTexture = new RenderTexture(WIDTH, HEIGHT, 24);
        camera.targetTexture = renderTexture;
        camera.Render();
        camera.Render();
        RenderTexture.active = renderTexture;
        var image = new Texture2D(WIDTH, HEIGHT, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, WIDTH, HEIGHT), 0, 0);
        image.Apply();
        int pinkCount = 0;
        foreach (var pixel in image.GetPixels())
        {
            if (pixel.r > 0.9f && pixel.g < 0.1f && pixel.b > 0.9f)
            {
                pinkCount++;
            }
        }

        File.WriteAllBytes(Path.Combine(_profile.RenderFolder, fileName), image.EncodeToPNG());
        Debug.Log($"MAPARENA rendered {fileName} pinkPixels={pinkCount}");
        camera.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(renderTexture);
    }

    /// <summary>開いているシーンを保存する。</summary>
    private static void SaveScene(string sceneName)
    {
        string path = ScenePath(sceneName);
        if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path))
        {
            Debug.LogError($"MAPARENA failed to save {path}");
            return;
        }

        Debug.Log($"MAPARENA saved {path}");
    }
}
