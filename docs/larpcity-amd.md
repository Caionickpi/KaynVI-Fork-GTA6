# Guia do KaynVI para LarpCity AMD no Windows

## Preparar a instalação

1. Use a edição Windows AMD **v1.3.0-amd**, commit `5abf5e339654a07935ed4b27d3a696c1d3f61f0c`, do [projeto LarpCity](https://git.larpcity.xyz/larpcity/larp/releases). Mantenha a pasta `Larp` e o jogo no SSD, conforme sua instalação.
2. Execute `configure.cmd` e aponte para a pasta da instalação do jogo que contém `game_scarlett_master.exe`.
3. Em `Larp\options.ini`, configure `stream_budget = 2700` e `frame_rate = 60` para reproduzir o perfil de teste do KaynVI.
4. Abra pelo `series-s.cmd`. No menu de vídeo, selecione 1920×1080, FSR em Desempenho, geração de quadros 2× e detalhes de textura em **1 level down**.

## Aplicar a atualização City AMD v1.0.0

1. Baixe o ZIP Windows e o arquivo `SHA256SUMS.txt` na [release City AMD v1.0.0](https://github.com/Caionickpi/KaynVI-Fork-GTA6/releases/tag/kaynvi-city-amd-v1.0.0). Verifique o ZIP com `Get-FileHash -Algorithm SHA256`.
2. Feche o jogo e guarde `Larp\bin\larp.exe` e o `warm-manifest-v1.bin` da instalação. Faça backup dos saves em `Larp\data\7952987A\saves`.
3. Extraia o ZIP em uma pasta temporária e copie o `bin\larp.exe` para `Larp\bin\larp.exe`. As DLLs e os launchers vêm da instalação de base. Os launchers na raiz deste repositório pertencem à edição anterior v4.6.
4. Abra `series-s.cmd` na instalação LarpCity AMD. A primeira abertura pode preparar o manifesto dos pipelines.

## Compilar do código-fonte

Instale Rust, Visual Studio Build Tools com C++ para desktop e o Windows SDK. Rode os comandos abaixo no PowerShell, a partir da raiz deste repositório.

```powershell
$patch = (Resolve-Path '.\patches\larpcity-v1.3.0-amd-kaynvi-city.patch').Path
git -c core.autocrlf=false clone --branch release/amd-v1.3.0 --single-branch https://git.larpcity.xyz/larpcity/larp.git larp-src
Set-Location .\larp-src
git -c core.autocrlf=false checkout --detach 5abf5e339654a07935ed4b27d3a696c1d3f61f0c
git apply --check $patch
git apply $patch
$bcpack = (Resolve-Path '.\crates\larp-formats\src\bcpack.rs').Path
$source = [IO.File]::ReadAllText($bcpack)
[IO.File]::WriteAllText($bcpack, ($source -replace '\r?\n', "`r`n"), [Text.UTF8Encoding]::new($false))
$env:LARP_BUILD = 'v1.3.0-amd-kaynvi-city'
cargo build --locked --release -p larp
```

Se algum comando falhar, resolva o erro antes de continuar. O patch foi feito para esse commit. A etapa acima reproduz os finais de linha CRLF de `bcpack.rs` incorporados no executável oficial AMD v1.3.0. Ela preserva a identidade do cache de DirectStorage dessa instalação. Preserve os finais de linha de todos os outros arquivos.

Com o jogo fechado, guarde uma cópia de `Larp\bin\larp.exe` e do arquivo `warm-manifest-v1.bin` encontrado dentro de `Larp\cache\pipelines`. Guarde também o diretório `Larp\cache\dstorage` se quiser preservar os dados de leitura já acumulados. Faça backup dos seus saves em `Larp\data\7952987A\saves` e do diretório `storage` ao lado. Copie **somente** o novo `target\release\larp.exe` para `Larp\bin\larp.exe`. Mantenha as DLLs, os shaders de substituição, o cache e os launchers da instalação de base.

O reconhecimento do manifesto de origem foi feito para o executável oficial Windows AMD v1.3.0 de SHA-256 `31DC46A7A7C46732B7B8BCA0A7E2EFE91008FC9C763ECA566B15E85564D41E4B`. Ele também depende do mesmo adaptador, driver, runtime e configurações. Em uma instalação nova, o cache é preenchido durante o uso.

## Conferir e reverter

- Abra pelo `series-s.cmd`. Em `Larp\logs\play.log`, procure a linha da prioridade do heap (`residency: the shared alias pool`) e `pipeline warm manifest: loaded`. A mensagem `reused compatible official AMD v1.3.0 entries` aparece quando a build reaproveita diretamente o manifesto oficial.
- Se o log mostrar somente avisos, execute `$env:RUST_LOG = 'info'` no PowerShell antes de abrir o launcher nessa mesma sessão.
- Compare FPS base, FPS com FG, VRAM e fluidez do mapa em uma rota conhecida antes de usar o perfil em live.
- Para reverter, feche o jogo e restaure as cópias do executável original e do manifesto. Preserve os saves mais recentes.
