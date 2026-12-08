<div align="center">

# 🎮 KaynVI Port — AMD Edition (GTA VI)

**Build customizada e otimizada para GPUs AMD (especialmente placas de 8 GB VRAM como RX 7600 / RX 6600–6750 XT), com foco em estabilidade de longa duração, zero tela preta no FSR Frame Generation e fluidez real em PCs intermediários.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2011%20x64-0078D6?style=for-the-badge&logo=windows)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![AMD Only](https://img.shields.io/badge/GPU-SOMENTE%20AMD%20(RDNA2%20%2F%20RDNA3%20%2F%20RDNA4)-ED1C24?style=for-the-badge&logo=amd)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Base](https://img.shields.io/badge/Base-larp--amd%20v4.6-FF6B00?style=for-the-badge)](https://github.com/iceboerg00/larp-amd)
[![YouTube](https://img.shields.io/badge/YouTube-KaynVI-FF0000?style=for-the-badge&logo=youtube)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![X](https://img.shields.io/badge/X-@kaynvi__pc-000000?style=for-the-badge&logo=x)](https://x.com/kaynvi_pc)

</div>

> ⚠️ **IMPORTANTE — SOMENTE AMD POR ENQUANTO:**  
> Esta nova fase do **KaynVI Port** foi totalmente migrada e afinada **exclusivamente para GPUs AMD** (Radeon RX 6000 / RX 7000 / RX 9000). **Não é recomendada para placas NVIDIA nesta versão.**  
> Este repositório **não contém arquivos do jogo** — é apenas o runtime/camada de compatibilidade e configurações prontas.

---

## 📥 Download da Release

Baixe o pacote pronto (já pré-configurado para AMD 8 GB VRAM):  
👉 **[Baixar KaynVI Port — AMD Edition (Latest Release)](https://github.com/Caionickpi/KaynVI-Fork-GTA6/releases/latest)**

### Como instalar e jogar
1. Extraia o `.zip` da release em uma pasta limpa no SSD (ex.: `C:\KaynVI-AMD`).
2. Execute `configure.cmd` uma vez para apontar a pasta do jogo (`game_scarlett_master.exe`).
3. Abra o jogo pelo **`series-s.cmd`** (perfil recomendado para placas de 8 GB VRAM) ou `series-x.cmd` (12 GB+ VRAM).
4. Na **primeira abertura**, aguarde a compilação inicial dos shaders (10–25 min dependendo da CPU). Nas aberturas seguintes entra em segundos.

---

## 📊 Comparativo de Desempenho (Antes vs. Agora no meu PC)

### Hardware de teste (PC do KaynVI)
| Componente | Especificação |
|---|---|
| **CPU** | AMD Ryzen 5 5600 (6c/12t, Zen 3) |
| **GPU** | AMD Radeon RX 7600 8 GB (RDNA 3, driver `32.0.32029.2010`) |
| **RAM** | 24 GB DDR4 |
| **Armazenamento** | Híbrido — SSD SATA `C:\GTA6-SSD-Hot` (arquivos quentes) + HDD `F:` (`audio.rpf`, `movies.rpf`, `core_bvh4`) |
| **Sistema** | Windows 11 Pro 25H2 x64 (build 26200) |

### Médias reais registradas em gameplay (`1920x1080`, Xbox Series S)

| Cenário / Métrica | Antes (Fork antigo VIctory / builds 4.2) | Agora (**KaynVI Port — AMD Edition v4.6**) |
|---|---|---|
| **FPS nativo (áreas abertas / padrão)** | 18–25 FPS (quedas frequentes com stutter) | **20–25 FPS estáveis** (GPU sobrando em `8–13 ms/frame`) |
| **FPS com Frame Generation (FSR 2x)** | 30–40 FPS (engasgos e degradação com o tempo) | **40–50 FPS fluidos** (`35–45 FPS` em áreas densas de `7000+` draws) |
| **Sessões longas (30–40+ min)** | Vazamento de VRAM/descritores → áudio estourava e caía para `9–15 FPS` | **Estável por 1h15+ contínuos** sem degradação de áudio nem queda de FPS |
| **Entrada no mundo / FSR FG** | Tela preta piscando (`fg_proxy`/`fg_hudless`) ou crash `0x887A0006` | **Zero tela preta e zero crash** (`fg_proxy = off`, `fg_hudless = off`, `amd_leave_out = on`) |
| **Menus, celular e mapa** | Travadas de 1–3s com `stream_budget = 2000` | **Abertura rápida** (`stream_budget = 3000` + fix de categorias pequenas de UI) |
| **Upscaler recomendado (1080p)** | FSR Performance (imagem borrada) | **FSR Balanced / Quality** (muito mais nítido sem perder FPS, pois o gargalo é CPU) |

---

## ⚙️ Ajustes já incluídos nesta build (`options.ini`)

- `stream_budget = 3000` — evita atraso em mapa, celular e menus sem estourar os 8 GB de VRAM.
- `fg_proxy = off` e `fg_hudless = off` — corrige o bug de tela preta piscando em loop no FSR Frame Generation em placas RDNA 3 (RX 7600).
- `xess_fg = off` — mantém FSR 2x nativo (XeSS FG estoura os 8 GB de VRAM na RX 7600 e gera artefatos azuis).
- `amd_leave_out = on` — evita crashes conhecidos em cutscenes/interiores na linha RX 7000/9000.
- `heap_first_lane = on` — estabilidade de descritores em placas AMD.
- `pipeline_wait = 8` — reduz travadas ao dirigir em alta velocidade.
- `antilag2 = off` — evita conflito de frame pacing com o Frame Generation.
- `gpu_debug = off` — alivia overhead de CPU em cenas com 7.000+ draw calls.

> 💡 **Dica para placas de 8 GB VRAM:** feche navegadores (Chrome/Edge) enquanto joga para evitar que um Alt-Tab expulse texturas da VRAM para a RAM do sistema.

---

## 🙏 Créditos

- Base de runtime e correções AMD: **[iceboerg00/larp-amd](https://github.com/iceboerg00/larp-amd)** (v4.6) e projetos upstream da comunidade Larp.
- Curadoria, testes ao vivo em RX 7600 8 GB, ajustes de estabilidade e empacotamento: **KaynVI**.
