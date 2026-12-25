using System.Runtime.InteropServices;

namespace Game.Desktop;

/// <summary>Ensures Windows launches the game window in direct English key input mode without CJK/Bopomofo IME interception.</summary>
internal static class WindowsInputGuard
{
  private const int PrimaryLangEnglish = 0x09;

  public static void PrepareBeforeWindowInit()
  {
    if (!OperatingSystem.IsWindows()) return;

    // Disable IME across the game process before GLFW initializes the Win32 window
    _ = ImmDisableIME(uint.MaxValue);
    ActivateExistingEnglishLayout();
  }

  public static void DetachWindowIme()
  {
    if (!OperatingSystem.IsWindows()) return;

    nint hwnd = GetActiveWindow();
    if (hwnd != 0)
    {
      _ = ImmAssociateContext(hwnd, 0);
    }
  }

  private static void ActivateExistingEnglishLayout()
  {
    int count = GetKeyboardLayoutList(0, null);
    if (count <= 0) return;

    var layouts = new nint[count];
    int filled = GetKeyboardLayoutList(count, layouts);
    for (int i = 0; i < filled; i++)
    {
      int primaryLangId = (int)(layouts[i] & 0x3FF);
      if (primaryLangId == PrimaryLangEnglish)
      {
        _ = ActivateKeyboardLayout(layouts[i], 0);
        break;
      }
    }
  }

  [DllImport("imm32.dll")]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  [return: MarshalAs(UnmanagedType.Bool)]
  private static extern bool ImmDisableIME(uint idThread);

  [DllImport("imm32.dll")]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  private static extern nint ImmAssociateContext(nint hWnd, nint hIMC);

  [DllImport("user32.dll")]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  private static extern nint GetActiveWindow();

  [DllImport("user32.dll")]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  private static extern int GetKeyboardLayoutList(int nBuff, [Out] nint[]? lpList);

  [DllImport("user32.dll")]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  private static extern nint ActivateKeyboardLayout(nint hkl, uint flags);
}
