# AI Photo Scout & Editor

**v3.8.7 • Windows • Zero-Dependency • Under 300 KB**

A fast, portable desktop image viewer, batch converter, and ComfyUI metadata inspector. Triage thousands of local AI renders, compare upscales side-by-side, erase corner logos, and isolate exact rolled prompts without cloud uploads or installer bloat.

[How to Install](#how-to-install) • [Download Source (`AIPhotoViewer.cs`)](AIPhotoViewer.cs) • [How to Use](#how-to-use) • [Hotkey Reference](#essential-hotkeys)

<p align="center">
  <img src="edited-image.jpg" alt="AI Photo Scout & Editor Feature Overview Infographic" width="680">
</p>

---

## Why Use AI Photo Scout?

* **True ComfyUI & Qwen Graph Parsing:** Traces backward along active conditioning wires from samplers and `ShowText` nodes—including unified Qwen-Image text encoders—while filtering out filename templates, dormant scratchpads, and unrolled prompt banks.
* **Real-Time Folder Search (`Ctrl+F`):** Indexes PNG, JPG, and EXIF metadata in the background so you can filter massive output folders instantly by prompt keyword, model checkpoint, seed, or filename without losing cursor focus.
* **Resolution-Matched A/B Split (`Tab`):** Lock Image A on the left and cycle candidates on the right with arrow keys. Both halves stay locked in synchronized pan/zoom and automatically normalize scale across different resolutions.
* **Built-In Watermark Inpainter (`W`):** Erase corner logos and stamps directly on the canvas. Draw a box, press `Enter`, and the local texture inpainter samples surrounding boundaries and feathers edges in milliseconds.
* **Bulk PNG → JPG Converter:** Batch-convert entire folders or active search filters with custom JPEG quality (10%–100%), resolution scaling, subfolder output, and your choice to keep or strip AI prompt metadata.
* **Fast Editing, Curation & Privacy:** Crop with aspect presets (`C`), rotate/flip losslessly, copy keepers to a `Keepers\` folder (`K`), strip metadata before sharing, or drag thumbnails straight into Discord. Zero telemetry.

---

## How to Install

### Option 1: Compile Locally from Plain-Text Source (Recommended)

The entire app lives in a single human-readable file (`AIPhotoViewer.cs`) and compiles using the C# compiler already built into Windows—no Visual Studio, Python, or third-party runtimes required.

1. Download [`AIPhotoViewer.cs`](AIPhotoViewer.cs) and save it to your **Desktop**.
2. Open **Windows PowerShell**, paste this single-line command, and press **Enter**:

```powershell
$desk = [Environment]::GetFolderPath('Desktop'); & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /target:winexe "/out:$desk\AIPhotoViewer.exe" /optimize+ /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:Microsoft.VisualBasic.dll "$desk\AIPhotoViewer.cs"; Start-Process "$desk\AIPhotoViewer.exe"
```

> [!NOTE]
> **Why compile locally?** Windows Defender often flags unsigned `.exe` files downloaded from the internet with generic machine-learning alerts (such as `Wacatac.B!ml`). Building from `AIPhotoViewer.cs` lets you inspect the code yourself and eliminates download warnings.

### Option 2: Run the Portable Executable

If a pre-built `AIPhotoViewer.exe` is available in the repository or Releases tab, download it anywhere on your PC and double-click to launch. It creates no registry entries or background services.

---

## How to Use

1. **Load Images:** Press `O` to open a photo, `F` to pick a folder, or drag and drop any image/folder straight onto the window.
2. **Inspect & Copy Prompts:** Review the isolated Positive Prompt, Negative Prompt, and Model/Seed/Steps in the right-hand sidebar, or press `Ctrl+C` to copy the clean positive prompt.
3. **Compare Renders:** Press `Tab` to lock the current image on the left and use Left/Right arrows (or click the filmstrip) to compare against upscales or alternate seeds on the right.
4. **Edit, Convert & Share:** Use `W` to erase logos, `C` to crop, **Bulk PNG -> JPG** to batch-convert a folder, or drag any filmstrip thumbnail directly into Discord or a browser.

### Essential Hotkeys

| Shortcut | Action |
| :--- | :--- |
| `O` / `F` | Open Image / Open Folder (or drag & drop onto window) |
| `Left` / `Right` / `Space` | Previous / Next image (cycles Image B when in A/B Split mode) |
| `Mouse Wheel` / `Double-Click` | Cursor-anchored zoom / Toggle Fit-to-Window & 1:1 |
| `Ctrl + F` | Filter folder in real time by prompt, model, seed, or filename |
| `Tab` | Toggle resolution-matched A/B Split Comparison |
| `W` then `Enter` | Box corner logo / watermark and erase with built-in inpainter |
| `C` then `Enter` | Aspect-locked crop (`1:1`, `16:9`, `9:16`, `4:5`, `3:2`, `21:9`, Freeform) |
| `L` / `R` / `H` / `V` | Rotate Left / Rotate Right / Flip Horizontal / Flip Vertical |
| `Ctrl + S` | Save edits (preserves embedded PNG AI metadata) |
| `Ctrl + Shift + S` | Export, convert format, resize, or strip metadata with live size preview |
| `Ctrl + C` / `Ctrl + Shift + C` | Copy clean positive prompt / Copy image & file to clipboard |
| `K` / `E` / `F2` / `Del` | Copy to `Keepers\` / Reveal in Explorer / Rename / Recycle |
| `F11` | Toggle borderless fullscreen |

---

## Support & Policy

**AI Photo Scout & Editor** is free desktop software with no subscriptions or paywalls. All image processing, indexing, and editing happen 100% locally on your computer.

Voluntary tips submitted via the in-app **Support / Donate** button help fund ongoing updates. No physical goods are shipped; if a voluntary payment is sent in error, reach out within 14 days for a full refund. For bug reports or questions, open an issue in this repository.
