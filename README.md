<p align="center">
  <img src="assets/kaynvi-larpcity.png" alt="KaynVI LarpCity AMD, com uma placa gráfica em um fundo grafite e vermelho" width="100%">
</p>

# KaynVI Port · LarpCity AMD

Perfil de desempenho para **Radeon RX 7600 de 8 GB**, mantido por **KaynVI** ([@Caionickpi](https://github.com/Caionickpi)). Baseado no **LarpCity v1.3.0-amd**, com ajustes de streaming, filas de pipelines e residência de VRAM para sessões em áreas densas.

[![Windows 11](https://img.shields.io/badge/Windows_11-x64-2563EB?style=flat-square)](docs/larpcity-amd.md)
[![Radeon RX 7600](https://img.shields.io/badge/Radeon_RX_7600-8_GB-CB2030?style=flat-square&logo=amd&logoColor=white)](#desempenho-na-rx-7600)
[![Full HD com FG 2×](https://img.shields.io/badge/Full_HD-FSR_FG_2x-E96B55?style=flat-square)](#perfil-de-teste)
[![City AMD v1.0.0](https://img.shields.io/badge/City_AMD-v1.0.0-CB2030?style=flat-square)](https://github.com/Caionickpi/KaynVI-Fork-GTA6/releases/tag/kaynvi-city-amd-v1.0.0)
[![GPL-3.0](https://img.shields.io/badge/Licença-GPL--3.0-475569?style=flat-square)](LICENSE)

**[Baixar City AMD v1.0.0](https://github.com/Caionickpi/KaynVI-Fork-GTA6/releases/tag/kaynvi-city-amd-v1.0.0)** · **[Guia de instalação e atualização](docs/larpcity-amd.md)** · **[Patch completo](patches/larpcity-v1.3.0-amd-kaynvi-city.patch)** · **[Projeto LarpCity](https://git.larpcity.xyz/larpcity/larp)**

## Perfil de teste

| Componente | Configuração |
| --- | --- |
| Hardware | Ryzen 5 5600 · RX 7600 8 GB · 24 GB DDR4 |
| Plataforma | Windows 11 · perfil Xbox Series S · SSD + HD para parte dos arquivos |
| Vídeo | 1920×1080 · FSR Desempenho · geração de quadros 2× · texturas um nível abaixo · cap de 60 FPS |
| Streaming | 2700 MB |

O [guia para Windows](docs/larpcity-amd.md) cobre a instalação de base, a configuração do launcher, a compilação do patch e o retorno ao executável original. A [release KaynVI AMD v4.6](https://github.com/Caionickpi/KaynVI-Fork-GTA6/releases/tag/kaynvi-amd-v4.6) é a edição anterior, baseada no Larp-AMD.

## Desempenho na RX 7600

A build **City AMD v1.0.0** completou uma sessão de **42 min e 31 s** no Ryzen 5 5600 com RX 7600. O jogo encerrou normalmente.

| Indicador | Medição |
| --- | ---: |
| FPS base mediano | **25,5** |
| FPS base no percentil 10 das amostras | **21,5** |
| FPS exibido com FG 2×, mediana | **51,6** |
| VRAM dedicada mediana / pico | **6.653 / 6.982 MB** |
| Esperas por pipeline em gameplay registradas | **0** |
| Blocos de 128 MiB liberados ao longo da sessão | **17** |

As métricas de FPS base e VRAM incluem 302 amostras com pelo menos 3.000 chamadas de desenho por quadro. O FPS exibido usa as janelas com FG no intervalo dessas amostras. Ocorreram travadas pontuais, com causa ainda em investigação.

### Referência anterior ao City AMD

<p align="center">
  <img src="assets/rx7600-fps.png" alt="Medianas de FPS base e FPS exibido em Desempenho, Balanceado e Ultra Desempenho" width="100%">
</p>

| Sessão | Streaming | FPS base | FPS exibido | VRAM dedicada mediana / pico | Amostras |
| --- | ---: | ---: | ---: | ---: | ---: |
| Desempenho · 11/12/2026 | 2700 MB | **23,3** | **46,5** | 7315 / 7522 MB | 529 |
| Balanceado · 10/12/2026 | 3000 MB | 20,2 | 40,1 | 7166 / 7844 MB | 284 |
| Ultra Desempenho · 10/12/2026 | 3000 MB | 22,3 | 44,3 | 7631 / 8046 MB | 823 |

Medições de referência da **v1.3.0-amd anterior ao patch**. As medianas incluem amostras com pelo menos 3.000 chamadas de desenho por quadro e os três indicadores presentes na mesma janela do log. Os percursos, as durações e o orçamento de streaming variaram entre sessões.

## O que mudou na City AMD

- **Streaming.** Espaça retentativas repetidas quando o jogo atinge o limite do pool, com retomada quando há espaço.
- **Pipelines.** Durante o gameplay, jobs pedidos pelo quadro têm prioridade e a preparação de fundo fica limitada a dois workers.
- **VRAM.** Mantém a prioridade do heap compartilhado de renderização e libera um bloco de reserva de 128 MiB depois de cinco segundos completamente vazio sob pressão.

Na máquina de teste, a primeira abertura reaproveitou o cache de DirectStorage, shaders e pipelines compilados. O manifesto pode ser preparado novamente quando o executável muda. O [guia](docs/larpcity-amd.md) cobre backup, instalação e retorno.

## Créditos e licença

- **KaynVI** — manutenção, configuração, testes e documentação em português.
- **LarpCity e seus colaboradores** — camada de compatibilidade e [correção original de residência](https://git.larpcity.xyz/larpcity/larp/commit/ec6dc077bab3e9c6d3966beb6b57a46f417aaf9b).
- **skuza-oss/VODKA e colaboradores** — referências para as adaptações da [fila de pipelines](https://github.com/skuza-oss/vodka/commit/abd2817) e da [reserva de VRAM](https://github.com/skuza-oss/vodka/commit/4880fc4).
- **iceboerg00/larp-amd e colaboradores** — [projeto-base da edição anterior](https://github.com/iceboerg00/larp-amd).

[GPL-3.0](LICENSE). Os arquivos do jogo são fornecidos pela própria instalação do usuário.
