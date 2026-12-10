using ParkourTag.Movement;
using UnityEditor;
using UnityEngine;

namespace ParkourTag.Editor
{
    /// <summary>
    /// Builds the greybox movement course in the open scene. Each lane exercises one group of moves.
    /// All dimensions are chosen against the default MovementSettings so every move triggers:
    /// vault (0.45-1.25 m, under 1.6 m deep), mantle (up to 1.4 m above the feet), ledge grab
    /// (up to 2.4 m above the feet), wall run (walls taller than the body), roll (drops over ~3 m).
    /// </summary>
    internal static class MovementTestCourseBuilder
    {
        const float FloorSize = 140f;
        const float FloorThickness = 1f;
        const float WallThickness = 0.5f;
        const float TallWallHeight = 5f;
        const float PadThickness = 0.2f;
        const float PadSize = 2.5f;

        static readonly Color FloorColor = new Color(0.32f, 0.33f, 0.36f);
        static readonly Color ObstacleColor = new Color(0.95f, 0.55f, 0.15f);
        static readonly Color WallColor = new Color(0.25f, 0.45f, 0.85f);
        static readonly Color PlatformColor = new Color(0.6f, 0.6f, 0.65f);
        static readonly Color PadColor = new Color(0.1f, 0.9f, 0.9f);

        static Material floorMaterial, obstacleMaterial, wallMaterial, platformMaterial, padMaterial;
        static Transform root;

        /// <summary>Builds the course and returns the spawn point.</summary>
        public static Transform Build()
        {
            floorMaterial = LoadOrCreateMaterial("Floor", FloorColor);
            obstacleMaterial = LoadOrCreateMaterial("Obstacle", ObstacleColor);
            wallMaterial = LoadOrCreateMaterial("Wall", WallColor);
            platformMaterial = LoadOrCreateMaterial("Platform", PlatformColor);
            padMaterial = LoadOrCreateMaterial("JumpPad", PadColor);

            root = new GameObject("MovementCourse").transform;
            Block("Floor", new Vector3(0f, -FloorThickness * 0.5f, 0f), new Vector3(FloorSize, FloorThickness, FloorSize), floorMaterial);

            BuildVaultAndClimbLane(new Vector3(0f, 0f, 0f));
            BuildWallRunLane(new Vector3(-16f, 0f, 0f));
            BuildWallKickChainLane(new Vector3(-36f, 0f, 0f));
            BuildSlopeAndDropLane(new Vector3(18f, 0f, 0f));

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root, false);
            spawn.position = new Vector3(0f, 0.05f, -42f);
            spawn.rotation = Quaternion.identity;
            return spawn;
        }

        /// <summary>
        /// Thin fence, low box, deep crate, chest wall, a wall to climb and mantle, then a wall too
        /// tall to mantle: climbing it ends in a ledge hang along its width for shimmy practice.
        /// </summary>
        static void BuildVaultAndClimbLane(Vector3 origin)
        {
            Block("Vault_ThinFence_1.0m", origin + new Vector3(0f, 0.5f, -30f), new Vector3(5f, 1f, 0.3f), obstacleMaterial);
            Block("Vault_Box_0.9m", origin + new Vector3(0f, 0.45f, -20f), new Vector3(5f, 0.9f, 1.2f), obstacleMaterial);
            Block("StepMantle_Crate_1.2m", origin + new Vector3(0f, 0.6f, -9f), new Vector3(5f, 1.2f, 3f), obstacleMaterial);
            Block("JumpMantle_Wall_1.8m", origin + new Vector3(0f, 0.9f, 3f), new Vector3(5f, 1.8f, 2f), obstacleMaterial);
            Block("ClimbMantle_Wall_3.2m", origin + new Vector3(0f, 1.6f, 16f), new Vector3(5f, 3.2f, 2f), wallMaterial);
            Block("ClimbHang_ShimmyWall_5m", origin + new Vector3(0f, 2.5f, 30f), new Vector3(12f, 5f, 4f), wallMaterial);
        }

        /// <summary>Two parallel walls for wall runs and wall-to-wall jumps, plus one long solo wall.</summary>
        static void BuildWallRunLane(Vector3 origin)
        {
            const float corridorHalfWidth = 3f;
            const float corridorLength = 26f;
            const float soloWallOffset = -7f;
            const float soloWallLength = 34f;

            Block("WallRun_Left", origin + new Vector3(-corridorHalfWidth, TallWallHeight * 0.5f, 0f),
                new Vector3(WallThickness, TallWallHeight, corridorLength), wallMaterial);
            Block("WallRun_Right", origin + new Vector3(corridorHalfWidth, TallWallHeight * 0.5f, 0f),
                new Vector3(WallThickness, TallWallHeight, corridorLength), wallMaterial);
            Block("WallRun_Solo", origin + new Vector3(soloWallOffset, TallWallHeight * 0.5f, 0f),
                new Vector3(WallThickness, TallWallHeight, soloWallLength), wallMaterial);
        }

