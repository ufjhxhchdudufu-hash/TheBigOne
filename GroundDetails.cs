using System;
using System.Linq;
using System.Reflection;
using Engine;
using Engine.Graphics;
using Random = System.Random;
using Game;
using HarmonyLib;

namespace GroundDetails {
    public class GroundDetailsLoader : ModLoader {
        public override void __ModInitialize() {
            try {
                Harmony harmony = new("ground.details");
                HarmonyMethod postfix = new(typeof(DetailsPatch), nameof(DetailsPatch.Postfix));
                int count = 0;
                MethodInfo target = AccessTools.Method(typeof(GrassBlock), "GenerateTerrainVertices");
                harmony.Patch(target, postfix: postfix);
                int count = 1;
                Log.Information($"GroundDetails: patched {count} methods");
            }
            catch (Exception e) {
                Log.Error($"GroundDetails: {e}");
            }
        }
    }

    public static class DetailsPatch {
        static Texture2D s_texture;

        public static void Postfix(Block __instance, BlockGeometryGenerator __0, TerrainGeometry __1, int __3, int __4, int __5) {
            if (__instance is not GrassBlock) {
                return;
            }
            int x = __3, y = __4, z = __5;
            if (y >= 248 || __0.Terrain.GetCellContents(x, y + 1, z) != 0) {
                return;
            }
            Random r = new(unchecked(x * 73856093 ^ z * 19349663 ^ y * 83492791));
            int roll = r.Next(100);
            // 14% قرب الأشجار و 2% بعيداً عنها
            if (roll >= 14 || (roll >= 2 && !NearTree(__0, x, y, z))) {
                return;
            }
            s_texture ??= ContentManager.Get<Texture2D>("Textures/Branches");

            int kind = r.Next(7);
            float u = kind % 4 * 0.25f, v = kind / 4 * 0.5f;
            float angle = 6.28f * (float)r.NextDouble();
            float half = 0.3f + 0.15f * (float)r.NextDouble();
            Vector3 a = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * half;
            Vector3 b = new(-a.Z, 0, a.X);
            Vector3 c = new(0.5f, 0.03f, 0.5f);
            Vector3 lift = new(0, 0.1f, 0);

            BlockMesh mesh = new();
            Add(mesh, c - a - b, new Vector2(u, v + 0.5f));
            Add(mesh, c + a - b, new Vector2(u + 0.25f, v + 0.5f));
            Add(mesh, c + a + b + lift, new Vector2(u + 0.25f, v));
            Add(mesh, c - a + b, new Vector2(u, v));
            foreach (int i in new[] { 0, 1, 2, 2, 3, 0, 0, 3, 2, 2, 1, 0 }) {
                mesh.Indices.Add((ushort)i);
            }
            __0.GenerateMeshVertices(__instance, x, y + 1, z, mesh, Color.White, Matrix.Identity,
                __1.GetGeometry(s_texture).AlphaTestSubsetsByFace[4]);
        }

        static bool NearTree(BlockGeometryGenerator generator, int x, int y, int z) {
            for (int dx = -4; dx <= 4; dx += 2) {
                for (int dz = -4; dz <= 4; dz += 2) {
                    for (int dy = 1; dy <= 6; dy++) {
                        Block block = BlocksManager.Blocks[generator.Terrain.GetCellContents(x + dx, y + dy, z + dz)];
                        if (block is WoodBlock || block is LeavesBlock) {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        static void Add(BlockMesh mesh, Vector3 position, Vector2 uv) {
            mesh.Vertices.Add(new BlockMeshVertex { Position = position, TextureCoordinates = uv, Color = Color.White, Face = 4 });
        }
    }
}
