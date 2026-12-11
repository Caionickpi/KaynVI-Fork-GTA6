<p align="center">
  <img src="assets/kaynvi-larpcity.png" alt="KaynVI LarpCity AMD, com uma placa gráfica em um fundo grafite e vermelho" width="100%">
</p>

# KaynVI Port · LarpCity AMD

Perfil de desempenho para **Radeon RX 7600 de 8 GB**, mantido por **KaynVI** ([@Caionickpi](https://github.com/Caionickpi)). Baseado no **LarpCity v1.3.0-amd**, com uma correção de residência na VRAM para testar a estabilidade em sessões longas.

[![Windows 11](https://img.shields.io/badge/Windows_11-x64-2563EB?style=flat-square)](docs/larpcity-amd.md)
[![Radeon RX 7600](https://img.shields.io/badge/Radeon_RX_7600-8_GB-CB2030?style=flat-square&logo=amd&logoColor=white)](#desempenho-na-rx-7600)
[![Full HD com FG 2×](https://img.shields.io/badge/Full_HD-FSR_FG_2x-E96B55?style=flat-square)](#perfil-de-teste)
[![GPL-3.0](https://img.shields.io/badge/Licença-GPL--3.0-475569?style=flat-square)](LICENSE)

**[Guia de instalação e atualização](docs/larpcity-amd.md)** · **[Patch de VRAM](patches/larpcity-v1.3.0-amd-residency.patch)** · **[Projeto LarpCity](https://git.larpcity.xyz/larpcity/larp)**

## Perfil de teste

| Componente | Configuração |
| --- | --- |
| Hardware | Ryzen 5 5600 · RX 7600 8 GB · 24 GB DDR4 |
| Plataforma | Windows 11 · perfil Xbox Series S · SSD + HD para parte dos arquivos |
| Vídeo | 1920×1080 · FSR Desempenho · geração de quadros 2× · cap de 60 FPS |
| Streaming | 2700 MB |

O [guia para Windows](docs/larpcity-amd.md) cobre a instalação de base, a configuração do launcher, a compilação do patch e o retorno ao executável original. A [release KaynVI AMD v4.6](https://github.com/Caionickpi/KaynVI-Fork-GTA6/releases/tag/kaynvi-amd-v4.6) é a edição anterior, baseada no Larp-AMD.

## Desempenho na RX 7600

<p align="center">
  <img src="assets/rx7600-fps.png" alt="Medianas de FPS base e FPS exibido em Desempenho, Balanceado e Ultra Desempenho" width="100%">
</p>

| Sessão | Streaming | FPS base | FPS exibido | VRAM dedicada mediana / pico | Amostras |
| --- | ---: | ---: | ---: | ---: | ---: |
| Desempenho · 11/12/2026 | 2700 MB | **23,3** | **46,5** | 7315 / 7522 MB | 529 |
| Balanceado · 10/12/2026 | 3000 MB | 20,2 | 40,1 | 7166 / 7844 MB | 284 |
| Ultra Desempenho · 10/12/2026 | 3000 MB | 22,3 | 44,3 | 7631 / 8046 MB | 823 |

Medições de referência da **v1.3.0-amd anterior ao patch**. As medianas incluem amostras com pelo menos 3.000 chamadas de desenho por quadro e os três indicadores presentes na mesma janela do log. Os percursos, as durações e o orçamento de streaming variaram entre sessões.

## Correção de VRAM e cache

O patch aumenta a prioridade do heap que guarda alvos de renderização e buffers de profundidade. Em placas com orçamento abaixo de 10 GiB, isso ajuda a evitar que esses recursos sejam movidos para a RAM quando a VRAM fica pressionada.

Na abertura com o patch, o log confirmou a prioridade do heap, o carregamento de **89.604 entradas** do manifesto oficial e **zero novos shaders traduzidos ou pipelines compilados sem cache**. A primeira abertura reiniciou o cache de leitura do DirectStorage. O [guia](docs/larpcity-amd.md#compilar-e-aplicar-o-patch) inclui a etapa para preservar esse cache ao compilar a partir de uma instalação oficial ainda intacta. O efeito do patch nas sessões longas e no mapa ainda será medido.

## Créditos e licença

- **KaynVI** — manutenção, configuração, testes e documentação em português.
- **LarpCity e seus colaboradores** — camada de compatibilidade e [correção original de residência](https://git.larpcity.xyz/larpcity/larp/commit/ec6dc077bab3e9c6d3966beb6b57a46f417aaf9b).
- **iceboerg00/larp-amd e colaboradores** — [projeto-base da edição anterior](https://github.com/iceboerg00/larp-amd).

[GPL-3.0](LICENSE). Os arquivos do jogo são fornecidos pela própria instalação do usuário.
