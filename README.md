# Lenovo Boot Logo Tool

A small Windows GUI that sets a custom boot logo on supported Lenovo computers (laptops, and desktops/all-in-ones where the BIOS supports it) without installing Lenovo PC Manager.

**This modifies BIOS settings and the EFI system partition. Use at your own risk. Keep the computer on AC power (on a laptop, plug in the charger).**

## Why this exists

[Coxxs/LogoDiy](https://github.com/Coxxs/LogoDiy) extracted the boot-logo feature from PC Manager. Its bundled `AIToolAPI.dll` registers the image with the older `SetLogDIYCRC` call. On at least one newer machine (Lenovo 83HM, Yoga Air 15s ILL9) the tool reported success but the BIOS discarded the logo (the "custom logo" flag read back as off). Lenovo PC Manager's current boot-logo module uses a newer `AIToolAPI.dll` that calls `SetLogDIYCheck` instead. This tool uses that newer DLL, and the logo applied correctly.

## Which tool should I use?

| | [Coxxs/LogoDiy](https://github.com/Coxxs/LogoDiy) (original) | This tool |
|---|---|---|
| Lenovo library call | `SetLogDIYCRC` (older `AIToolAPI.dll`) | `SetLogDIYCheck` (newer `AIToolAPI.dll`) |
| Aimed at | **Older models** (about 2020-2022), e.g. Xiaoxin Pro 14 2021, Xiaoxin Air 14 2020, Legion Y9000P 2022, ThinkBook 14 G4+ IAP, IdeaPad 3 15ITL6 | **Newer models** whose BIOS rejects the older call |
| Evidence | Its own tested-model list | One machine so far (83HM, Yoga Air 15s ILL9) |

If you have an older model on the original's supported list, use the original LogoDiy: it is the tested option for those. If the original reports success but the logo never changes (check that the custom-logo flag in this tool's window is still on afterwards), try this tool. Lenovo's own PC Manager also keeps a blocklist of some 2021 models for the newer module, so this tool may not suit every older model. I have not tested it on older hardware.

## Use

1. Download the release zip and extract it. Keep `BootLogoTool.exe` and `AIToolAPI.dll` together.
2. Run `BootLogoTool.exe` (it asks for administrator rights).
3. Browse for a PNG/BMP/JPG. By default it is scaled onto a black canvas of your panel size.
4. Click **Apply logo**, then shut down fully (hold Shift while clicking Shut down) and power on.
5. **Restore default logo** removes the custom logo.

## Compatibility

- Confirmed working: Lenovo 83HM (Yoga Air 15s ILL9), BIOS NYCN76WW, 2880x1800 panel.
- Other models, including non-laptops (desktops, all-in-ones): untested, but the BIOS interface is not laptop-specific, so they should work if the BIOS supports the feature. It talks to the BIOS through Lenovo's own library, so it should work on Lenovo models that Lenovo PC Manager's "boot screen customization" supports, but this is not guaranteed. Lenovo's tool list blocks a few older models (e.g. some 2021 Yoga 14s / Xiaoxin Pro 14 units), and the library fails to read the setting on unsupported BIOS. If the window says it could not read the BIOS logo setting, your machine is not supported.
- Windows only, 64-bit Windows with administrator rights. Secure Boot can stay on.
- Reports for other models are welcome via issues.

## Build

Needs only the .NET Framework compiler that ships with Windows:

```powershell
.\build.ps1
```

Then place Lenovo's `AIToolAPI.dll` next to the exe. The release zip includes one; it comes from Lenovo PC Manager's boot-logo module and is Lenovo's property.

## Third-party software and license

The source code in this repository is MIT licensed (see `LICENSE`).

`AIToolAPI.dll`, included in the release zip, is proprietary software that belongs to Lenovo (Lenovo (Beijing) Limited) and comes from Lenovo PC Manager's boot-logo module. It is **not** covered by the MIT license, is not part of this repository's source, and is redistributed here unmodified only so the tool works out of the box. All rights to it remain with Lenovo, and it is subject to Lenovo's own terms. If you prefer not to use the bundled copy, extract your own from Lenovo PC Manager and put it next to the exe. If you are a rights holder and want it removed from the release, open an issue.

## Credits

Based on research from [Coxxs/LogoDiy](https://github.com/Coxxs/LogoDiy). Not affiliated with Lenovo.
