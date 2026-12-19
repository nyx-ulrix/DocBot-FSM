# Guide: DocBot FSM

## Open the project

1. Install Unity Hub, sign in, and activate a Personal licence (*Preferences → Licenses*).
2. Install **2020.3.26f1** with **WebGL Build Support** (Hub → Installs → Install Editor → Archive, or open `unityhub://2020.3.26f1/7298b473bc1a` in a browser).
3. Hub → Projects → Add → choose the `GMAI_Doc-Bot` folder. The first open rebuilds `Library/`, which takes a few minutes.
4. Open `Assets/Scenes/Assignment1FSM.unity` and press Play.

## Tutorial: follow one patient through the machine

1. Press Play and click **Motor**. The log shows `IDLE`, then `CHECKING...Enough stocks` (Motor stock 10 → 9).
2. The repair rolls. On success you see `TREATMENT...Patient is okay now` and `Press c to collect your bot`. Press `C`.
3. On failure you see `patient is dead can we dismantle the bot for parts? Y /N`. Press `Y`: CPU, Sensor and Camera each go up by 1. Then press `D` to dispose of the shell.
4. Click **Outbreak**. DocBot quarantines itself and rolls a reboot. If the reboot works, it goes on to treat the virus. If not, press `R` to restart it.

## Tutorial: add a new state

Example: a **Calibration** step between Treatment and Release.

1. Create `Doc_FSM_Class/DocCalibration.cs`:

   ```csharp
   public class DocCalibration : DocState
   {
       DocFSMClass m_Doc;
       public DocCalibration(DocFSMClass doc) { m_Doc = doc; }
       public override void Enter() { Debug.Log("CALIBRATING"); }
       public override void Execute() { m_Doc.ChangeState(m_Doc.s_Release); }
   }
   ```

2. In `DocFSMClass`, add `public DocState s_Calibration { get; set; }` and build it in `Start()`: `s_Calibration = new DocCalibration(this);`.
3. In `DocTreatment.Enter`, change the success transition from `s_Release` to `s_Calibration`.

This is the FSM's main cost: the new state is one file, but every state that should reach it has to be edited too. Compare with adding a `[Task]` in the [BT version](https://github.com/nyx-ulrix/DocBot-bt/blob/main/docs/GUIDE.md).

## How-to: change the odds or the stock

- Repair, virus-treatment and reboot odds are in the private `treatmentSuccessRate()` / `rebootSuccessRate()` methods of `DocTreatment`, `DocVirusTreatment` and `DocQuarantineSelf`. Change the `>= 5` threshold. The roll is 1 to 9.
- Starting stock is in `InventoryManager.Start()`. The restock amount is in `Restock()`.

## How-to: build for WebGL

From the editor: *Build → WebGL (Brotli)*. Headless, from the repo root:

```powershell
& "C:\Program Files\Unity\Hub\Editor\2020.3.26f1\Editor\Unity.exe" -batchmode -quit -projectPath GMAI_Doc-Bot -executeMethod WebGLBuild.Build -logFile build.log
```

The output goes to `webgl/` (`index.html`, `Build/*.br`, `TemplateData/`).

## Run the WebGL build locally

Unity's loader requests the Brotli files by name (`Build/webgl.wasm.br` and so on), so the server has to send `Content-Encoding: br` with the inner MIME type. Browsers only decode Brotli on `https://` or `localhost`. Unity's *Build And Run* does this for you. From the repo root, the bundled zero-dependency server (Node.js) does too:

```powershell
node tools/serve-webgl.js webgl 8080
```

Then open <http://localhost:8080> and click the canvas so it gets keyboard focus. Any other server works if it maps `.wasm.br` → `application/wasm`, `.js.br` → `application/javascript` and `.data.br` → `application/octet-stream`, each with `Content-Encoding: br`.

## Record the demo

With the build served on localhost:

1. Playwright with `recordVideo` (1280×720): load the page, wait for the canvas, then click each patient button and press the prompted keys.
2. Convert the video: `ffmpeg -i video.webm -c:v libx264 -crf 28 -pix_fmt yuv420p docs/media/demo.mp4`.
3. Make the GIF: `ffmpeg -i docs/media/demo.mp4 -vf "fps=10,scale=640:-1" -t 12 docs/media/demo.gif`.

## Deploy

`deploy/deployer.json` points the deployer at `webgl/` as a static site. Commit `webgl/` after building. The deployer has no Unity licence, so it serves the committed files and does not build.
