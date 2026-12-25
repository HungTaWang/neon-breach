using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

internal static class Program
{
  private static void Main()
  {
    WindowsInputGuard.PrepareBeforeWindowInit();
    Raylib.SetConfigFlags(ConfigFlags.VSyncHint | ConfigFlags.ResizableWindow);
    Raylib.InitWindow(1280, 720, "NEON BREACH");
    WindowsInputGuard.DetachWindowIme();
    Raylib.SetTargetFPS(60);

    using var audio = new SynthAudio();
    using var renderer = new NeonRenderer();
    var world = new GameWorld();
    var saveStore = new SaveStore();
    var save = saveStore.Load();
    bool showTitleCover = true;
    bool isPaused = false;
    bool recordedOutcome = false;
    float accumulator = 0f;

    while (!Raylib.WindowShouldClose())
    {
      if (Raylib.IsKeyPressed(KeyboardKey.F11) ||
          ((Raylib.IsKeyDown(KeyboardKey.LeftAlt) || Raylib.IsKeyDown(KeyboardKey.RightAlt)) &&
           Raylib.IsKeyPressed(KeyboardKey.Enter)))
      {
        Raylib.ToggleBorderlessWindowed();
      }

      float frameDt = MathF.Min(Raylib.GetFrameTime(), 0.05f);
      if (MathF.Abs(frameDt - GameConfig.FixedDeltaTime) <= 0.002f)
      {
        frameDt = GameConfig.FixedDeltaTime;
      }

      int sw = Raylib.GetScreenWidth();
      int sh = Raylib.GetScreenHeight();

      if (showTitleCover)
      {
        var startBounds = NeonRenderer.GetStartButtonBounds(sw, sh);
        bool clickedStart = Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), startBounds)
            && Raylib.IsMouseButtonPressed(MouseButton.Left);
        bool pressedStart = Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space);

        renderer.UpdateEffects(frameDt, world);
        audio.Update(frameDt, world);
        renderer.Render(world, save, sw, sh, showTitleCover: true);

        if (clickedStart || pressedStart)
        {
          showTitleCover = false;
          isPaused = false;
          accumulator = 0f;
        }
        continue;
      }

      if (world.Status == RunStatus.Playing && Raylib.IsKeyPressed(KeyboardKey.P))
      {
        isPaused = !isPaused;
        accumulator = 0f;
        audio.Update(frameDt, world, isPaused);
        renderer.Render(world, save, sw, sh, isPaused: isPaused);
        continue;
      }

      if (isPaused)
      {
        var mousePos = Raylib.GetMousePosition();
        bool mouseClick = Raylib.IsMouseButtonPressed(MouseButton.Left);
        bool resumeClicked = mouseClick && Raylib.CheckCollisionPointRec(mousePos, NeonRenderer.GetPauseResumeBounds(sw, sh));
        bool restartClicked = mouseClick && Raylib.CheckCollisionPointRec(mousePos, NeonRenderer.GetPauseRestartBounds(sw, sh));

        if (restartClicked || Raylib.IsKeyPressed(KeyboardKey.R))
        {
          world.Reset();
          isPaused = false;
          recordedOutcome = false;
          accumulator = 0f;
        }
        else if (resumeClicked)
        {
          isPaused = false;
          accumulator = 0f;
        }

        audio.Update(frameDt, world, isPaused);
        renderer.Render(world, save, sw, sh, isPaused: isPaused);
        continue;
      }

      var input = ReadInput();
      if (input.RestartPressed)
      {
        world.Reset();
        recordedOutcome = false;
        accumulator = 0f;
      }
      else
      {
        accumulator += frameDt;
        while (accumulator >= GameConfig.FixedDeltaTime)
        {
          world.Step(GameConfig.FixedDeltaTime, input);
          audio.PlayEvents(world.FrameEvents);
          renderer.UpdateEffects(GameConfig.FixedDeltaTime, world);
          accumulator -= GameConfig.FixedDeltaTime;

          // Consume edge-triggered inputs only on the first fixed step of a render frame
          input = input with
          {
            JumpPressed = false,
            DashPressed = false,
            AttackPressed = false,
            ShortCircuitPressed = false,
            OverloadPressed = false,
            RestartPressed = false,
          };
        }
      }

      if (world.Status == RunStatus.Victory && !recordedOutcome)
      {
        save = saveStore.RecordVictory(world.ElapsedSeconds, world.ComputeRank(), world.Score);
        recordedOutcome = true;
      }

      audio.Update(frameDt, world);
      renderer.Render(world, save, sw, sh);
    }

    Raylib.CloseWindow();
  }

  private static InputState ReadInput()
  {
    float moveX = 0f;
    if (Raylib.IsKeyDown(KeyboardKey.A) || Raylib.IsKeyDown(KeyboardKey.Left)) moveX -= 1f;
    if (Raylib.IsKeyDown(KeyboardKey.D) || Raylib.IsKeyDown(KeyboardKey.Right)) moveX += 1f;

    return new InputState(
        MoveX: moveX,
        JumpPressed: Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.W) || Raylib.IsKeyPressed(KeyboardKey.Up),
        DashPressed: Raylib.IsKeyPressed(KeyboardKey.LeftShift) || Raylib.IsKeyPressed(KeyboardKey.K),
        AttackPressed: Raylib.IsKeyPressed(KeyboardKey.J) || Raylib.IsMouseButtonPressed(MouseButton.Left),
        BreachHeld: Raylib.IsKeyDown(KeyboardKey.E) || Raylib.IsMouseButtonDown(MouseButton.Right),
        ShortCircuitPressed: Raylib.IsKeyPressed(KeyboardKey.One),
        OverloadPressed: Raylib.IsKeyPressed(KeyboardKey.Two),
        RestartPressed: Raylib.IsKeyPressed(KeyboardKey.R),
        OverclockHeld: Raylib.IsMouseButtonDown(MouseButton.Left));
  }
}
