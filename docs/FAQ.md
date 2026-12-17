# FAQ and troubleshooting: DocBot FSM

**Why is there no movement or 3D world?**
This version was about the state machine itself. DocBot's decisions show up as log lines, which the on-screen panel mirrors. The [behaviour-tree version](https://github.com/nyx-ulrix/DocBot-bt) adds a NavMesh hospital.

**Why does DocBot ignore the second patient I sent?**
It handles one patient at a time, always the first in `PatientManager.Patientlist`. The others wait in the queue, and DocBot picks up the next one when it returns to Idle.

**Why does pressing Y once only answer one question now?**
Prompts used to read `Input.GetKey`, which is true for every frame the key is held. Holding `Y` to restock could fail the repair and then also answer "dismantle?" in the next frame. Prompts now use `GetKeyDown`.

**An Outbreak patient always ended in "SELF TERMINATED". Is that intended?**
No, that was a bug. A successful reboot went back to Idle, but the outbreak patient was still first in the queue. DocBot re-diagnosed it and rolled the reboot again every frame until a roll failed. A successful reboot now goes on to virus treatment.

**The patient buttons do nothing.**
Check that `Doc-Bot` → `DocFSMClass` has `Patient Manager` and `Inventory` assigned, and that the `Patients` object's `PatientManager` has the `Patient` prefab. The button events were saved under an old class name (`PatientSpawn`). Unity resolves them by target object and method, so they work, but re-assign them if a future Unity version complains.

**The WebGL page loads forever or shows "Unable to parse Build/….br".**
The server is serving `.br` files without `Content-Encoding: br`, or over plain `http://` on a non-localhost address. Serve over HTTPS or localhost, with the headers listed in [GUIDE.md](GUIDE.md#run-the-webgl-build-locally). As a last resort, rebuild with *Player Settings → Publishing → Decompression Fallback* on.

**Keys do nothing in the browser.**
Click the game canvas first so it has keyboard focus.

**Batch build fails: "No valid Unity Editor license found".**
Unity 2020.3 needs an activated licence even in batch mode. Sign in to Unity Hub once and activate a free Personal licence, then rerun the command.

**Can I open it in a newer Unity?**
2020.3.x LTS opens it unchanged. 2021+ will upgrade the project. It should work, since it uses no packages beyond the defaults, but commit first.

**Why is `webgl/` committed?**
The deployer serves static files and has no Unity licence, so the built player has to live in the repo.
