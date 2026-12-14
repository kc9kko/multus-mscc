# MSCC UI — workspace map

The Windows servers now live in `source/servers-windows/`. Firmware lives in `source/firmware/`. Avalonia lives in `source/client/`. What remains under `mscc-ui/` is the WPF client (`windows-work-tree/mscc-mscc/`), the WPF installer (`installer/`), and old `Release/` drops. Those leftovers stay until the next order.

Use this map when working across Linux and Windows so the right tree is edited and the parallel counterpart is updated intentionally.

---

## Top-level layout

| Folder | Role | Primary owner |
|--------|------|----------------|
| **`windows-work-tree/mscc-mscc/`** | Leftover Windows **WPF** client | Ron |
| **`../source/servers-windows/`** | Windows servers (ms-sdr-MKII, recv, trans, init) | Stew |
| **`../source/servers-rpi/`** | Raspberry Pi **servers + packaging** | Stew |
| **`../source/servers-linux/`** | Ubuntu x86_64 **servers** | Stew |
| **`../source/client/`** | Avalonia GUI | Stew |
| **`../source/firmware/`** | PSoC, keyer, Black Pill images, programmers | Stew |
| **`Release/avalonia/`** | UI/server `.deb` drop: `arm64/` (Pi) and `x86_64/` (Ubuntu) | |

Root also holds **release installers** (e.g. `mscc-net9-R*-install.exe`), group docs, and punch lists.

---

## How the pieces fit (product stack)

```text
                    ┌─────────────────────┐
                    │  UI (operator PC)   │
                    │  WPF  or  Avalonia  │
                    └──────────┬──────────┘
                               │ UDP (opcodes)
                    ┌──────────▼──────────┐
                    │  ms-sdr (+ recv/trans)│
                    │  Windows  or  Linux  │
                    └──────────┬──────────┘
                               │ USB / I²C
              ┌────────────────┼────────────────┐
              ▼                ▼                ▼
        PSoC radio        PIC keyer         (optional CAT)
     (source/firmware/radio-psoc) (source/firmware/keyer)
```

Ron prefers **RPi for all terminal / server work** and **does not** use Avalonia day-to-day. Typical Ron path: **Linux servers** + optional **Windows WPF** remote client.  
Stew: **WPF + Windows servers** locally; **Avalonia** kept in sync for Pi UI when needed.

---

## Dual-sync model (the main rub)

Two independent parity tracks:

### A. Servers (must stay aligned for opcodes / behavior)

| Concern | Windows path | Linux path |
|---------|--------------|------------|
| Command hub | `../source/servers-windows/ms-sdr-MKII/` | `../source/servers-rpi/ms-sdr-linux/` (Pi) and `../source/servers-linux/ms-sdr/` (Ubuntu) |
| Receive DSP | `../source/servers-windows/SDRcore-recv/` | `../source/servers-rpi/SDRcore-recv-linux/` / `../source/servers-linux/recv/` |
| Transmit DSP | `../source/servers-windows/SDRcore-trans/` | `../source/servers-rpi/SDRcore-trans-linux/` / `../source/servers-linux/trans/` |

**When one side gets a protocol or headless change, the other needs a deliberate port** (or a punch list for the other owner).  
Examples: appliance startup, NR/AN bi-dir, keep-alive tags, keyer `0x9C` USB packing/pacing.

### B. UI (must stay aligned for operator features)

| Concern | Windows path | Linux path |
|---------|--------------|------------|
| GUI | `windows-work-tree/mscc-mscc/mscc-new/` (WPF, leftover here) | `../source/client/` (Avalonia) |
| Shared protocol library | `windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Core/` | **Referenced by Avalonia** (same Core project) |

**UI rule of thumb:** implement and stabilize on **WPF** when convenient, then port UX/behavior to **Avalonia** (or reverse if Pi-first).  
**Protocol rule of thumb:** opcode/API changes live in **MSCC.Core** under the Windows tree; Avalonia rebuilds against that Core so both UIs share one wire layer.

Cross-cutting features (e.g. keyer CQ memory) touch:

