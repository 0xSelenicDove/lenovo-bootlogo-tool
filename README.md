# Lenovo Boot Logo Tool

A small Windows GUI that sets a custom boot logo on supported Lenovo laptops without installing Lenovo PC Manager.

**This modifies BIOS settings and the EFI system partition. Use at your own risk. Keep the laptop on AC power.**

## Why this exists

[Coxxs/LogoDiy](https://github.com/Coxxs/LogoDiy) extracted the boot-logo feature from PC Manager. Its bundled `AIToolAPI.dll` registers the image with the older `SetLogDIYCRC` call. On at least one newer machine (Lenovo 83HM, Yoga Air 15s ILL9) the tool reported success but the BIOS discarded the logo (the "custom logo" flag read back as off). Lenovo PC Manager's current boot-logo module uses a newer `AIToolAPI.dll` that calls `SetLogDIYCheck` instead. This tool uses that newer DLL, and the logo applied correctly.

## Use

1. Download the release zip and extract it. Keep `BootLogoTool.exe` and `AIToolAPI.dll` together.
2. Run `BootLogoTool.exe` (it asks for administrator rights).
3. Browse for a PNG/BMP/JPG. By default it is scaled onto a black canvas of your panel size.
4. Click **Apply logo**, then shut down fully (hold Shift while clicking Shut down) and power on.
5. **Restore default logo** removes the custom logo.

## Compatibility

- Confirmed working: Lenovo 83HM (Yoga Air 15s ILL9), BIOS NYCN76WW, 2880x1800 panel.
- Other models: untested. It talks to the BIOS through Lenovo's own library, so it should work on Lenovo models that Lenovo PC Manager's "boot screen customization" supports, but this is not guaranteed. Lenovo's tool list blocks a few older models (e.g. some 2021 Yoga 14s / Xiaoxin Pro 14 units), and the library fails to read the setting on unsupported BIOS. If the window says it could not read the BIOS logo setting, your machine is not supported.
- Windows only, 64-bit Windows with administrator rights. Secure Boot can stay on.
- Reports for other models are welcome via issues.

## Build

Needs only the .NET Framework compiler that ships with Windows:

```powershell
.\build.ps1
```

Then place Lenovo's `AIToolAPI.dll` next to the exe. The release zip includes one; it comes from Lenovo PC Manager's boot-logo module and is Lenovo's property.

## Credits

Based on research from [Coxxs/LogoDiy](https://github.com/Coxxs/LogoDiy). Not affiliated with Lenovo.