        /// <summary>Staggered walls on alternating sides for wall-jump chains.</summary>
        static void BuildWallKickChainLane(Vector3 origin)
        {
            const int wallCount = 6;
            const float sideOffset = 3f;
            const float spacing = 8f;
            const float wallLength = 7f;
            const float startZ = -24f;

            for (int i = 0; i < wallCount; i++)
            {
                float side = i % 2 == 0 ? -sideOffset : sideOffset;
                Block($"Chain_Wall_{i}", origin + new Vector3(side, TallWallHeight * 0.5f, startZ + i * spacing),
                    new Vector3(WallThickness, TallWallHeight, wallLength), wallMaterial);
            }
        }

        /// <summary>A launch tower with a long slide ramp, and a 6 m drop tower for roll practice.</summary>
        static void BuildSlopeAndDropLane(Vector3 origin)
        {
            const float towerHeight = 4f;
            const float towerSize = 8f;
            const float towerZ = 26f;
            const float rampLength = 22f;
            const float rampThickness = 0.5f;
            const float padTilt = -20f;
            const float padOffsetFromTower = 2.5f;
            const float dropTowerHeight = 6f;
            const float dropTowerSize = 4f;
            const float dropTowerX = 10f;
            const float dropPadLaunchSpeed = 20f;

            // Launch tower and ramp sloping down toward -Z.
            Block("Slide_Tower_4m", origin + new Vector3(0f, towerHeight * 0.5f, towerZ),
                new Vector3(towerSize, towerHeight, towerSize), platformMaterial);

            float rampTopZ = towerZ - towerSize * 0.5f;
            float angle = Mathf.Atan2(towerHeight, rampLength) * Mathf.Rad2Deg;
            float slopeLength = Mathf.Sqrt(rampLength * rampLength + towerHeight * towerHeight);
            Quaternion rampRotation = Quaternion.Euler(-angle, 0f, 0f);
            Vector3 rampTopMid = origin + new Vector3(0f, towerHeight * 0.5f, rampTopZ - rampLength * 0.5f);
            Vector3 rampCenter = rampTopMid - rampRotation * Vector3.up * (rampThickness * 0.5f);
            Block("Slide_Ramp", rampCenter, new Vector3(towerSize, rampThickness, slopeLength), platformMaterial, rampRotation);

            JumpPadAt("Pad_To_SlideTower", origin + new Vector3(0f, PadThickness * 0.5f, towerZ + towerSize * 0.5f + padOffsetFromTower),
                Quaternion.Euler(padTilt, 0f, 0f));

            // Drop tower: land from 6 m to practise the roll (press crouch just before touchdown).
            Vector3 dropTower = origin + new Vector3(dropTowerX, dropTowerHeight * 0.5f, towerZ);
            Block("Roll_DropTower_6m", dropTower, new Vector3(dropTowerSize, dropTowerHeight, dropTowerSize), platformMaterial);
            var pad = JumpPadAt("Pad_To_DropTower",
                origin + new Vector3(dropTowerX, PadThickness * 0.5f, towerZ + dropTowerSize * 0.5f + padOffsetFromTower),
                Quaternion.Euler(padTilt, 0f, 0f));
            var serializedPad = new SerializedObject(pad);
            serializedPad.FindProperty("launchSpeed").floatValue = dropPadLaunchSpeed;
            serializedPad.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Block(string name, Vector3 center, Vector3 size, Material material, Quaternion? rotation = null)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(root, false);
            block.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(block, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return block;
        }

        static JumpPad JumpPadAt(string name, Vector3 position, Quaternion rotation)
        {
            GameObject pad = Block(name, position, new Vector3(PadSize, PadThickness, PadSize), padMaterial, rotation);
            GameObjectUtility.SetStaticEditorFlags(pad, 0);
            pad.GetComponent<Collider>().isTrigger = true;
            return pad.AddComponent<JumpPad>();
        }

        static Material LoadOrCreateMaterial(string name, Color color)
        {
            string path = $"{ParkourProjectSetup.MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { color = color };
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
