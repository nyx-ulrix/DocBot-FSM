# Reference: DocBot FSM

All scripts are in `GMAI_Doc-Bot/Assets/Scripts/`. The scene is `Assets/Scenes/Assignment1FSM.unity`.

## Scene objects

| Object | Components / role |
|---|---|
| `Doc-Bot` | `DocFSMClass`, with its `patientManager` and `Inventory` fields assigned in the inspector |
| `Patients` | `PatientManager`, with the `Patient` prefab assigned |
| `Inventory` | `InventoryManager` |
| `Canvas` | Six buttons (`Motor`, `CPU`, `Sensor`, `Camera`, `Virus`, `Outbreak`). Each `OnClick` calls `PatientManager.Spawn("<tag>")` |
| `OnScreenLog` | Not in the scene file; created at runtime by `OnScreenLog.Create()` |

Tags (Project Settings → Tags): `Motor`, `CPU`, `Sensor`, `Camera`, `Virus`, `Outbreak`. A patient's tag *is* its problem.

## `DocFSMClass : MonoBehaviour` (the context)

| Member | Description |
|---|---|
| `PatientManager patientManager` | The patient queue |
| `InventoryManager Inventory` | Spare-part stock |
| `DocState s_Idle … s_SelfTerminate` | One instance of each state, built in `Start()` |
| `void Start()` | Constructs all 12 states, passing `this`; sets `m_currentState = s_Idle` (without calling `Enter`) |
| `void Update()` | `m_currentState.Execute()` every frame |
| `void ChangeState(DocState next)` | `Leave()` on the current state, swap, then `Enter()` on the next |

## `DocState` (abstract)

`virtual void Enter()`, `Execute()` and `Leave()`. The base `Enter` logs "Entered a new state", which `OnScreenLog` filters out. Every subclass takes the `DocFSMClass` in its constructor and stores it as `m_Doc`.

## States

| State | Enter | Execute (every frame) | Transitions |
|---|---|---|---|
| `DocIdle` | log | waits for `Patientlist.Count > 0` | → Diagnosis |
| `DocDiagnosis` | – | reads `Patientlist[0].tag` | `Virus`/`Outbreak` → Quarantine; anything else → Checking |
| `DocChecking` | log | `CheckComponent(tag) > 0`? | yes: `UseComponent(tag)` → Treatment; no → Restock |
| `DocRestock` | asks "restock? Y/N" | waits for a key | `Y`: `Restock(tag)` then `UseComponent(tag)` → Treatment; `N` → Disposal |
| `DocTreatment` | rolls the repair: success → Release at once; failure asks "dismantle? Y/N" | waits for a key (failure only) | `Y` → Dismantle; `N` → Disposal |
| `DocRelease` | "Press c to collect" | waits for `C` | `ClearPatient()` → Idle |
| `DocDismantle` | log | `DismantleProtocol(tag)` | → Disposal |
| `DocDisposal` | "Press d to dispose" | waits for `D` | `ClearPatient()` → Idle |
| `DocQuarantine` | log | reads the tag | `Virus` → VirusTreatment; `Outbreak` → QuarantineSelf |
| `DocVirusTreatment` | – | rolls the treatment | success → Release; failure → Disposal |
| `DocQuarantineSelf` | – | rolls the reboot | success → VirusTreatment; failure → SelfTerminate |
| `DocSelfTerminate` | "contact HR… press R" | waits for `R` | → Idle, then `ClearPatient()` |

**Rolls:** `Random.Range(1, 10)` returns an int from 1 to 9; `>= 5` passes, so p = 5/9 ≈ 56%.

**Keys** use `Input.GetKeyDown`, so one press answers exactly one prompt. A state reached during the frame of a key press first runs `Execute` on the next frame.

## `PatientManager : MonoBehaviour`

| Member | Description |
|---|---|
| `GameObject Patient` | Prefab instantiated at (0, 0, 1) |
| `List<GameObject> Patientlist` | FIFO queue. States read and remove index 0 |
| `void Spawn(string tag)` | Instantiate, set `tag` and `name`, append |
| `void ClearPatient()` | Destroy `Patientlist[0]` and remove it |

## `InventoryManager : MonoBehaviour`

Fields `Motor`, `CPU`, `Sensor` and `Cam` start at 10 in `Start()`.

| Method | Effect |
|---|---|
| `int CheckComponent(string part)` | Count for `Motor` / `CPU` / `Sensor`; anything else returns `Cam` |
| `void UseComponent(string part)` | −1 of that part |
| `void Restock(string part)` | +10 of that part |
| `void DismantleProtocol(string brokenPart)` | +1 of each of the *other* three parts |

## `OnScreenLog : MonoBehaviour`

- `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)] static void Create()` adds itself to a new GameObject.
- Subscribes to `Application.logMessageReceived` in `OnEnable` and keeps the last 12 messages.
- `OnGUI` draws a box on the right with the stock line, the key legend and the messages.

## `Editor/WebGLBuild` (editor only)

`WebGLBuild.Build()` (menu *Build → WebGL (Brotli)*) sets Brotli compression with no decompression fallback, and builds `Assets/Scenes/Assignment1FSM.unity` for WebGL into `../webgl` (the repo root). In batch mode it exits with code 1 on failure.
