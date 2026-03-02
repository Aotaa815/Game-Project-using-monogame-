    using BlueSurfaceLibrary.Camera;
    using BlueSurfaceLibrary.Graphics;
using BlueSurfaceLibrary.Input;
    using Microsoft.Xna.Framework;
    using Microsoft.Xna.Framework.Graphics;
    using Microsoft.Xna.Framework.Input;


    namespace BlueSurfaceLibrary.Scenes;

public class GameScene : Scene
{
    TileMap map;

    // Animated sprite for the main character
    private AnimatedSprite MainCharacter;

    // Current world position of the player character
    private Vector2 _mainPosition;

    // Movement speed multiplier
    private const float MOVEMENT_SPEED = 2.5f;

    // Camera controller
    private Camera2D camera;


    public override void Initialize()
    {
        base.Initialize();

        // Disable escape-to-exit because ESC will be used for scene navigation
        Heart.ExitOnEscape = false;

        // Initialize camera using viewport size
        camera = new Camera2D(Heart.GraphicsDevice.Viewport);
    }

    public override void LoadContent()
    {
        base.LoadContent();

        // Load texture atlas configuration
        TextureAtlas atlas =
            TextureAtlas.FromFile(Heart.Content, "images/MainAtlas-definition.xml");

        // Create animated sprite instance from atlas
        MainCharacter = atlas.CreateAnimatedSprite("mainAnimation");
        MainCharacter.Scale = new Vector2(1.0f, 1.0f);

        // Load tilemap data from TMX file
        map = new TileMap();
        map.Load("Content/TileMapProject.tmx", Heart.GraphicsDevice);

        _mainPosition = new Vector2(
            map.worldWidth / 2f,
            map.worldHeight / 2f);
    }

    public override void Update(GameTime gameTime)
    { 
        // Update sprite animation frames
        MainCharacter.Update(gameTime);
        // Handle keyboard movement input
        CheckKeyboardInput();

        // ================================
        // CAMERA FOLLOW SYSTEM
        // ================================

        float zoom = camera.Zoom;

        // Visible half screen size in world units (adjusted for zoom)
        float halfScreenWidth =
            (Heart.GraphicsDevice.Viewport.Width * 0.5f) / zoom;

        float halfScreenHeight =
            (Heart.GraphicsDevice.Viewport.Height * 0.5f) / zoom;

        // -------------------------------
        // WORLD CAMERA LIMITS
        // Prevent camera from showing outside map boundary
        // -------------------------------

        float minCamX = halfScreenWidth;
        float maxCamX = map.worldWidth - halfScreenWidth;

        float minCamY = halfScreenHeight;
        float maxCamY = map.worldHeight - halfScreenHeight;

        // Target camera position is player position
        Vector2 cameraTarget = _mainPosition;

        // Clamp camera movement inside world bounds
        float clampedCamX =
            MathHelper.Clamp(cameraTarget.X, minCamX, maxCamX);

        float clampedCamY =
            MathHelper.Clamp(cameraTarget.Y, minCamY, maxCamY);

        // Detect if camera is touching map borders
        bool cameraClampedLeft = clampedCamX == minCamX;
        bool cameraClampedRight = clampedCamX == maxCamX;
        bool cameraClampedTop = clampedCamY == minCamY;
        bool cameraClampedBottom = clampedCamY == maxCamY;

        // ================================
        // PLAYER WINDOW CONSTRAINT SYSTEM
        // ================================
        // If camera is stuck on map edges, restrict player movement
        // inside the visible screen window.

        if (cameraClampedLeft || cameraClampedRight)
        {
            // Horizontal visible world window boundaries
            float leftBound = clampedCamX - halfScreenWidth;
            float rightBound =
                clampedCamX + halfScreenWidth - MainCharacter.Width;

            _mainPosition.X =
                MathHelper.Clamp(_mainPosition.X, leftBound, rightBound);
        }

        if (cameraClampedTop || cameraClampedBottom)
        {
            // Vertical visible world window boundaries
            float topBound = clampedCamY - halfScreenHeight;

            float bottomBound =
                clampedCamY + halfScreenHeight - MainCharacter.Height;

            _mainPosition.Y =
                MathHelper.Clamp(_mainPosition.Y, topBound, bottomBound);
        }

        // Move camera once per frame using final clamped position
        camera.Follow(new Vector2(clampedCamX, clampedCamY));
    }

    private void CheckKeyboardInput()
    {
        float speed = MOVEMENT_SPEED;

        KeyboardInfo keyboard = Heart.Input.Keyboard;

        // ================================
        // DIRECTIONAL MOVEMENT INPUT
        // ================================

        // Movement prediction
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up))
            _mainPosition.Y -= speed;

        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down))
            _mainPosition.Y += speed;

        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left))
            _mainPosition.X -= speed;

        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right))
            _mainPosition.X += speed;

    }

    public override void Draw(GameTime gameTime)
    {
        Heart.GraphicsDevice.Clear(Color.CornflowerBlue);

        Heart.SpriteBatch.Begin(
            transformMatrix: camera.GetViewMatrix(),
            samplerState: SamplerState.PointClamp);

        // Draw tilemap first (background layer)
        map.Draw(Heart.SpriteBatch);

        // Draw player character
        MainCharacter.Draw(Heart.SpriteBatch, _mainPosition);

        Heart.SpriteBatch.End();
    }
}