1. **`../source/firmware/keyer/`** (PIC)  
2. **`../source/firmware/radio-psoc/`** (USB → I²C)  
3. **Servers** (`../source/servers-rpi/`, `../source/servers-linux/`, and `../source/servers-windows/`)  
4. **UI** (WPF and/or Avalonia via Core)

---

## Folder deep map

### `windows-work-tree/` — leftover WPF client

The server projects that used to sit beside the client have moved to `../source/servers-windows/`.

| Subfolder | Contents |
|-----------|----------|
| `mscc-mscc/mscc-new/` | **MSCC.Wpf** + **MSCC.Core** (leftover Windows client) |

The leftover WPF client still targets **`C:\mscc-net9`**. Windows servers build into `../source/servers-windows/output/`.

### Linux servers (repo root, not under `mscc-ui/`)

| Tree | Contents |
|------|----------|
| **`../source/servers-rpi/`** | Pi arm64 sources and `mscc-deb` |
| **`../source/servers-linux/`** | Ubuntu x86_64 servers |

See [`../source/servers-rpi/README.md`](../source/servers-rpi/README.md) and [`../source/servers-linux/README.md`](../source/servers-linux/README.md).

### Avalonia

The Avalonia client is `../source/client/`. It has its own `MSCC.Core`. The old `Avalonia-Migration/` tree is not the current GUI.

### PIC keyer / PSoC (repo root)

| Path | Contents |
|------|----------|
| `../source/firmware/keyer/` | PIC16F18326 sources, KEYER-MEMORY docs, hex |
| `../source/firmware/radio-psoc/` | PSoC firmware for all radios (Proficio, Geminus, Ultimus) + Creator bootloader |

---

## Active UI paths

| Active | Path |
|--------|------|
| Windows UI | `windows-work-tree/mscc-mscc/mscc-new/` |
| Linux UI | `Avalonia-Migration/` |
| Shared Core | `windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Core/` |

---

## Suggested workflow (dual platform)

### Server change (either OS)

1. Implement / verify on the **owner’s** side (Ron Linux or Stew Windows).  
2. Write a short punch list or note: file + behavior.  
3. Port the same logic to the **parallel** tree (paths table above).  
4. Smoke both stacks if possible (even if UI is only WPF against Linux ms-sdr).

### UI change

1. Prefer **WPF** for full operate UI, or Avalonia if Pi-first.  
2. If protocol changes, update **MSCC.Core** once under `windows-work-tree`.  
3. Rebuild **Avalonia** against that Core; port view/viewmodel differences.  
4. Keep docs (`KEYER-MEMORY-GUI-UDP-BEHAVIOR.md`, punch lists) next to the feature or under the owning firmware folder for protocol truth.

### Keyer / PSoC change

1. Edit under `../source/firmware/keyer/` or `../source/firmware/radio-psoc/`.  
2. Note server dependencies (e.g. `0x9C` packing) for the Pi, Ubuntu, and Windows server trees.  
3. Note UI dependencies for **both** UIs via Core.

---

## Quick “where do I edit?”

| Task | Open |
|------|------|
| WPF buttons / tabs / CW memory UI | `windows-work-tree/mscc-mscc/mscc-new/` |
| Opcodes / UDP send-receive | `windows-work-tree/mscc-mscc/mscc-new/src/MSCC.Core/` |
| Windows ms-sdr / appliance | `../source/servers-windows/ms-sdr-MKII/` |
| Linux ms-sdr (Pi) | `../source/servers-rpi/ms-sdr-linux/` |
| Linux ms-sdr (Ubuntu) | `../source/servers-linux/ms-sdr/` |
| Avalonia / Linux GUI | `../source/client/` |
| PIC CQ memory | `../source/firmware/keyer/` |
| Radio PSoC firmware | `../source/firmware/radio-psoc/` |
| Pi `.deb` packaging | `../source/servers-rpi/mscc-deb/` |

---

## Optional hygiene (not required to work)

1. One **canonical** keyer protocol doc: prefer `../keyer/KEYER-MEMORY.md`.  
2. After server ports, note Pi (`rpi/`) vs Ubuntu (`linux/`) separately.

---

*Updated for `rpi/` vs `linux/` split (2026-09).*
