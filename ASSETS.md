# Assets

Originals remain at D:\Chat-GPT\Sector System\Logo. They are not modified or re-encoded, and are not uploaded in this increment.

| Original | Bytes | SHA-256 |
|---|---:|---|
| Neon Blue Layered Folder Icon.png | 1,457,382 | DABE0ACAF4A35468A6285F1F71258DCF4034F53C1C49071DEB8C9B29F3268AF6 |
| Neon Blue Layered Folder Icon.pcraft | 7,030,564 | D8F0D84C231641CA516CD2F08A5199CEC25AC46B61E3132D1A2BF94C9060E2D7 |

## Derived application assets
Source: the original PNG above, supplied/approved by the user for Sector System. No substitute artwork was generated.

- src/SectorSystem/Assets/SectorSystem.ico: nine PNG-compressed, 32-bit RGBA frames at 16, 20, 24, 32, 40, 48, 64, 128 and 256 pixels. SHA-256: B80EAACD098C57F41B3AD57FD640555CED56418AEC1574845CBA6F63ABB0AB97.
- src/SectorSystem/Assets/SectorLogo.png: 64px transparent command-bar derivative. SHA-256: 53A4C49CB54E7A4E69D31FB410CDAD7ACBCB8BED9203D42485098F84E167A6FA.

Reproduce on Windows using `powershell.exe -NoProfile -File scripts/Generate-BrandAssets.ps1`. The script requires the approved source hash, preserves aspect ratio on transparent square canvases and uses System.Drawing high-quality bicubic scaling. It writes only the separately named derivatives and rechecks the original hash after conversion. Nine frames were decoded successfully after ICO packaging.

The project embeds the ICO in the executable and copies both derivatives beside the application. MainWindow sets the native AppWindow icon from that copied ICO; the XAML command bar loads the PNG. Browsing icons now come from the installed Windows Shell using SHGetFileInfo (including This PC via a Shell PIDL). The Shell supplies Known Folder, drive, custom-folder and registered-file-type artwork. HICONs are rendered into transient BGRA bitmaps and released; no Explorer artwork is embedded or redistributed. Fluent glyphs remain only as fallbacks. File-content thumbnails and shell overlay badges are not implemented. Review title-bar/taskbar appearance on the local Windows 11 build before marking branding acceptance complete.

## Visible-bounds derivatives — 2026-12-07
The generator now trims transparent source margins using alpha >8 with a two-pixel margin: crop rectangle X=99, Y=324, Width=1849, Height=1400. It preserves aspect ratio and centers the cropped artwork in transparent icon frames. The original PNG and pcraft remain byte-for-byte unchanged.

SectorFolder.png is an additional 512px blue ordinary-folder derivative (222,965 bytes), SHA-256 993D1E461F6E8B9623449A61AB757E2C94AD1AC9BE4BB383741DFDD0AC4BD78F. Current SectorLogo.png is 5,930 bytes; SectorSystem.ico is 92,953 bytes. All three are reproducible with scripts/Generate-BrandAssets.ps1.

Blue substitution affects only ordinary generic folders in Sector; native special/provider artwork and explicit custom icons take precedence. User icon overrides are referenced locally by settings and are not uploaded. Photo thumbnails are generated transiently from user-local files and are not repository assets.

## High-resolution view revision
SectorFolder.png is now a 512px derivative from the same approved, cropped original. SHA-256: 993D1E461F6E8B9623449A61AB757E2C94AD1AC9BE4BB383741DFDD0AC4BD78F. The ICO/header generation and original source hashes remain unchanged. Windows icons are requested via IShellItemImageFactory at the physical size required by the view; resource-library selections use native icon extraction. Provider/source resolution still limits legacy artwork. Windows resource libraries are referenced in local settings, never redistributed.
