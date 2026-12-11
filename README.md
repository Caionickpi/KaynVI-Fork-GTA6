# KaynVI Port — LarpCity AMD

Mantido por **KaynVI** ([@Caionickpi](https://github.com/Caionickpi)). Perfil de teste para Windows com Radeon RX 7600 de 8 GB, baseado no [LarpCity v1.3.0-amd](https://git.larpcity.xyz/larpcity/larp/src/branch/release/amd-v1.3.0), com foco em reduzir as quedas de FPS durante sessões longas.

## Instalação e uso

O [guia para Windows](docs/larpcity-amd.md) mostra como preparar a instalação, configurar Full HD com frame generation 2×, aplicar o patch e voltar ao executável original. O código do patch fica em [`patches/`](patches/larpcity-v1.3.0-amd-residency.patch). A [release KaynVI AMD v4.6](https://github.com/Caionickpi/KaynVI-Fork-GTA6/releases/tag/kaynvi-amd-v4.6) é a edição anterior, baseada no Larp-AMD.

## Medições no PC do KaynVI

Ryzen 5 5600, Radeon RX 7600 8 GB, 24 GB DDR4, Windows 11 e jogo no SSD com parte dos arquivos no HD. Perfil Series S, saída de **1920×1080**, FSR e geração de quadros **2×**.

| Sessão | Streaming | FPS base | FPS exibido | VRAM dedicada mediana / pico | Amostras |
| --- | ---: | ---: | ---: | ---: | ---: |
| Desempenho · 11/12/2026 | 2700 MB | 23,3 | 46,5 | 7315 / 7522 MB | 529 |
| Balanceado · 10/12/2026 | 3000 MB | 20,2 | 40,1 | 7166 / 7844 MB | 284 |
| Ultra Desempenho · 10/12/2026 | 3000 MB | 22,3 | 44,3 | 7631 / 8046 MB | 823 |

Medianas de amostras do gameplay com pelo menos 3.000 chamadas de desenho por quadro, com FPS base, FPS exibido e VRAM presentes na mesma janela do log. VRAM conforme reportada pelo Windows. Os percursos, as durações e o orçamento de streaming variaram entre sessões. Estas são as medições de referência da v1.3.0-amd **anteriores ao patch**.

## Correção de residência na VRAM

O patch aumenta a prioridade do heap compartilhado que abriga alvos de renderização e buffers de profundidade quando ele é usado em placas com orçamento inferior a 10 GiB. A build também pode reconhecer o manifesto de pipelines do executável AMD oficial de origem, desde que o restante da identidade do cache seja compatível. O perfil testado usa **2700 MB** de streaming. O efeito no FPS e no mapa depende de teste prolongado no jogo.

## Créditos e licença

- **KaynVI** — manutenção deste projeto, configuração, testes e documentação em português.
- **LarpCity e seus colaboradores** — código da camada de compatibilidade e [correção original de residência](https://git.larpcity.xyz/larpcity/larp/commit/ec6dc077bab3e9c6d3966beb6b57a46f417aaf9b).
- **iceboerg00/larp-amd e colaboradores** — projeto que serviu de base à edição anterior. [Larp-AMD](https://github.com/iceboerg00/larp-amd).

[GPL-3.0](LICENSE). Os arquivos do jogo são fornecidos pela própria instalação do usuário.
