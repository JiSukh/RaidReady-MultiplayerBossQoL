using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace RaidReady.TestKit;

public enum ArenaPlace { Surface, Ocean, Underground, Water, Underworld }

// The flat test world. Any new world named "Boss Test" generates as empty space with one long floor at each depth
// bosses care about, so a boss's own place rules (Plantera underground, Fishron at the ocean...) hold for real.
// The whole test kit only works in this world, so it can't touch a real save.
public class TestArena : ModSystem
{
    public const string WorldName = "Boss Test";
    public static bool InTestWorld => !Main.gameMenu && Main.worldName == WorldName;

    private const int SurfaceFloor = 380, SurfaceLine = 420, UndergroundFloor = 720, WaterTop = 760, WaterFloor = 900;
    private static int UnderworldFloor => Main.maxTilesY - 70;

    public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
    {
        if (Main.worldName != WorldName)
            return;

        // Keep only the pass that resets the generator's own state.
        tasks.RemoveAll(t => t.Name != "Reset");
        tasks.Add(new PassLegacy("Boss Test arena", (progress, _) =>
        {
            progress.Message = "Building the boss test arena";
            Build();
        }));
    }

    private static void Build()
    {
        Main.worldSurface = SurfaceLine;
        Main.rockLayer = SurfaceLine + 120;
        GenVars.worldSurface = GenVars.worldSurfaceLow = GenVars.worldSurfaceHigh = SurfaceLine;
        GenVars.rockLayer = GenVars.rockLayerLow = GenVars.rockLayerHigh = Main.rockLayer;

        for (int x = 0; x < Main.maxTilesX; x++)
        {
            for (int y = 0; y < Main.maxTilesY; y++)
                Main.tile[x, y].ClearEverything();
            Floor(x, SurfaceFloor);
            Floor(x, UndergroundFloor);
            Floor(x, WaterFloor);
            Floor(x, UnderworldFloor);
            for (int y = WaterTop; y < WaterFloor; y++)
            {
                Tile tile = Main.tile[x, y];
                tile.LiquidAmount = byte.MaxValue;
                tile.LiquidType = LiquidID.Water;
            }
        }

        Main.spawnTileX = Main.maxTilesX / 2;
        Main.spawnTileY = SurfaceFloor;
        Main.dungeonX = Main.maxTilesX - 300;
        Main.dungeonY = SurfaceFloor;
    }

    private static void Floor(int x, int y)
    {
        for (int i = 0; i < 4; i++)
        {
            Tile tile = Main.tile[x, y + i];
            tile.HasTile = true;
            tile.TileType = TileID.GrayBrick;
        }
    }

    // Where a player's feet go.
    public static Vector2 Spot(ArenaPlace place) => place switch
    {
        ArenaPlace.Ocean => new Vector2(230, SurfaceFloor),
        ArenaPlace.Underground => new Vector2(Main.maxTilesX / 2, UndergroundFloor),
        ArenaPlace.Water => new Vector2(Main.maxTilesX / 2, WaterFloor - 60),
        ArenaPlace.Underworld => new Vector2(Main.maxTilesX / 2, UnderworldFloor),
        _ => new Vector2(Main.maxTilesX / 2, SurfaceFloor),
    } * 16f;

    // Underground arenas have no light of their own.
    public override void PostUpdatePlayers()
    {
        if (Main.dedServ || !InTestWorld)
            return;
        Point centre = Main.LocalPlayer.Center.ToTileCoordinates();
        for (int x = -70; x <= 70; x += 10)
            for (int y = -40; y <= 40; y += 10)
                Lighting.AddLight(centre.X + x, centre.Y + y, 0.8f, 0.8f, 0.85f);
    }
}

public class TestArenaNPCs : GlobalNPC
{
    // Nothing spawns by itself in the test world.
    public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
    {
        if (TestArena.InTestWorld)
            maxSpawns = 0;
    }
}
