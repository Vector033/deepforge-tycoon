using System.Collections.Generic;
using System.IO;
using DeepCore.Core;
using UnityEditor;
using UnityEngine;

namespace DeepCore.Editor
{
    /// <summary>
    /// Hybrid Underground Cave Terrain Builder (adapted from Creator's World Unity Cave technique for Unity 6 URP):
    /// 1. Sculpted Unity Native Terrain bowls per underground chamber (flat playable floor curving organically up into mountain-like cave walls + biome PBR TerrainLayer splatmapping).
    /// 2. Procedurally sculpted 3D rocky Vault Ceiling meshes (saved as .asset) curving down to tuck seamlessly into the rising Terrain walls — eliminating all flat box ceilings/walls.
    /// 3. Procedurally sculpted arched organic rock Tunnel Tubes replacing flat cube walls/ceilings on all 4 connecting Ramps (Ramp 1, 2, 2B, 3).
    /// </summary>
    public static class DeepCoreCaveTerrainBuilder
    {
        public struct RectZone
        {
            public float MinX, MaxX, MinZ, MaxZ, Feather;
            public RectZone(float minX, float maxX, float minZ, float maxZ, float feather)
            {
                MinX = minX; MaxX = maxX; MinZ = minZ; MaxZ = maxZ; Feather = feather;
            }
        }

        public struct CaveChamberSpec
        {
            public string Key;
            public Vector3 BoundsMin;      // World-space Terrain origin (x, baseY, z)
            public float SizeX;
            public float SizeZ;
            public float FloorY;           // Exact walkable floor Y
            public float WallRiseHeight;   // How high Terrain walls climb above FloorY
            public float CeilingCenterH;   // Vault crown height above FloorY at chamber center
            public float CeilingEdgeDrop;  // How far Vault curves down at outer rim to tuck into Terrain wall
            public float MaxTerrainHeight; // Total TerrainData.size.y
            public RectZone[] FlatZones;   // Playable flat floor zones (and doorway notches)
            public RectZone[] HoleZones;   // Outgoing descending ramp mouths carved via Terrain.SetHoles!
            public RectZone[] CarvePits;   // Optional depressed pits (e.g. Depth 3 Lava Moat)
            public float PitDepth;
            public TerrainLayer[] Layers;
            public Material VaultMaterial;
            public float Seed;
            public float WallNoiseAmp;
        }

        public static void EnsureCaveFoldersAndLayers(
            out TerrainLayer slateLayer,
            out TerrainLayer dirtLayer,
            out TerrainLayer sandstoneLayer,
            out TerrainLayer bioCrystalLayer,
            out TerrainLayer glacialIceLayer,
            out TerrainLayer volcanicBasaltLayer)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Terrain"))
                AssetDatabase.CreateFolder("Assets", "Terrain");
            if (!AssetDatabase.IsValidFolder("Assets/Meshes"))
                AssetDatabase.CreateFolder("Assets", "Meshes");
            if (!AssetDatabase.IsValidFolder("Assets/Meshes/CaveVaults"))
                AssetDatabase.CreateFolder("Assets/Meshes", "CaveVaults");

            EnsureNormalMap("Assets/Textures/PBR/DeepSlate_Normal.png");
            EnsureNormalMap("Assets/Textures/PBR/TerrainDirtPath_Normal.png");
            EnsureNormalMap("Assets/Textures/PBR/SandstoneGrass_Normal.png");
            EnsureNormalMap("Assets/Textures/PBR/BioCrystal_Normal.png");
            EnsureNormalMap("Assets/Textures/PBR/GlacialIce_Normal.png");
            EnsureNormalMap("Assets/Textures/PBR/VolcanicBasalt_Normal.png");

