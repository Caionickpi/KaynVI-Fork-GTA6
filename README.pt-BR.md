<div align="center">

# 🎮 KaynVI-Fork-GTA6

**Um fork otimizado do VIctory focado em rodar GTA VI em PCs de médio desempenho (até 8GB de VRAM).**

[![Platform](https://img.shields.io/badge/Plataforma-Windows%20x64-0078D6?style=for-the-badge&logo=windows)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Target GPU](https://img.shields.io/badge/VRAM%20Alvo-%E2%89%A4%208GB%20VRAM-FF2A85?style=for-the-badge&logo=amd)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Language](https://img.shields.io/badge/Feito%20em-Rust-orange?style=for-the-badge&logo=rust)](https://www.rust-lang.org/)
[![Live on Kick](https://img.shields.io/badge/Kick-kaynvi-53FC18?style=for-the-badge&logo=kick&logoColor=black)](https://kick.com/kaynvi)
[![X](https://img.shields.io/badge/X-@kaynvi__pc-000000?style=for-the-badge&logo=x)](https://x.com/kaynvi_pc)

🌐 **Idiomas:** [English](README.md) | [Português (BR)](README.pt-BR.md) | [Español](README.es.md)

</div>

---

## 🚀 Sobre o Projeto

**KaynVI-Fork-GTA6** é um fork baseado no [VIctory](https://github.com/Marvisak/VIctory) / [Belobug/VIctory-Belobug-AMD](https://github.com/Belobug/VIctory-Belobug-AMD), desenvolvido e testado ao vivo com foco em trazer compatibilidade e estabilidade do **GTA VI** para **PCs médios e de entrada com até 8GB de VRAM** (como **AMD Radeon RX 7600**, RX 6600, RTX 3060 8GB, RTX 4060, etc.).

> ⚠️ **Aviso:** Este repositório **não contém arquivos do jogo**. Trata-se estritamente de um projeto de pesquisa e camada de compatibilidade.

---

## 🛠️ Principais Modificações e Otimizações

- **Gerenciamento de GPU e VRAM (`victory-gpu`)**:
  - Ajustes no pool de memória, shadow buffer e alocação de recursos em `pool.rs`, `resource.rs`, `shadow.rs`, `host.rs` e `cores.rs` para reduzir o uso de VRAM e evitar travamentos (`DXGI_ERROR_DEVICE_HUNG`) em placas de 8GB.
- **Módulos HLE (`victory-hle`)**:
  - Melhorias no DirectStorage (`dstorage.rs`), manipulação de arquivos (`files.rs`) e GameInput (`gameinput.rs`).
- **Automação de Build e Execução**:
  - Inclui o script `scripts/run-gtavi-rx7600.ps1` para facilitar os testes e geração de logs em placas AMD de 8GB.
  - `.cargo/config.toml` ajustado para compilação local otimizada.

---

## 💻 Hardware Alvo

| Componente | Especificação Testada / Alvo |
| :--- | :--- |
| **CPU** | AMD Ryzen 5 5600 (6-Core) ou equivalente |
| **GPU** | AMD Radeon RX 7600 (8GB VRAM) / GPUs ≤ 8GB VRAM |
| **RAM** | 16GB – 24GB DDR4/DDR5 |
| **SO** | Windows 10 / 11 (x64) |

---

## 📺 Acompanhe o Desenvolvimento ao Vivo

- **Kick (Lives diárias):** [kick.com/kaynvi](https://kick.com/kaynvi)
- **X (Atualizações):** [@kaynvi_pc](https://x.com/kaynvi_pc)
- **Apoie a meta do SSD NVMe (LivePix):** [livepix.gg/kaynvi](https://livepix.gg/kaynvi)
