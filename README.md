<div align="center">

# 🎮 KaynVI-Fork-GTA6

**An optimized fork of VIctory focused on running GTA VI on mid-range PCs (up to 8GB VRAM).**

[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078D6?style=for-the-badge&logo=windows)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Target GPU](https://img.shields.io/badge/Target%20VRAM-%E2%89%A4%208GB%20VRAM-FF2A85?style=for-the-badge&logo=amd)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Language](https://img.shields.io/badge/Built%20With-Rust-orange?style=for-the-badge&logo=rust)](https://www.rust-lang.org/)
[![Live on Kick](https://img.shields.io/badge/Kick-kaynvi-53FC18?style=for-the-badge&logo=kick&logoColor=black)](https://kick.com/kaynvi)
[![X](https://img.shields.io/badge/X-@kaynvi__pc-000000?style=for-the-badge&logo=x)](https://x.com/kaynvi_pc)

🌐 **Languages:** [English](README.md) | [Português (BR)](README.pt-BR.md) | [Español](README.es.md)

</div>

---

## 🚀 About the Project

**KaynVI-Fork-GTA6** is a community-driven fork based on [VIctory](https://github.com/Marvisak/VIctory) / [Belobug/VIctory-Belobug-AMD](https://github.com/Belobug/VIctory-Belobug-AMD), specifically tuned and developed live to bring **GTA VI** compatibility and stability to **mid-range and budget PCs with up to 8GB of VRAM** (such as **AMD Radeon RX 7600**, RX 6600, RTX 3060 8GB, RTX 4060, etc.).

> ⚠️ **Disclaimer:** This repository contains **no game files**. It is strictly a runtime/compatibility layer research project.

---

## 🛠️ Key Modifications & Optimizations

- **GPU & VRAM Management (`victory-gpu`)**:
  - Custom memory pool, shadow buffer, and resource allocation tuning in `pool.rs`, `resource.rs`, `shadow.rs`, `host.rs`, and `cores.rs` to reduce VRAM pressure and prevent `DXGI_ERROR_DEVICE_HUNG` / OOM crashes on 8GB cards.
- **HLE Modules (`victory-hle`)**:
  - Improvements to DirectStorage (`dstorage.rs`), filesystem handling (`files.rs`), and GameInput (`gameinput.rs`).
- **Build & Launch Automation**:
  - Includes `scripts/run-gtavi-rx7600.ps1` for streamlined launching and testing on 8GB AMD/Windows setups.
  - Tuned `.cargo/config.toml` for optimized local builds.

---

## 💻 Target Hardware

| Component | Target / Tested Spec |
| :--- | :--- |
| **CPU** | AMD Ryzen 5 5600 (6-Core) or equivalent |
| **GPU** | AMD Radeon RX 7600 (8GB VRAM) / Mid-range GPUs ≤ 8GB VRAM |
| **RAM** | 16GB – 24GB DDR4/DDR5 |
| **OS** | Windows 10 / 11 (x64) |

---

## 📦 Building from Source

1. Install [Rust](https://rustup.rs/) (MSVC toolchain on Windows).
2. Clone this repository:
   ```bash
   git clone https://github.com/Caionickpi/KaynVI-Fork-GTA6.git
   cd KaynVI-Fork-GTA6
   ```
3. Build in release mode:
   ```bash
   cargo build --release
   ```
4. Use `scripts/run-gtavi-rx7600.ps1` (adjusting paths to your local setup) to run and log output.

---

## 📺 Follow the Journey Live

- **Kick (Daily Livestreams):** [kick.com/kaynvi](https://kick.com/kaynvi)
- **X (Updates & Benchmarks):** [@kaynvi_pc](https://x.com/kaynvi_pc)
- **Support the NVMe SSD Goal (LivePix):** [livepix.gg/kaynvi](https://livepix.gg/kaynvi)

---

## 🙏 Credits

- Upstream **VIctory** project and contributors.
- **Belobug** (`VIctory-Belobug-AMD`) for the AMD-focused base.