            slateLayer = GetOrCreateLayer("TL_CliffRockStrata", "DeepSlate_Albedo", "DeepSlate_Normal", 6.5f, 0.18f, 0.06f);
            dirtLayer = GetOrCreateLayer("TL_QuarryDirtPath", "TerrainDirtPath_Albedo", "TerrainDirtPath_Normal", 5.5f, 0.12f, 0.0f);
            sandstoneLayer = GetOrCreateLayer("TL_QuarrySandstone", "SandstoneGrass_Albedo", "SandstoneGrass_Normal", 7.0f, 0.14f, 0.0f);
            bioCrystalLayer = GetOrCreateLayer("TL_BioCrystalCavern", "BioCrystal_Albedo", "BioCrystal_Normal", 6.0f, 0.42f, 0.10f);
            glacialIceLayer = GetOrCreateLayer("TL_GlacialIceCavern", "GlacialIce_Albedo", "GlacialIce_Normal", 6.5f, 0.58f, 0.08f);
            volcanicBasaltLayer = GetOrCreateLayer("TL_VolcanicBasaltCavern", "VolcanicBasalt_Albedo", "VolcanicBasalt_Normal", 9.0f, 0.22f, 0.08f);
        }

        // =====================================================================
        // 1. HYBRID CHAMBER: UNITY NATIVE TERRAIN BOWL + SCULPTED VAULT CEILING
        // =====================================================================
        public static GameObject BuildCaveChamber(Transform parent, CaveChamberSpec spec, out System.Func<float, float, float> sampleVaultHeight)
        {
            var root = new GameObject($"CaveTerrain_{spec.Key}");
            root.transform.SetParent(parent, false);

            Material terrainMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_DeepCoreTerrainURP.mat");
            if (terrainMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit") ?? Shader.Find("Universal Render Pipeline/Lit");
                terrainMat = new Material(sh) { name = "Mat_DeepCoreTerrainURP" };
                AssetDatabase.CreateAsset(terrainMat, "Assets/Materials/Mat_DeepCoreTerrainURP.mat");
            }

            const int hRes = 129;
            const int aRes = 128;
            string dataPath = $"Assets/Terrain/Terrain_Cave_{spec.Key}.asset";
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath) != null)
                AssetDatabase.DeleteAsset(dataPath);

            var data = new TerrainData
            {
                heightmapResolution = hRes,
                alphamapResolution = aRes,
                baseMapResolution = 256,
                size = new Vector3(spec.SizeX, spec.MaxTerrainHeight, spec.SizeZ)
            };
            // Persist TerrainData FIRST so Unity 6 URP SplatAlpha sub-assets save reliably!
            AssetDatabase.CreateAsset(data, dataPath);
            data.terrainLayers = spec.Layers;

            // 1A. Sculpt curved organic cave bowl heightmap
            var heights = new float[hRes, hRes];
            float floorLocalY = spec.FloorY - spec.BoundsMin.y;

            for (int iz = 0; iz < hRes; iz++)
            {
                float wz = spec.BoundsMin.z + (iz / (float)(hRes - 1)) * spec.SizeZ;
                for (int ix = 0; ix < hRes; ix++)
                {
                    float wx = spec.BoundsMin.x + (ix / (float)(hRes - 1)) * spec.SizeX;

                    float flatMask = 0f;
                    for (int k = 0; k < spec.FlatZones.Length; k++)
                    {
                        var r = spec.FlatZones[k];
                        flatMask = Mathf.Max(flatMask, RectMask(wx, wz, r.MinX, r.MaxX, r.MinZ, r.MaxZ, r.Feather));
                    }

                    // Organic mountain-like cave wall displacement (2-octave Perlin + faceted ridge noise)
                    float n1 = Mathf.PerlinNoise((wx + spec.Seed) * 0.075f + 31f, (wz - spec.Seed) * 0.075f + 47f);
                    float n2 = Mathf.PerlinNoise((wx - spec.Seed) * 0.16f + 113f, (wz + spec.Seed) * 0.16f + 89f);
                    float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise((wx + spec.Seed) * 0.095f + 211f, (wz + spec.Seed) * 0.095f + 173f) * 2f - 1f);
                    ridge = ridge * ridge;

                    float wallT = 1f - flatMask;
                    // Smooth S-curve rise from floor into dramatic mountain-like curving cave walls
                    float curvedRise = Mathf.Pow(wallT, 0.78f);
                    float wallH = curvedRise * (spec.WallRiseHeight * (0.78f + 0.24f * n1 + 0.16f * ridge))
                                + wallT * (n2 - 0.45f) * spec.WallNoiseAmp;

                    // Optional recessed crater pit (e.g. Depth 3 Lava Moat)
                    float pitDrop = 0f;
                    if (spec.CarvePits != null)
                    {
                        for (int p = 0; p < spec.CarvePits.Length; p++)
                        {
                            var pr = spec.CarvePits[p];
                            float pm = RectMask(wx, wz, pr.MinX, pr.MaxX, pr.MinZ, pr.MaxZ, pr.Feather);
                            pitDrop = Mathf.Max(pitDrop, pm * spec.PitDepth);
                        }
                    }

                    float localY = floorLocalY + wallH - pitDrop;
                    heights[iz, ix] = Mathf.Clamp01(localY / spec.MaxTerrainHeight);
                }
            }
            data.SetHeights(0, 0, heights);

            // 1A-2. Carve Terrain.SetHoles at outgoing descending ramp mouths so players descend seamlessly without a terrain shelf!
            if (spec.HoleZones != null && spec.HoleZones.Length > 0)
            {
                int hr = data.holesResolution;
                var holes = new bool[hr, hr];
                for (int iz = 0; iz < hr; iz++)
                {
                    float wz = spec.BoundsMin.z + ((iz + 0.5f) / hr) * spec.SizeZ;
                    for (int ix = 0; ix < hr; ix++)
                    {
                        float wx = spec.BoundsMin.x + ((ix + 0.5f) / hr) * spec.SizeX;
                        bool solid = true;
                        for (int k = 0; k < spec.HoleZones.Length; k++)
                        {
                            var h = spec.HoleZones[k];
                            if (wx >= h.MinX && wx <= h.MaxX && wz >= h.MinZ && wz <= h.MaxZ)
                            {
                                solid = false;
                                break;
                            }
                        }
                        holes[iz, ix] = solid;
                    }
                }
                data.SetHoles(0, 0, holes);
            }

            // 1B. 3-Layer Biome PBR Splatmapping (auto-blends floor vs steep curved cave walls!)
            int numLayers = spec.Layers.Length;
            var alphas = new float[aRes, aRes, numLayers];
            for (int iz = 0; iz < aRes; iz++)
            {
                float nz = iz / (float)(aRes - 1);
                float wz = spec.BoundsMin.z + nz * spec.SizeZ;
                for (int ix = 0; ix < aRes; ix++)
                {
                    float nx = ix / (float)(aRes - 1);
                    float wx = spec.BoundsMin.x + nx * spec.SizeX;

                    float slope = data.GetSteepness(nx, nz);
                    float wy = data.GetInterpolatedHeight(nx, nz) + spec.BoundsMin.y;
                    float hAboveFloor = wy - spec.FloorY;
                    float n = Mathf.PerlinNoise((wx + spec.Seed) * 0.11f + 19f, (wz + spec.Seed) * 0.11f + 73f);

                    // Layer 0 = Primary curved rock wall strata; Layer 1 = Biome accent floor/veins; Layer 2 = Secondary strata/gravel
                    float wallFactor = Mathf.Max(
                        Smoothstep(16f, 34f, slope + (n - 0.5f) * 8f),
                        Smoothstep(1.2f, 5.2f, hAboveFloor + (n - 0.5f) * 1.4f));

                    float w0 = Mathf.Lerp(0.35f, 0.88f, wallFactor);
                    float w1 = (1f - wallFactor) * (0.48f + 0.35f * n) + wallFactor * Smoothstep(0.62f, 0.86f, n) * 0.28f;
                    float w2 = Mathf.Max(0.05f, 1f - Mathf.Clamp01(w0 + w1));

                    if (numLayers == 1)
                    {
                        alphas[iz, ix, 0] = 1f;
                    }
                    else if (numLayers == 2)
                    {
                        float s = w0 + w1;
                        alphas[iz, ix, 0] = w0 / s;
                        alphas[iz, ix, 1] = w1 / s;
                    }
                    else
                    {
                        float s = w0 + w1 + w2;
                        alphas[iz, ix, 0] = w0 / s;
                        alphas[iz, ix, 1] = w1 / s;
                        alphas[iz, ix, 2] = w2 / s;
                    }
                }
            }
            data.SetAlphamaps(0, 0, alphas);
            EditorUtility.SetDirty(data);

            var terGo = new GameObject($"TerrainBowl_{spec.Key}");
            terGo.transform.SetParent(root.transform, false);
            terGo.transform.position = spec.BoundsMin;

            var terrain = terGo.AddComponent<Terrain>();
            terrain.terrainData = data;
            terrain.materialTemplate = terrainMat;
            terrain.heightmapPixelError = 4f;
            terrain.drawInstanced = true;
            terrain.drawTreesAndFoliage = false;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;

            var col = terGo.AddComponent<TerrainCollider>();
            col.terrainData = data;

            // 1C. Sculpted 3D Organic Vault Ceiling Mesh arching smoothly over the Terrain walls
            float vaultPad = 1.0f;
            float vMinX = spec.BoundsMin.x + vaultPad;
            float vMaxX = spec.BoundsMin.x + spec.SizeX - vaultPad;
            float vMinZ = spec.BoundsMin.z + vaultPad;
            float vMaxZ = spec.BoundsMin.z + spec.SizeZ - vaultPad;
            float vCx = (vMinX + vMaxX) * 0.5f;
            float vCz = (vMinZ + vMaxZ) * 0.5f;
            float vRx = (vMaxX - vMinX) * 0.5f;
            float vRz = (vMaxZ - vMinZ) * 0.5f;

            System.Func<float, float, float> evalVaultY = (wx, wz) =>
            {
                float dx = (wx - vCx) / Mathf.Max(1f, vRx);
                float dz = (wz - vCz) / Mathf.Max(1f, vRz);
                // Smooth superellipse dome so corners curve down cleanly into Terrain walls & tunnel portals
                float r2 = Mathf.Clamp01(Mathf.Max(dx * dx + dz * dz * 0.85f, dx * dx * 0.85f + dz * dz));
                float domeDrop = Mathf.Pow(r2, 1.45f) * spec.CeilingEdgeDrop;
                float n1 = Mathf.PerlinNoise((wx + spec.Seed) * 0.085f + 53f, (wz - spec.Seed) * 0.085f + 97f);
                float n2 = Mathf.PerlinNoise((wx - spec.Seed) * 0.20f + 149f, (wz + spec.Seed) * 0.20f + 223f);
                float relief = (n1 - 0.5f) * 2.1f + (n2 - 0.5f) * 0.85f;
                return spec.FloorY + spec.CeilingCenterH - domeDrop + relief;
            };
            sampleVaultHeight = evalVaultY;

            Mesh vaultMesh = BuildOrSaveVaultMesh(spec.Key, vMinX, vMaxX, vMinZ, vMaxZ, evalVaultY, gridN: 40);
            var vaultGo = new GameObject($"CaveVaultCeiling_{spec.Key}");
            vaultGo.transform.SetParent(root.transform, false);
            vaultGo.AddComponent<MeshFilter>().sharedMesh = vaultMesh;
            var vaultMr = vaultGo.AddComponent<MeshRenderer>();
            vaultMr.sharedMaterial = spec.VaultMaterial;
            vaultMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            var vaultCol = vaultGo.AddComponent<MeshCollider>();
            vaultCol.sharedMesh = vaultMesh;

            AssetDatabase.SaveAssets();
            return root;
        }

        private static Mesh BuildOrSaveVaultMesh(
            string key, float minX, float maxX, float minZ, float maxZ,
            System.Func<float, float, float> evalVaultY, int gridN)
        {
            string meshPath = $"Assets/Meshes/CaveVaults/Mesh_Vault_{key}.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
                AssetDatabase.DeleteAsset(meshPath);

            int vertsPerSide = gridN + 1;
            int vertCount = vertsPerSide * vertsPerSide;
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[gridN * gridN * 6];

            const float uvTileMeters = 4.2f;
            for (int iz = 0; iz <= gridN; iz++)
            {
                float tz = iz / (float)gridN;
                float wz = Mathf.Lerp(minZ, maxZ, tz);
                for (int ix = 0; ix <= gridN; ix++)
                {
                    float tx = ix / (float)gridN;
                    float wx = Mathf.Lerp(minX, maxX, tx);
                    float wy = evalVaultY(wx, wz);

                    int idx = iz * vertsPerSide + ix;
                    verts[idx] = new Vector3(wx, wy, wz);
                    uvs[idx] = new Vector2(wx / uvTileMeters, wz / uvTileMeters);
                }
            }

            // Downward-facing (interior cave ceiling) triangle winding!
            int ti = 0;
            for (int iz = 0; iz < gridN; iz++)
            {
                for (int ix = 0; ix < gridN; ix++)
                {
                    int i00 = iz * vertsPerSide + ix;
                    int i10 = i00 + 1;
                    int i01 = i00 + vertsPerSide;
                    int i11 = i01 + 1;

                    // Clockwise from underneath => normals point DOWN into the cave chamber
                    tris[ti++] = i00; tris[ti++] = i10; tris[ti++] = i11;
                    tris[ti++] = i00; tris[ti++] = i11; tris[ti++] = i01;
                }
            }

            var mesh = new Mesh { name = $"Mesh_Vault_{key}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, meshPath);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        // =====================================================================
        // 2. CURVED ORGANIC ARCHED TUNNEL TUBE MESH (REPLACES FLAT RAMP CUBES)
        // =====================================================================
        public static GameObject BuildCurvedTunnelShell(
            Transform parent, string rampKey, Vector3 startTop, Vector3 endTop,
            float width, float wallHeight, Material mat, float extendStart = 1.6f, float extendEnd = 1.6f)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Meshes"))
                AssetDatabase.CreateFolder("Assets", "Meshes");
            if (!AssetDatabase.IsValidFolder("Assets/Meshes/CaveVaults"))
                AssetDatabase.CreateFolder("Assets/Meshes", "CaveVaults");

            Vector3 delta = endTop - startTop;
            float baseLen = delta.magnitude;
            Vector3 dir = delta.normalized;
            Vector3 horizDir = new Vector3(delta.x, 0f, delta.z).normalized;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 up = rot * Vector3.up;
            Vector3 right = rot * Vector3.right;

            // Keep startTop & endTop floor flush with chamber floors (flat horizontal extensions only — zero uphill lip!)
            int slopeSegs = Mathf.Clamp(Mathf.RoundToInt(baseLen / 2.2f), 12, 38);
            bool hasStartFlat = extendStart > 0.05f;
            bool hasEndFlat = extendEnd > 0.05f;
            int lengthSegs = slopeSegs + (hasStartFlat ? 1 : 0) + (hasEndFlat ? 1 : 0);
            const int profilePts = 21; // Closed loop around horseshoe arch (flat walkable floor + curved bumpy rock arch)

            string meshPath = $"Assets/Meshes/CaveVaults/Mesh_Tunnel_{rampKey}.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
                AssetDatabase.DeleteAsset(meshPath);

            var verts = new Vector3[(lengthSegs + 1) * profilePts];
            var uvs = new Vector2[(lengthSegs + 1) * profilePts];
            var tris = new int[lengthSegs * (profilePts - 1) * 6];

            float halfW = width * 0.5f;
            float archCrown = wallHeight + 1.15f;
            float seed = Mathf.Abs(rampKey.GetHashCode() % 997) * 0.13f;
            const float uvScale = 3.4f;

            for (int iz = 0; iz <= lengthSegs; iz++)
            {
                Vector3 center;
                Vector3 ringUp;
                float distAlong;
                float endTaper;

                if (hasStartFlat && iz == 0)
                {
                    center = startTop - horizDir * extendStart;
                    ringUp = Vector3.up;
                    distAlong = 0f;
                    endTaper = 0f;
                }
                else if (hasEndFlat && iz == lengthSegs)
                {
                    center = endTop + horizDir * extendEnd;
                    ringUp = Vector3.up;
                    distAlong = extendStart + baseLen + extendEnd;
                    endTaper = 0f;
                }
                else
                {
                    int si = hasStartFlat ? iz - 1 : iz;
                    float tz = si / (float)slopeSegs;
                    center = Vector3.Lerp(startTop, endTop, tz);
                    ringUp = (si == 0 || si == slopeSegs) ? Vector3.up : up;
                    distAlong = extendStart + tz * baseLen;
                    endTaper = Smoothstep(0f, 0.12f, tz) * (1f - Smoothstep(0.88f, 1.0f, tz));
                }

                float perim = 0f;
                Vector2 prev2D = Vector2.zero;

                for (int ip = 0; ip < profilePts; ip++)
                {
                    // Horseshoe cross-section:
                    // ip=0..4 : Flat walkable floor from -halfW to +halfW (y = 0)
                    // ip=4..20: Organic curved arch curving up right wall -> domed roof -> down left wall back to -halfW
                    float lx, ly;
                    bool isFloor = ip <= 4;
                    if (isFloor)
                    {
                        float ft = ip / 4f;
                        lx = Mathf.Lerp(-halfW, halfW, ft);
                        ly = 0f;
                    }
                    else
                    {
                        float at = (ip - 4) / (float)(profilePts - 5); // 0 (right floor) -> 0.5 (top crown) -> 1.0 (left floor)
                        float ang = at * Mathf.PI; // 0 -> PI
                        float sinA = Mathf.Max(0f, Mathf.Sin(ang)); // Clamp >= 0 to prevent Pow(negative epsilon, 0.78) == NaN!
                        // Horseshoe curve bows out slightly (+0.85m) at mid-wall like a natural mountain cavern!
                        float bowOut = sinA * 0.85f;
                        lx = Mathf.Cos(ang) * (halfW + bowOut);
                        ly = Mathf.Pow(sinA, 0.78f) * archCrown;

                        // Layered Perlin rock bumpiness on curved walls & arch ceiling (never on walkable floor!)
                        float n1 = Mathf.PerlinNoise(distAlong * 0.18f + seed, at * 5.5f + seed);
                        float n2 = Mathf.PerlinNoise(distAlong * 0.42f + seed + 37f, at * 11.0f + 19f);
                        float bump = ((n1 - 0.5f) * 1.10f + (n2 - 0.5f) * 0.40f) * endTaper * sinA;
                        Vector2 radVec = new Vector2(lx, ly - archCrown * 0.35f);
                        Vector2 radial = radVec.sqrMagnitude > 0.0001f ? radVec.normalized : Vector2.up;
                        lx += radial.x * bump;
                        ly = Mathf.Max(ip == profilePts - 1 ? 0f : 0.25f, ly + radial.y * bump);
                    }

                    Vector2 cur2D = new Vector2(lx, ly);
                    if (ip > 0) perim += Vector2.Distance(prev2D, cur2D);
                    prev2D = cur2D;

                    int idx = iz * profilePts + ip;
                    verts[idx] = center + right * lx + ringUp * ly;
                    uvs[idx] = new Vector2(perim / uvScale, distAlong / uvScale);
                }
            }

            // Inward-facing triangle winding so player walks INSIDE the curved rock tunnel!
            int ti = 0;
            for (int iz = 0; iz < lengthSegs; iz++)
            {
                for (int ip = 0; ip < profilePts - 1; ip++)
                {
                    int i00 = iz * profilePts + ip;
                    int i10 = i00 + 1;
                    int i01 = i00 + profilePts;
                    int i11 = i01 + 1;

                    // Interior normals point INWARD toward tunnel centerline
                    tris[ti++] = i00; tris[ti++] = i01; tris[ti++] = i11;
                    tris[ti++] = i00; tris[ti++] = i11; tris[ti++] = i10;
                }
            }

            var mesh = new Mesh { name = $"Mesh_Tunnel_{rampKey}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, meshPath);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();

            var go = new GameObject($"CurvedTunnelShell_{rampKey}");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;

            return go;
        }

        // =====================================================================
        // 3. VISUAL QA CAPTURE FOR ALL 4 CURVED CAVES + TUNNELS
        // =====================================================================
        public static string CaptureCaveQAViews()
        {
            Directory.CreateDirectory("Temp/cave_qa");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/03_DeepCore_OpenWorld.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);

            // Flush all Terrains before rendering
            var terrains = Object.FindObjectsByType<Terrain>();
            foreach (var t in terrains) t.Flush();

            CaptureView(new Vector3(0f, -4.4f, 42f), new Vector3(0f, -15.5f, 76f), "Temp/cave_qa/01_ramp1_curved_tunnel.png");
            CaptureView(new Vector3(-7.5f, -15.2f, 80f), new Vector3(6f, -15.8f, 92f), "Temp/cave_qa/02_depth1_quarry_cave.png");
            CaptureView(new Vector3(69f, -27.2f, 97f), new Vector3(69f, -27.5f, 111f), "Temp/cave_qa/03_d2_secret_seal.png");
            CaptureView(new Vector3(79f, -27.0f, 87f), new Vector3(92f, -27.0f, 87f), "Temp/cave_qa/04_d2_frozen_gate.png");
            CaptureView(new Vector3(68f, -26.8f, 76f), new Vector3(68f, -27.5f, 62f), "Temp/cave_qa/05_d2_south_ramp3.png");
            CaptureView(new Vector3(59f, -27.0f, 87f), new Vector3(45f, -27.0f, 87f), "Temp/cave_qa/06_d2_west_ramp2.png");

            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/01_MainMenu_Hub.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            return $"Captured 6 cave QA views; Scene3TerrainCount={terrains.Length}";
        }

        private static void CaptureView(Vector3 pos, Vector3 lookAt, string path)
        {
            var go = new GameObject("TmpCaveCap");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.farClipPlane = 240f;
            go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            go.transform.position = pos;
            go.transform.LookAt(lookAt);

            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tx = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tx.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tx.Apply();
            File.WriteAllBytes(path, tx.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tx);
            Object.DestroyImmediate(go);
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        private static void EnsureNormalMap(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.SaveAndReimport();
            }
        }

        private static TerrainLayer GetOrCreateLayer(string layerName, string albedoName, string normalName, float tileMeters, float smoothness, float metallic)
        {
            string path = $"Assets/Terrain/{layerName}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{albedoName}.png");
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{normalName}.png");
            layer.normalScale = 0.90f;
            layer.tileSize = new Vector2(tileMeters, tileMeters);
            layer.tileOffset = Vector2.zero;
            layer.smoothness = smoothness;
            layer.metallic = metallic;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static float Smoothstep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / Mathf.Max(0.0001f, e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static float RectMask(float x, float z, float minX, float maxX, float minZ, float maxZ, float feather)
        {
            float dx = Mathf.Max(minX - x, Mathf.Max(0f, x - maxX));
            float dz = Mathf.Max(minZ - z, Mathf.Max(0f, z - maxZ));
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            return 1f - Smoothstep(0f, feather, d);
        }
    }
}
