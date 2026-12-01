<div align="center">

# 🎮 KaynVI-Fork-GTA6

**Fork do VIctory focado em rodar GTA VI em PCs intermediários (8 GB VRAM), com otimizações reais de CPU/GPU/RAM/VRAM e Frame Generation.**

[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078D6?style=for-the-badge&logo=windows)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Target GPU](https://img.shields.io/badge/GPU%20alvo-RX%207600%208GB-FF2A85?style=for-the-badge&logo=amd)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Built With](https://img.shields.io/badge/Built%20With-Rust-orange?style=for-the-badge&logo=rust)](https://www.rust-lang.org/)
[![Live on Kick](https://img.shields.io/badge/Kick-kaynvi-53FC18?style=for-the-badge&logo=kick&logoColor=black)](https://kick.com/kaynvi)
[![X](https://img.shields.io/badge/X-@kaynvi__pc-000000?style=for-the-badge&logo=x)](https://x.com/kaynvi_pc)

</div>

> ⚠️ **Aviso:** este repositório **não contém arquivos do jogo**. É um projeto de pesquisa de camada de compatibilidade/runtime.

---

## Estado atual (Pass 17 - 2026-12-01)

O projeto saiu de "abre, mas engasga" para **jogável** no hardware alvo, com Frame Generation (FSR 3.1) funcionando em trechos de gameplay. Ainda **não** é 60 FPS travado em cidade grande; o gargalo principal agora é CPU/cópia por draw, não falta de VRAM.

### Hardware de teste

| Componente | Especificação |
|---|---|
| CPU | AMD Ryzen 5 5600 (6c/12t, Zen 3) |
| GPU | AMD Radeon RX 7600 8 GB (budget WDDM observado ~6,8 GB) |
| RAM | 24 GB DDR4 |
| SSD OS | WD Green 480 GB (overlay do jogo em `C:\GTA6-SSD-Hot`) |
| HDD jogo | Seagate 500 GB (`F:\GTA VI\...`) |
| OS | Windows 10/11 x64 |

### O que mudou nesta grande atualização

- **Pass 13-14 (estabilidade/memória):** instrumentação de stutter, sweep de recursos em rodízio, blocos de pool de textura 24 MiB em GPUs ≤8 GB, ajuste de upload pool/card buffers/in-place/window budget, correção da regressão de FPS da Pass 14.
- **`levels.rpf` no SSD:** overlay `C:\GTA6-SSD-Hot` passou a servir `levels.rpf` (`fast=true` no log). Isso removeu os stalls grandes de leitura de HDD.
- **Pass 15 (CPU/GPU):** `HeapRanges` sparse-set, `last_spans` reaproveitado, `VICTORY_LEAVE_OUT`/skip RT resolve/save busy, correções Wave32 de água, `WC_NO_BACK` para buffers write-combined grandes, batch de comparação de card, guard batching, pool tightest-fit + `resting_bytes` + aliasing seguro + UAVs pequenas materializadas.
- **Pass 16:** catchup de texturas menos agressivo sob pressão, `VICTORY_ASK_FIRST=1` (ask em thread paralela), `VICTORY_TEARING=1` + `VICTORY_SWAPCHAIN_SIZE=monitor` para caminho de apresentação/AFMF.
- **Pass 17 (FSR 3.1 Frame Generation nativo):** integração FidelityFX FG (`ffx` frame interpolation swapchain), `PrepareV2`, captura de depth/motion vectors/câmera, HUDless UI separation (2 planos Series S), telemetria `on/off/failed/hudless`.

## Métricas (logs reais)

> As comparações abaixo são **direcionais** quando a rota/carga não é idêntica. Não declarar meta batida sem mediana repetida em mesma rota, resolução e preset.

| Sessão / Log | Cenário | Mediana | P90 | Gaps ≥500 ms | Observação |
|---|---|---:|---:|---:|---|
| `last-run-pass13copy-20261201-022520-572.log` | gameplay misto, antes do SSD/ajustes finais | 87,1 ms (11,5 fps) | 134,0 ms | 15 (61,4 s) | `levels.rpf` no HDD; 4 gaps de 10-16 s |
| `last-run-pass13copy-20261201-031453-889.log` | cidade grande, 6000+ draws | 103,7 ms (9,6 fps) | 146,7 ms | 33 (39,8 s) | custo sobe com draws |
| `last-run-pass14b-20261201-085637.log` | 6000+ draws | 94,3 ms (10,6 fps) | 112,3 ms | 12 (13,5 s) | `levels.rpf fast=true`; 0 falhas FG (sem FG) |
| `last-run-pass15-20261201-173103.log` (handoff golden) | mundo aberto pesado, ~30 min | 66,7 ms (15,0 fps) | 54,3 ms? p90 18,4 fps | 0 crashes | copy-back caiu ~4x; 486 MiB VRAM livre |
| `last-run-pass17-fsrfg-20261201-194448.log` | 6000+ draws, FSR FG ligado | 91,5 ms (10,9 fps base) | 130,9 ms | 19 (29,9 s) | FG ativo em boa parte do gameplay; `failed=0` |

### Leitura do Pass 17 (Frame Gen)

- FG **funcionou**: `FSR 3.1 frame generation: context created ... hudless UI separation active`, `failed=0`.
- FG **não ficou ligado o tempo todo**: ficou `on=0` no menu/loading e entrou em gameplay depois. Em gameplay houve janelas com `on` dominante e `hudless=on`.
- A ativação/reconfiguração de FG teve hitch grande: **12.261 ms** no momento `switched on=true`; outros gaps grandes coincidem com reativações (`3100`, `1754`, `1040 ms`).
- O frame base pesado continua caro: em 6000+ draws, mediana **91,5 ms** (prep 56,1, copies 14,0, tex 1,9, gpu 0,0 reportado, copy-back 10,5). FG melhora fluidez percebida, mas **não reduz o trabalho base** por frame.

## Perguntas importantes

### Dá para colocar Frame Gen x3?

**Não, no stack atual não.** O FSR 3.1 Frame Generation integrado aqui é **2x** (1 frame interpolado por frame real). Não existe campo de multi-frame/x3 na integração atual (`ffxConfigure`/`ffxDispatch` do frame generation). 

- AFMF 2 (driver) também é 2x.
- Multi Frame Generation x3/x4 é tecnologia NVIDIA DLSS (RTX 50), não aplicável a RX 7600/FSR 3.1 FG.

O que dá para fazer é melhorar o **2x**: reduzir hitches de ativação, manter FG ligado de forma estável, e subir o FPS base.

### Por que tem stutter?

Causas observadas:

- **Ativação/reconfiguração do FSR FG**: criação de contexto/swapchain causou picos de até 12,2 s; reativações geraram picos de 1-3 s.
- **Streaming/cidade grande**: custo por draw sobe muito (6000+ draws). Mesmo com `levels.rpf` no SSD, ainda existem gaps de 0,5-3 s.
- **Copy-back/fila**: copy-back e preparação ainda pesam no frame pesado.
- **Pressão de memória**: quando o sistema aperta, WDDM corta budget local e a latência sobe.

### Por que texturas demoram/carregam ou piscam?

Sinais no log Pass 17 (janelas 6000+): `dropped median 224`, `waiting median 40.631`, `passed over unmapped median 14.151`, `being made 0` nos picos. Isso indica backlog/indisponibilidade de textura/pipeline em carga pesada, não "download lento da internet".

Direções prováveis (precisam confirmação por reprodução):

- filas de textura/catchup saturando em cidade grande;
- draws descartados por pipeline ausente (`being made 0` é bug/limite a investigar);
- residency/eviction agressivo sob pressão de VRAM;
- transições de mip/streaming com atraso.

## Gargalos reais (hoje)

| Gargalo | Evidência | Tipo |
|---|---:|---|
| Custo por draw em cidade grande | 6000+ draws: prep 56 ms, copies 14 ms, back 10,5 ms | CPU/driver/cópia |
| Drops sem pipeline (`being made 0`) | mediana 224, p90 1530, máx 2478 em 6000+ | bug de pipeline/cobertura |
| Backlog de textura | waiting ~40k, unmapped ~14k | streaming/residency |
| Hitches de ativação FG | 12,2 s no switch on; picos em reativações | integração FG |
| SSD do sistema cheio/fragmentado (histórico) | WD Green degrada muito com pouco espaço | ambiente |

## O que dá para melhorar em seguida

1. **Estabilizar FSR FG**: criar/ativar contexto antes do gameplay, evitar reconfigurações durante cena pesada, logar motivo de `on/off`.
2. **Investigar `dropped without host pipeline (0 being made)`**: é bug visual e pode afetar estabilidade; precisa rastrear por draw/PSO/root signature.
3. **Reduzir backlog de texturas**: revisar catchup/stage/budget sob pressão; medir "waiting/passed over unmapped" por cena.
4. **Reduzir custo por draw**: separar heap sweep/strides por uso real, submit split/fault unlocked/ask-first mais agressivo, menos cópias por frame.
5. **Ambiente**: manter 20+ GB livres no SSD do sistema; overlay em SSD; textura store em SSD/NVMe (D: USB HDD é ruim).

## Como rodar

Os launchers ficam na pasta de trabalho do GTA VI (fora do repo, na máquina do teste), por exemplo:

```powershell
# Pass 14/15/16 base
.\run-pass14-lean-mem.ps1 -Preset balanced -Fullscreen

# Pass 16 (fullscreen/tearing path)
.\run-pass16-fullscreen.ps1

# Pass 17 (FSR 3.1 Frame Generation nativo)
.\run-pass17-fsr-fg.ps1 -Preset balanced -Fullscreen
```

> Ajuste caminhos de `Exe`, `SsdOverlay` e `VICTORY_FIDELITYFX_DIR` conforme sua máquina. O repo não inclui jogo nem DLLs proprietárias do jogo.

## Build

```powershell
cargo build --release --bin victory
```

Não rode `cargo test` no workspace inteiro em SSD pequeno sem espaço: `target/` cresce rápido.

## Segurança / escopo

- Sem arquivos do jogo.
- Sem garantias de compatibilidade total.
- Não usar este projeto para contornar proteção/DRM; o objetivo é pesquisa de compatibilidade e desempenho.

## Créditos

- [VIctory](https://github.com/Marvisak/VIctory) e contribuidores upstream.
- [Belobug/VIctory-Belobug-AMD](https://github.com/Belobug/VIctory-Belobug-AMD).
- AMD FidelityFX SDK (componentes FSR/FG usados conforme licença do SDK).
