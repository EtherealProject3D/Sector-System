# Assets

Originals remain at D:\Chat-GPT\Sector System\Logo. They are not modified or re-encoded, and are not uploaded in this increment.

| Original | Bytes | SHA-256 |
|---|---:|---|
| Neon Blue Layered Folder Icon.png | 1,457,382 | DABE0ACAF4A35468A6285F1F71258DCF4034F53C1C49071DEB8C9B29F3268AF6 |
| Neon Blue Layered Folder Icon.pcraft | 7,030,564 | D8F0D84C231641CA516CD2F08A5199CEC25AC46B61E3132D1A2BF94C9060E2D7 |

## Derived application assets
Source: the original PNG above, supplied/approved by the user for Sector System. No substitute artwork was generated.

- src/SectorSystem/Assets/SectorSystem.ico: nine PNG-compressed, 32-bit RGBA frames at 16, 20, 24, 32, 40, 48, 64, 128 and 256 pixels. SHA-256: 204D43D5A0389738D19B889C0E4390D60645F648AB789545916BB511C96FAC5D.
- src/SectorSystem/Assets/SectorLogo.png: 64px transparent command-bar derivative. SHA-256: 2169FD8DDAC73714442CF5E288CDFBA38E372042E086D9842D703945A32CB0CB.

Reproduce on Windows using `powershell.exe -NoProfile -File scripts/Generate-BrandAssets.ps1`. The script requires the approved source hash, preserves aspect ratio on transparent square canvases and uses System.Drawing high-quality bicubic scaling. It writes only the separately named derivatives and rechecks the original hash after conversion. Nine frames were decoded successfully after ICO packaging.

The project embeds the ICO in the executable and copies both derivatives beside the application. MainWindow sets the native AppWindow icon from that copied ICO; the XAML command bar loads the PNG. Browsing icons now come from the installed Windows Shell using SHGetFileInfo (including This PC via a Shell PIDL). The Shell supplies Known Folder, drive, custom-folder and registered-file-type artwork. HICONs are rendered into transient BGRA bitmaps and released; no Explorer artwork is embedded or redistributed. Fluent glyphs remain only as fallbacks. File-content thumbnails and shell overlay badges are not implemented. Review title-bar/taskbar appearance on the local Windows 11 build before marking branding acceptance complete.
