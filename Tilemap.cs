using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Content.Pipeline.Tiled;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace BlueSurfaceLibrary.Graphics;

public class TileMap
{
    // Map size in number of tiles (from TMX)
    public int IsometricRows;
    public int IsometricColumns;

    public int Count { get; }

    // Size of one tile (from TMX)
    public int TileWidth;
    public int TileHeight;

    public int OffsetX;
    public int OffsetY;

    public Vector2[] polygon;

    // Computed world pixel size (used for camera bounds)
    public float worldWidth { get; set; }
    public float worldHeight { get; set; }

    // Stores all tile GIDs from CSV layer
    private List<uint[]> _layers = new();

    // Stores all loaded tilesets
    private List<Tileset> _tilesets = new();

    // Tiled flip flags (stored inside the GID)
    const uint FLIPPED_HORIZONTALLY_FLAG = 0x80000000;
    const uint FLIPPED_VERTICALLY_FLAG = 0x40000000;
    const uint FLIPPED_DIAGONALLY_FLAG = 0x20000000;



    // ================================
    // LOAD TMX FILE
    // ================================
    public void Load(string tmxPath, GraphicsDevice graphicsDevice)
    {
        // Build full path to your TMX file
        // ⚠ You are ignoring tmxPath parameter and hardcoding path here
        string fullTmxPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Content",
            "tilemaps",
            "TileMapProject.tmx"
        );

        XmlDocument doc = new XmlDocument();
        doc.Load(fullTmxPath);

        XmlNode mapNode = doc.DocumentElement;

        // Read map dimensions
        IsometricColumns = int.Parse(mapNode.Attributes["width"].Value);
        IsometricRows = int.Parse(mapNode.Attributes["height"].Value);
        TileWidth = int.Parse(mapNode.Attributes["tilewidth"].Value);
        TileHeight = int.Parse(mapNode.Attributes["tileheight"].Value);

        // Get directory of TMX file
        // This is important because TSX paths are relative
        string tmxDirectory = Path.GetDirectoryName(fullTmxPath);

        // ================================
        // LOAD TILESETS
        // ================================
        foreach (XmlNode tilesetNode in mapNode.SelectNodes("tileset"))
        {
            int firstgid = int.Parse(tilesetNode.Attributes["firstgid"].Value);
            string source = tilesetNode.Attributes["source"].Value;

            // Resolve TSX path relative to TMX location
            string tsxFullPath = Path.Combine(tmxDirectory, source);

            Tileset tileset = new Tileset();
            tileset.Load(tsxFullPath, firstgid, graphicsDevice);
            _tilesets.Add(tileset);
        }

        // =================================
        // LOAD EACH LAYERS
        // =================================

        foreach (XmlNode objectgroupNode in mapNode.SelectNodes("objectgroup"))
        {
            foreach (XmlNode objectNode in objectgroupNode.SelectNodes("object"))
            {
                int objectPointX = int.Parse(objectNode.Attributes["x"].Value);
                int objectPointY = int.Parse(objectNode.Attributes["y"].Value);
                foreach (XmlNode polygonNode in objectNode.SelectNodes("polygon"))
                {
                    string polygonPoints = polygonNode.Attributes["points"].Value;

                    polygon = ParsePolygon(
                        polygonPoints,
                        objectPointX,
                        objectPointY
                    );
                }
            }
        }
        // =================================
        // LOAD EACH LAYERS
        // =================================
        foreach (XmlNode layerNode in mapNode.SelectNodes("layer"))
        {

            XmlNode dataNode = layerNode.SelectSingleNode("data");
            string csv = dataNode.InnerText.Trim();

            string[] parts = csv.Split(',');
            uint[] layerTiles = new uint[parts.Length];

            for (int i = 0; i < parts.Length; i++)
                layerTiles[i] = uint.Parse(parts[i]);

            _layers.Add(layerTiles);
        }

        // Compute world size
        GetWorldCenter();

    }


    // ================================
    // DRAW TILEMAP
    // ================================
    public void Draw(SpriteBatch spriteBatch)
    {
        foreach (var layer in _layers)
        {
            for (int y = 0; y < IsometricRows; y++)
            {
                for (int x = 0; x < IsometricColumns; x++)
                {
                    int index = y * IsometricColumns + x;
                    uint raw = layer[index];

                    if (raw == 0)
                        continue;

                    // Extract flip flags from GID
                    bool flipH = (raw & FLIPPED_HORIZONTALLY_FLAG) != 0;
                    bool flipV = (raw & FLIPPED_VERTICALLY_FLAG) != 0;

                    // Remove flip bits to get real tile ID
                    uint gid = raw &
                        ~(FLIPPED_HORIZONTALLY_FLAG |
                          FLIPPED_VERTICALLY_FLAG |
                          FLIPPED_DIAGONALLY_FLAG);

                    // Get the correct tileset for this GID
                    Tileset tileset = GetTileset((int)gid);
                    if (tileset == null)
                        continue;

                    // Get source rectangle inside tileset texture
                    Rectangle sourceRect = tileset.GetSourceRect((int)gid);

                    // Convert grid position to isometric position
                    Vector2 isoPosition = CartesianToIsometric(x, y);

                    // Apply flipping if needed
                    SpriteEffects effects = SpriteEffects.None;
                    if (flipH) effects |= SpriteEffects.FlipHorizontally;
                    if (flipV) effects |= SpriteEffects.FlipVertically;

                    // Draw tile
                    spriteBatch.Draw(
                        tileset.Texture,
                        isoPosition,
                        sourceRect,
                        Color.White,
                        0f,
                        Vector2.Zero,
                        1f,
                        effects,
                        0f
                        );
                }
            }
        }
    }


    // ================================
    // FIND CORRECT TILESET
    // ================================
    private Tileset GetTileset(int gid)
    {
        Tileset result = null;

        // Returns the tileset with highest FirstGid
        // that is <= current gid
        foreach (var tileset in _tilesets)
        {
            if (gid >= tileset.FirstGid)
                result = tileset;
        }

        return result;
    }


    // ================================
    // CARTESIAN → ISOMETRIC CONVERSION
    // ================================
    private Vector2 CartesianToIsometric(int x, int y)
    {
        // Standard isometric conversion formula
        float isoX = (x - y) * (TileWidth / 2f);
        float isoY = (x + y) * (TileHeight / 2f);

        // Offset to center the map horizontally
        float offsetX = IsometricColumns * (TileWidth / 2f);

        return new Vector2(isoX + offsetX, isoY);
    }


    // ================================
    // COMPUTE WORLD SIZE
    // ================================
    private Vector2 GetWorldCenter()
    {
        // Total pixel size of isometric world
        worldWidth = (IsometricColumns + IsometricRows) * (TileWidth / 2f);
        worldHeight = (IsometricColumns + IsometricRows) * (TileHeight / 2f);

        return new Vector2(worldWidth, worldHeight);
    }

    public Vector2[] ParsePolygon(string pointsString, float offsetX, float offsetY)
    {
        string[] pointPairs = pointsString.Split(' ');

        List<Vector2> points = new List<Vector2>();

        foreach (string pair in pointPairs)
        {
            string[] coords = pair.Split(',');

            float x = float.Parse(coords[0]);
            float y = float.Parse(coords[1]);

            // Apply object world offset
            points.Add(new Vector2(
                offsetX + x,
                offsetY + y
            ));
        }

        return points.ToArray();
    }
}