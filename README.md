# DocBot: Finite State Machine

A robot doctor that diagnoses, repairs, quarantines or scraps broken robots, driven by a hand-written **finite state machine** in Unity. This is one half of a pair: the same agent is rebuilt as a **behaviour tree** in [DocBot-bt](https://github.com/nyx-ulrix/DocBot-bt), and this README compares the two.

> **Skills demonstrated:** C#, Unity 2020.3, game AI architecture. I implemented the State pattern by hand: an abstract `DocState` with Enter / Execute / Leave, 12 concrete states and a context class that owns the transitions. Also shown: probabilistic outcomes, inventory bookkeeping, keyboard-driven player choices, and a side-by-side comparison of FSM and behaviour-tree design for the same NPC.

| | |
|---|---|
| **Engine** | Unity 2020.3.26f1 (LTS), built-in render pipeline |
| **Language** | C# |
| **AI technique** | Finite state machine, State pattern (no FSM library) |
| **Target** | WebGL (Brotli), Windows editor |
| **Origin** | Game AI module assignment, 2022 |
| **Live demo** | [https://docbot-fsm.liewjiaen.com](https://docbot-fsm.liewjiaen.com) (WebGL, desktop browser) |

## Contents

- [What it does](#what-it-does)
- [Demo](#demo)
- [How to play](#how-to-play)
- [The state machine](#the-state-machine)
- [Architecture](#architecture)
- [FSM vs behaviour tree](#fsm-vs-behaviour-tree)
- [Building and running](#building-and-running)
- [Deploying](#deploying)
- [Documentation](#documentation)
- [Troubleshooting](#troubleshooting)

## What it does

Robots arrive at a repair clinic with one problem each: a broken **Motor**, **CPU**, **Sensor** or **Camera**, a **Virus**, or a contagious **Outbreak** virus. DocBot handles one patient at a time:

- **Diagnosis** decides between a hardware fault and a virus.
- **Hardware faults** pull a spare part from the inventory. When a part runs out, DocBot asks you whether to restock (+10). The repair then succeeds or fails on a dice roll.
- **A failed repair** lets you choose to dismantle the dead robot. Its working parts go back into stock (+1 of each), and the shell is disposed of.
- **A plain virus** goes to quarantine and virus treatment.
- **An outbreak** infects DocBot itself. It quarantines itself and tries to reboot. If the reboot works it treats the patient; if not, it self-terminates and has to be restarted.

Every decision is printed as a log line. An on-screen panel mirrors the log and the current stock, so the WebGL build shows everything the console would.

## Demo

![DocBot FSM: patients sent in, prompts answered, states logged](docs/media/demo.gif)

Full recording (40 s, WebGL build in Edge): [docs/media/demo.mp4](docs/media/demo.mp4). It shows a failed Motor repair being dismantled and disposed of, a failed virus treatment, an Outbreak that ends in self-termination and a restart, and a successful repair and collection.

| Idle, stock 10 each | Failed repair → dismantle → dispose |
|---|---|
| ![](docs/media/idle.png) | ![](docs/media/dismantle.png) |
| **Outbreak → quarantine self → reboot fails** | **Repair succeeds → collect** |
| ![](docs/media/outbreak.png) | ![](docs/media/repair-collect.png) |

## How to play

1. Click a patient button (**Motor**, **CPU**, **Sensor**, **Camera**, **Virus**, **Outbreak**) to send a robot in. You can queue several; DocBot always works on the first one.
2. Watch the log panel on the right as DocBot moves through its states.
3. Answer its prompts with the keyboard:

| Key | When | Effect |
|---|---|---|
| `Y` / `N` | "Do you want to restock?" | Restock the part (+10) and repair, or give up and dispose |
| `Y` / `N` | "patient is dead, can we dismantle the bot for parts?" | Salvage the working parts, or dispose straight away |
| `C` | "Press c to collect your bot" | Hand the repaired robot back |
| `D` | "Press d to dispose bot" | Remove the scrapped robot |
| `R` | "SELF TERMINATED" | Restart DocBot (the infected patient is removed) |

Inventory starts at 10 of each part. Each repair and virus treatment succeeds 5 times in 9 (`Random.Range(1, 10) >= 5`), and so does DocBot's own reboot.

## The state machine

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Diagnosis: patient waiting
    Diagnosis --> Checking: hardware fault
    Diagnosis --> Quarantine: Virus or Outbreak

    Checking --> Treatment: part in stock (uses 1)
    Checking --> Restock: out of stock
    Restock --> Treatment: Y (restock +10, uses 1)
    Restock --> Disposal: N

    Treatment --> Release: repair succeeds
    Treatment --> Dismantle: repair fails, Y
    Treatment --> Disposal: repair fails, N
    Dismantle --> Disposal: salvage +1 of other parts

    Quarantine --> VirusTreatment: Virus
    Quarantine --> QuarantineSelf: Outbreak (DocBot infected)
    QuarantineSelf --> VirusTreatment: reboot succeeds
    QuarantineSelf --> SelfTerminate: reboot fails
    VirusTreatment --> Release: cured
    VirusTreatment --> Disposal: failed

    Release --> Idle: C (collect)
    Disposal --> Idle: D (dispose)
    SelfTerminate --> Idle: R (restart)
```

Each box is a class in [`Assets/Scripts/Doc_FSM_Class/`](GMAI_Doc-Bot/Assets/Scripts/Doc_FSM_Class). Every transition is written inside the state it leaves, as `m_Doc.ChangeState(m_Doc.s_Next)`.

## Architecture

```mermaid
flowchart LR
    subgraph Scene["Assignment1FSM.unity"]
        UI["Canvas<br/>6 patient buttons"]
        PM["PatientManager<br/>Patientlist (queue)"]
        INV["InventoryManager<br/>Motor / CPU / Sensor / Cam"]
        DOC["DocFSMClass<br/>(Doc-Bot)"]
        LOG["OnScreenLog<br/>(created at load)"]
    end
    UI -- "Spawn(tag)" --> PM
    DOC -- "Update() → current.Execute()" --> S["DocState subclasses<br/>Idle, Diagnosis, Checking, Restock,<br/>Treatment, Release, Dismantle, Disposal,<br/>Quarantine, VirusTreatment,<br/>QuarantineSelf, SelfTerminate"]
    S -- "reads Patientlist[0].tag<br/>ClearPatient()" --> PM
    S -- "CheckComponent / UseComponent /<br/>Restock / DismantleProtocol" --> INV
    S -- "ChangeState(next)" --> DOC
    S -- "Debug.Log" --> LOG
```

- **`DocFSMClass`** (MonoBehaviour on the Doc-Bot object) is the *context*. It builds one instance of every state in `Start()`, holds `m_currentState`, calls `Execute()` on it every frame, and implements `ChangeState(next)` as `Leave()` on the old state, swap, then `Enter()` on the new one.
- **`DocState`** is the abstract base, with virtual `Enter`, `Execute` and `Leave`. Each subclass keeps a reference back to the context, so it can read the patient queue and inventory and trigger the next transition.
- **`PatientManager`** instantiates the patient prefab, tags it with its problem and appends it to `Patientlist`. States always treat `Patientlist[0]`.
- **`InventoryManager`** holds the part counts and the stock operations.
- **`OnScreenLog`** registers itself with `RuntimeInitializeOnLoadMethod`, listens to `Application.logMessageReceived` and draws the last 12 lines plus the stock with IMGUI.

Full class-by-class reference: [docs/REFERENCE.md](docs/REFERENCE.md).

## FSM vs behaviour tree

The [behaviour-tree version](https://github.com/nyx-ulrix/DocBot-bt) keeps the same job (diagnose, repair or restock, quarantine, recycle, dispose) but moves it into a 3D hospital. There DocBot walks between beds, storage, recycling and disposal on a NavMesh, and the logic is a [Panda BT](https://assetstore.unity.com/packages/tools/ai/panda-bt-free-33057) script.

```mermaid
flowchart TD
    R["Root: repeat"] --> SEQ["sequence"]
    SEQ --> IDLE["idle"]
    SEQ --> FB["fallback"]
    FB --> S1["sequence"]
    S1 --> P["tree Patient"]
    S1 --> REL["release"]
    FB --> D["tree Disposal"]
    P --> PF["fallback"]
    PF --> V["tree Virus<br/>moveToPatient → virus? →<br/>(selfInfected ∨ fixSelf) → repairVirus"]
    PF --> B["tree BrokenPart<br/>checkStatus → goToStorage →<br/>(checkItem ∨ restockItem) → repair"]
    D --> DS["isBroken → recycle → dispose"]
```

| | FSM (this repo) | Behaviour tree ([DocBot-bt](https://github.com/nyx-ulrix/DocBot-bt)) |
|---|---|---|
| **Where the logic lives** | 12 C# classes; each one knows which states it can go to | One text tree (`Doc.BT.txt`) plus small `[Task]` methods |
| **Adding a behaviour** | New class, plus edits to every state that should reach it | New `[Task]`, slotted into the tree; other tasks untouched |
| **Failure handling** | Explicit transitions (`Treatment → Dismantle / Disposal`) | Implicit: a failing task makes its `sequence` fail, and the parent `fallback` tries the next branch |
| **Long-running actions** | A state stays current until its condition is met | A task stays *running* until it calls `Succeed()` / `Fail()` |
| **Readability** | The transition diagram is the design; easy to trace one path | The tree reads top-down like a priority list |
| **Coupling** | States reference each other through the context | Tasks only report success or failure |
| **World** | Log-driven, one patient at a time, no movement | 3D hospital: NavMesh movement, beds, facilities, 6-patient cap |
| **Tooling** | None; plain C# | Panda BT Free (runtime DLL plus inspector debugger) |

My takeaway: the FSM was quicker to write and easier to debug for a short, linear flow. But every new outcome meant touching several states, and a missed transition is easy to make. The outbreak reboot loop fixed below is that kind of bug. The behaviour tree moved the control flow into data, so retries and fallbacks came for free. The cost was that the "current state" lives in Panda's runtime instead of a field you can watch.

## Building and running

**Requirements:** Unity Hub plus **Unity 2020.3.26f1** (changeset `7298b473bc1a`) with **WebGL Build Support**. A newer 2020.3 LTS release also opens the project.

**In the editor:** open `GMAI_Doc-Bot/` in Unity Hub, open `Assets/Scenes/Assignment1FSM.unity` and press Play.

**WebGL build (menu):** *Build → WebGL (Brotli)*. **Headless:**

```powershell
& "C:\Program Files\Unity\Hub\Editor\2020.3.26f1\Editor\Unity.exe" -batchmode -quit -projectPath GMAI_Doc-Bot -executeMethod WebGLBuild.Build -logFile -
```

Both write a Brotli-compressed build to `webgl/` at the repo root. Commit it, since that is what gets deployed. To try it locally, serve that folder with a server that sends `Content-Encoding: br` for `.br` files (see [docs/GUIDE.md](docs/GUIDE.md#run-the-webgl-build-locally)).

## Deploying

[`deploy/deployer.json`](deploy/deployer.json) describes the static WebGL site (type `webgl`, output `webgl/`) for Malcolm's self-hosted deployer. It starts the site on visit and shuts it down when idle. The build (about 4 to 5 MB, Brotli) is committed in `webgl/` because the deploy host has no Unity licence. Rebuild and recommit it after changing the game. There are no API keys or environment variables.

## Documentation

- [docs/REFERENCE.md](docs/REFERENCE.md): every class, state, method and transition
- [docs/GUIDE.md](docs/GUIDE.md): tutorials (add a state, change odds), building, local WebGL hosting, recording the demo
- [docs/FAQ.md](docs/FAQ.md): troubleshooting and FAQ

## Troubleshooting

| Problem | Fix |
|---|---|
| Nothing happens after clicking a patient | Make sure the scene is `Assignment1FSM` and that `Doc-Bot` has `DocFSMClass` with `PatientManager` and `Inventory` assigned |
| WebGL page stuck at 90% or "Unable to parse .br" | The server is not sending `Content-Encoding: br`; see [docs/FAQ.md](docs/FAQ.md) |
| Batch build exits with a licence error | Sign in to Unity Hub and activate a Personal licence once, then rerun |

More in [docs/FAQ.md](docs/FAQ.md).

## Changes since the original submission

- Fixed: `CheckComponent("CPU")` returned the camera count.
- Fixed: prompts read `Input.GetKey`, so a held key answered several prompts in a row (Y to restock also answered Y to dismantle). They now use `GetKeyDown`.
- Fixed: after a successful self-reboot DocBot went back to Idle without treating the outbreak patient. It then re-diagnosed the same patient every frame until it self-terminated. It now goes on to virus treatment, as in the BT version.
- Fixed: restocking now uses the part it fetched, like a normal repair.
- Added: an on-screen log and stock panel for WebGL, a headless WebGL build script, a deploy manifest and these docs.
- Repo: Unity's generated `Library/`, `Logs/`, `obj/` and `UserSettings/` were removed from tracking. History is unchanged.
