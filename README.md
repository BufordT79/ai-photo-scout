<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>AI Photo Scout &amp; Editor — Portable Image Viewer &amp; ComfyUI Metadata Inspector</title>
  <style>
    :root {
      --bg: #0b1120;
      --bg-elevated: #111827;
      --card: #172033;
      --border: #28354d;
      --text: #f1f5f9;
      --muted: #94a3b8;
      --cyan: #38bdf8;
      --emerald: #34d399;
      --amber: #f59e0b;
      --rose: #fb7185;
    }

    * { box-sizing: border-box; margin: 0; padding: 0; }

    html { scroll-behavior: smooth; }

    body {
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Inter, sans-serif;
      background: radial-gradient(circle at top center, #13203b 0%, var(--bg) 55%);
      color: var(--text);
      line-height: 1.65;
      padding: 2rem 1.25rem 4rem;
    }

    .container { max-width: 1020px; margin: 0 auto; }

    /* Hero */
    header {
      text-align: center;
      padding: 3rem 1.75rem 2.5rem;
      background: linear-gradient(155deg, rgba(30, 41, 59, 0.92), rgba(15, 23, 42, 0.96));
      border: 1px solid var(--border);
      border-radius: 18px;
      margin-bottom: 2.25rem;
      box-shadow: 0 20px 50px rgba(0, 0, 0, 0.45);
    }

    .badge {
      display: inline-block;
      font-size: 0.78rem;
      font-weight: 700;
      letter-spacing: 0.06em;
      text-transform: uppercase;
      color: var(--emerald);
      background: rgba(52, 211, 153, 0.12);
      border: 1px solid rgba(52, 211, 153, 0.35);
      padding: 0.35rem 0.9rem;
      border-radius: 999px;
      margin-bottom: 1.1rem;
    }

    h1 {
      font-size: clamp(2rem, 4.5vw, 3rem);
      font-weight: 800;
      letter-spacing: -0.02em;
      background: linear-gradient(90deg, var(--cyan), var(--emerald));
      -webkit-background-clip: text;
      -webkit-text-fill-color: transparent;
      margin-bottom: 0.85rem;
    }

    .subtitle {
      color: #cbd5e1;
      font-size: 1.1rem;
      max-width: 700px;
      margin: 0 auto 1.75rem;
    }

    .cta-row {
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      gap: 0.85rem;
    }

    .btn {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      padding: 0.75rem 1.35rem;
      border-radius: 10px;
      font-weight: 700;
      font-size: 0.95rem;
      text-decoration: none;
      transition: transform 0.15s ease, opacity 0.15s ease;
      cursor: pointer;
      border: 1px solid transparent;
    }

    .btn:hover { transform: translateY(-1px); opacity: 0.94; text-decoration: none; }

    .btn-primary {
      background: linear-gradient(135deg, #0284c7, #0d9488);
      color: #ffffff;
    }

    .btn-secondary {
      background: #1e293b;
      color: var(--cyan);
      border-color: var(--border);
    }

    .btn-amber {
      background: #d97706;
      color: #ffffff;
    }

    /* Infographic */
    .showcase {
      text-align: center;
      margin-bottom: 2.75rem;
    }

    .showcase img {
      max-width: 100%;
      width: 680px;
      height: auto;
      border-radius: 16px;
      border: 1px solid var(--border);
      box-shadow: 0 24px 60px rgba(0, 0, 0, 0.55);
    }

    .caption {
      margin-top: 0.65rem;
      font-size: 0.88rem;
      color: var(--muted);
    }

    /* Section Headings */
    h2 {
      font-size: 1.5rem;
      font-weight: 700;
      color: var(--cyan);
      margin: 2.5rem 0 1rem;
      padding-bottom: 0.4rem;
      border-bottom: 1px solid var(--border);
    }

    /* Grid & Cards */
    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(290px, 1fr));
      gap: 1rem;
      margin-bottom: 1.5rem;
    }

    .card {
      background: var(--card);
      border: 1px solid var(--border);
      border-radius: 12px;
      padding: 1.35rem;
    }

    .card h3 {
      font-size: 1.05rem;
      color: var(--emerald);
      margin-bottom: 0.5rem;
    }

    .card p {
      color: #cbd5e1;
      font-size: 0.94rem;
    }

    /* Panels */
    .panel {
      background: var(--card);
      border: 1px solid var(--border);
      border-radius: 12px;
      padding: 1.5rem;
      margin-bottom: 1.25rem;
    }

    .panel h3 {
      font-size: 1.12rem;
      color: var(--text);
      margin-bottom: 0.6rem;
    }

    .panel p, .panel li {
      color: #cbd5e1;
      font-size: 0.96rem;
    }

    .panel ol, .panel ul {
      padding-left: 1.35rem;
      margin-top: 0.5rem;
    }

    .panel li { margin-bottom: 0.55rem; }

    .note {
      background: rgba(56, 189, 248, 0.08);
      border-left: 3px solid var(--cyan);
      padding: 0.85rem 1rem;
      border-radius: 0 8px 8px 0;
      margin-top: 1rem;
      font-size: 0.92rem;
      color: #e2e8f0;
    }

    /* Code Blocks */
    .code-wrap {
      position: relative;
      margin: 0.9rem 0;
    }

    pre {
      background: #090e1a;
      border: 1px solid var(--border);
      border-radius: 10px;
      padding: 1rem 5.5rem 1rem 1rem;
      overflow-x: auto;
      font-family: Consolas, "Cascadia Code", monospace;
      font-size: 0.85rem;
      color: #a5f3fc;
      line-height: 1.5;
    }

    .copy-btn {
      position: absolute;
      top: 0.65rem;
      right: 0.65rem;
      background: #1e293b;
      color: var(--text);
      border: 1px solid var(--border);
      border-radius: 6px;
      padding: 0.35rem 0.7rem;
      font-size: 0.8rem;
      font-weight: 700;
      cursor: pointer;
    }

    .copy-btn:hover { background: #334155; }

    code {
      background: #090e1a;
      border: 1px solid var(--border);
      padding: 0.12rem 0.42rem;
      border-radius: 5px;
      font-family: Consolas, monospace;
      font-size: 0.86em;
      color: #e2e8f0;
    }

    /* Table */
    .table-wrap {
      overflow-x: auto;
      background: var(--card);
      border: 1px solid var(--border);
      border-radius: 12px;
      margin-bottom: 1.5rem;
    }

    table {
      width: 100%;
      border-collapse: collapse;
      text-align: left;
      font-size: 0.94rem;
    }

    th, td {
      padding: 0.8rem 1.1rem;
      border-bottom: 1px solid var(--border);
    }

    th {
      background: #111a2b;
      color: var(--cyan);
      font-weight: 700;
    }

    tr:last-child td { border-bottom: none; }

    a { color: var(--cyan); text-decoration: none; }
    a:hover { text-decoration: underline; }

    footer {
      text-align: center;
      color: var(--muted);
      font-size: 0.86rem;
      margin-top: 3rem;
      padding-top: 1.5rem;
      border-top: 1px solid var(--border);
    }
  </style>
</head>
<body>
  <div class="container">
    <header>
      <div class="badge">v3.8.7 &bull; Windows &bull; Zero-Dependency &bull; Under 300 KB</div>
      <h1>AI Photo Scout &amp; Editor</h1>
      <p class="subtitle">
        A fast, portable desktop image viewer, batch converter, and ComfyUI metadata inspector.
        Triage thousands of local AI renders, compare upscales side-by-side, erase corner logos,
        and isolate exact rolled prompts without cloud uploads or installer bloat.
      </p>
      <div class="cta-row">
        <a class="btn btn-primary" href="#install">How to Install</a>
        <a class="btn btn-secondary" href="AIPhotoViewer.cs" download>Download Source (.cs)</a>
        <a class="btn btn-secondary" href="#hotkeys">Hotkey Reference</a>
      </div>
    </header>

    <section class="showcase">
      <img src="edited-image.jpg" alt="AI Photo Scout &amp; Editor Feature Overview Infographic" />
      <p class="caption">AI Photo Scout &amp; Editor — built for local ComfyUI, Qwen-Image, and Stable Diffusion workflows.</p>
    </section>

    <section id="benefits">
      <h2>Why Use AI Photo Scout?</h2>
      <div class="grid">
        <div class="card">
          <h3>True ComfyUI &amp; Qwen Graph Parsing</h3>
          <p>
            Traces backward along active conditioning wires from samplers and <code>ShowText</code> nodes—including
            unified Qwen-Image text encoders—while filtering out filename templates, dormant scratchpads, and unrolled prompt banks.
          </p>
        </div>
        <div class="card">
          <h3>Real-Time Folder Search (<code>Ctrl+F</code>)</h3>
          <p>
            Indexes PNG, JPG, and EXIF metadata in the background so you can filter massive output folders
            instantly by prompt keyword, model checkpoint, seed, or filename without losing cursor focus.
          </p>
        </div>
        <div class="card">
          <h3>Resolution-Matched A/B Split (<code>Tab</code>)</h3>
          <p>
            Lock Image A on the left and cycle candidates on the right with arrow keys. Both halves stay locked
            in synchronized pan/zoom and automatically normalize scale across different resolutions.
          </p>
        </div>
        <div class="card">
          <h3>Built-In Watermark Inpainter (<code>W</code>)</h3>
          <p>
            Erase corner logos and stamps directly on the canvas. Draw a box, press <code>Enter</code>, and the
            local texture inpainter samples surrounding boundaries and feathers edges in milliseconds.
          </p>
        </div>
        <div class="card">
          <h3>Bulk PNG &rarr; JPG Converter</h3>
          <p>
            Batch-convert entire folders or active search filters with custom JPEG quality (10%–100%), resolution scaling,
            subfolder output, and your choice to keep or strip AI prompt metadata.
          </p>
        </div>
        <div class="card">
          <h3>Fast Editing, Curation &amp; Privacy</h3>
          <p>
            Crop with aspect presets (<code>C</code>), rotate/flip losslessly, copy keepers to a <code>Keepers\</code>
            folder (<code>K</code>), strip metadata before sharing, or drag thumbnails straight into Discord. Zero telemetry.
          </p>
        </div>
      </div>
    </section>

    <section id="install">
      <h2>How to Install</h2>

      <div class="panel">
        <h3>Option 1: Compile Locally from Plain-Text Source (Recommended)</h3>
        <p>
          The entire app lives in a single human-readable file (<code>AIPhotoViewer.cs</code>) and compiles using the
          C# compiler already built into Windows—no Visual Studio, Python, or third-party runtimes required.
        </p>
        <ol>
          <li>Download <a href="AIPhotoViewer.cs" download><code>AIPhotoViewer.cs</code></a> and save it to your <strong>Desktop</strong>.</li>
          <li>Open <strong>Windows PowerShell</strong>, paste this single-line command, and press <strong>Enter</strong>:</li>
        </ol>

        <div class="code-wrap">
          <pre id="buildCmd">$desk = [Environment]::GetFolderPath('Desktop'); &amp; 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /target:winexe "/out:$desk\AIPhotoViewer.exe" /optimize+ /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:Microsoft.VisualBasic.dll "$desk\AIPhotoViewer.cs"; Start-Process "$desk\AIPhotoViewer.exe"</pre>
          <button class="copy-btn" onclick="copyBuildCmd(this)">Copy</button>
        </div>

        <div class="note">
          <strong>Why compile locally?</strong> Windows Defender often flags unsigned <code>.exe</code> files downloaded
          from the internet with generic machine-learning alerts (such as <code>Wacatac.B!ml</code>). Building from
          <code>AIPhotoViewer.cs</code> lets you inspect the code yourself and eliminates download warnings.
        </div>
      </div>

      <div class="panel">
        <h3>Option 2: Run the Portable Executable</h3>
        <p>
          If a pre-built <code>AIPhotoViewer.exe</code> is available in the repository or Releases tab, download it
          anywhere on your PC and double-click to launch. It creates no registry entries or background services.
        </p>
      </div>
    </section>

    <section id="usage">
      <h2>How to Use</h2>
      <div class="panel">
        <ol>
          <li><strong>Load Images:</strong> Press <code>O</code> to open a photo, <code>F</code> to pick a folder, or drag and drop any image/folder straight onto the window.</li>
          <li><strong>Inspect &amp; Copy Prompts:</strong> Review the isolated Positive Prompt, Negative Prompt, and Model/Seed/Steps in the right-hand sidebar, or press <code>Ctrl+C</code> to copy the clean positive prompt.</li>
          <li><strong>Compare Renders:</strong> Press <code>Tab</code> to lock the current image on the left and use Left/Right arrows (or click the filmstrip) to compare against upscales or alternate seeds on the right.</li>
          <li><strong>Edit, Convert &amp; Share:</strong> Use <code>W</code> to erase logos, <code>C</code> to crop, <code>Bulk PNG -&gt; JPG</code> to batch-convert a folder, or drag any filmstrip thumbnail directly into Discord or a browser.</li>
        </ol>
      </div>

      <h3 id="hotkeys" style="margin: 1.5rem 0 0.75rem; color: var(--emerald);">Essential Hotkeys</h3>
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Shortcut</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            <tr><td><code>O</code> / <code>F</code></td><td>Open Image / Open Folder (or drag &amp; drop onto window)</td></tr>
            <tr><td><code>Left</code> / <code>Right</code> / <code>Space</code></td><td>Previous / Next image (cycles Image B when in A/B Split mode)</td></tr>
            <tr><td><code>Mouse Wheel</code> / <code>Double-Click</code></td><td>Cursor-anchored zoom / Toggle Fit-to-Window &amp; 1:1</td></tr>
            <tr><td><code>Ctrl + F</code></td><td>Filter folder in real time by prompt, model, seed, or filename</td></tr>
            <tr><td><code>Tab</code></td><td>Toggle resolution-matched A/B Split Comparison</td></tr>
            <tr><td><code>W</code> then <code>Enter</code></td><td>Box corner logo / watermark and erase with built-in inpainter</td></tr>
            <tr><td><code>C</code> then <code>Enter</code></td><td>Aspect-locked crop (1:1, 16:9, 9:16, 4:5, 3:2, 21:9, Freeform)</td></tr>
            <tr><td><code>L</code> / <code>R</code> / <code>H</code> / <code>V</code></td><td>Rotate Left / Rotate Right / Flip Horizontal / Flip Vertical</td></tr>
            <tr><td><code>Ctrl + S</code></td><td>Save edits (preserves embedded PNG AI metadata)</td></tr>
            <tr><td><code>Ctrl + Shift + S</code></td><td>Export, convert format, resize, or strip metadata with live size preview</td></tr>
            <tr><td><code>Ctrl + C</code> / <code>Ctrl + Shift + C</code></td><td>Copy clean positive prompt / Copy image &amp; file to clipboard</td></tr>
            <tr><td><code>K</code> / <code>E</code> / <code>F2</code> / <code>Del</code></td><td>Copy to <code>Keepers\</code> / Reveal in Explorer / Rename / Recycle</td></tr>
            <tr><td><code>F11</code></td><td>Toggle borderless fullscreen</td></tr>
          </tbody>
        </table>
      </div>
    </section>

    <section id="support">
      <h2>Support &amp; Policy</h2>
      <div class="panel">
        <p>
          <strong>AI Photo Scout &amp; Editor</strong> is free desktop software with no subscriptions or paywalls.
          All image processing, indexing, and editing happen 100% locally on your computer.
        </p>
        <p style="margin-top: 0.65rem;">
          Voluntary tips submitted via the in-app <strong>Support / Donate</strong> button help fund ongoing updates.
          No physical goods are shipped; if a voluntary payment is sent in error, reach out within 14 days for a full refund.
          For bug reports or questions, open an issue in this GitHub repository.
        </p>
      </div>
    </section>

    <footer>
      AI Photo Scout &amp; Editor &bull; Built for Local AI Creators
    </footer>
  </div>

  <script>
    function copyBuildCmd(btn) {
      var text = document.getElementById("buildCmd").innerText;
      navigator.clipboard.writeText(text).then(function () {
        btn.innerText = "Copied!";
        setTimeout(function () { btn.innerText = "Copy"; }, 1800);
      });
    }
  </script>
</body>
</html>
