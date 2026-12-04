# Instalação do KaynVI

1. Baixe `KaynVI-Windows-x64.zip` na [release do KaynVI](https://github.com/Caionickpi/KaynVI-Fork-GTA6/releases/latest) e extraia o ZIP inteiro em uma pasta.
2. Abra `KaynVI.exe` e selecione a **Pasta principal**, que deve conter `game_scarlett_master.exe` e `MicrosoftGame.config`.
3. Se só parte dos arquivos está no SSD, preencha **Pasta complementar** com a pasta que contém os arquivos que ficaram no HDD. O runtime lê primeiro da pasta principal. Se todos os arquivos estão juntos, deixe o campo vazio.
4. Comece no perfil **Balanceado** com resolução automática (1664 × 936) ou escolha a saída manualmente. **Desempenho** prioriza fluidez e recomenda 1280 × 720. **Qualidade** recomenda 1920 × 1080. A resolução manual tem prioridade. Os perfis são do KaynVI.
5. Em **Tela**, escolha **Janela** ou **Tela cheia sem bordas**. O modo de tela e a resolução são independentes.
6. Clique em **Iniciar jogo**. O primeiro carregamento pode levar mais tempo. Use **Abrir logs** para acompanhar a sessão.

Cache, saves e logs continuam em `%LOCALAPPDATA%\victory\cache`, `%LOCALAPPDATA%\victory\data` e `%LOCALAPPDATA%\KaynVI\Logs`; são os mesmos do script de teste. O launcher não move nem apaga sua cópia do jogo: ele só lê os arquivos.

## Frame Generation

1. Baixe a distribuição Windows do [AMD FSR SDK 2.3.0](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/releases/tag/v2.3.0).
2. No launcher, aponte para a pasta que contém os três arquivos x64 DirectX 12. Você também pode colocá-los na subpasta `fidelityfx` ao lado do launcher.

   - `amd_fidelityfx_loader_dx12.dll`
   - `amd_fidelityfx_framegeneration_dx12.dll`
   - `amd_fidelityfx_upscaler_dx12.dll`

3. Ative **Frame Generation** e inicie. Se houver erro de inicialização do FidelityFX, faça o primeiro teste com Frame Generation desativado. O log registra a inicialização do recurso durante o jogo.

## Requisitos e diagnóstico

- Windows 11 x64, CPU com AVX2 e GPU Direct3D 12 com feature level 12_0 e drivers atualizados.
- O pacote contém o launcher, o runtime Victory e os avisos de licença. O jogo e o SDK AMD são fornecidos pelo usuário.
- Se faltar `VCRUNTIME140.dll`, instale o [Microsoft Visual C++ Redistributable x64](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist/) e abra o launcher novamente.
- A compatibilidade com outras combinações de GPU, driver ou versão do jogo precisa ser testada. As [métricas do README](../README.md#métricas-recentes) são da RX 7600 e do Ryzen 5 5600.
