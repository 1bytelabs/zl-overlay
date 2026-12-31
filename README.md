<div align="center">

<picture><source media="(max-width: 600px)" srcset="assets/readme/banner-m.svg"><img src="assets/readme/banner.svg" width="100%" alt="ZL OVERLAY — 1Byte Labs" /></picture>

Monitor de desempenho para jogos no Windows. Mostra FPS, tempo de quadro, CPU, GPU, memória e VRAM sobre o jogo, com benchmark e histórico das medições.

Aplicativo da [1Byte Labs](https://github.com/1bytelabs).

<a href="https://github.com/1bytelabs/zl-overlay/releases/latest"><img src="assets/readme/baixar.svg" width="200" alt="Baixar o instalador" /></a>
<a href="https://livepix.gg/1bytelabs"><img src="assets/readme/apoiar.svg" width="200" alt="Apoiar o projeto" /></a>
<a href="https://www.youtube.com/@1bytelabs"><img src="assets/readme/youtube.svg" width="200" alt="YouTube da 1Byte Labs" /></a>

<picture><source media="(max-width: 600px)" srcset="assets/readme/t-recursos-m.svg"><img src="assets/readme/t-recursos.svg" width="100%" alt="Recursos" /></picture>

<p><img src="assets/readme/r1.svg" width="300" alt="Detecção automática de jogos: o programa reconhece aplicativos que apresentam quadros por DirectX, Vulkan ou OpenGL. Não é preciso adicionar cada jogo à mão." />
<img src="assets/readme/r2.svg" width="300" alt="Janelas monitoradas: para aplicativos que não são detectados, escolha a janela na lista de janelas abertas. Você pode mostrar o overlay em todas as janelas ou só nas escolhidas." /></p>

<p><img src="assets/readme/r3.svg" width="300" alt="Gráfico de tempo de quadro: a linha mostra o tempo de quadro médio, e os picos aparecem como triângulos." />
<img src="assets/readme/r4.svg" width="300" alt="Benchmark: mede FPS médio e 1% low pela duração escolhida, com histórico das medições. Dá para exportar o histórico em CSV." /></p>

<p><img src="assets/readme/r5.svg" width="300" alt="Aparência: posição, margens, tamanho e peso do texto, cores, temas e logotipo próprio. Temperatura em Celsius ou Fahrenheit." />
<img src="assets/readme/r6.svg" width="300" alt="Idiomas: português, inglês e espanhol. Escolha na aba Temas; a janela, o menu da bandeja e os textos do overlay mudam junto." /></p>

<p><img src="assets/readme/r7.svg" width="300" alt="Inicialização com o Windows: opcional, nas configurações do programa." /></p>

<picture><source media="(max-width: 600px)" srcset="assets/readme/t-telas-m.svg"><img src="assets/readme/t-telas.svg" width="100%" alt="Telas" /></picture>

<img src="assets/metricas-moldura.png" width="100%" alt="Métricas" />

<sub>Métricas</sub>

<img src="assets/aparencia-moldura.png" width="100%" alt="Aparência" />

<sub>Aparência</sub>

<picture><source media="(max-width: 600px)" srcset="assets/readme/t-mais-m.svg"><img src="assets/readme/t-mais.svg" width="100%" alt="Mais informações" /></picture>

</div>

## Instalação

1. Baixe o **ZLOverlay-Setup** da [última versão](https://github.com/1bytelabs/zl-overlay/releases/latest).
2. Execute o instalador. Ele pede permissão de administrador, porque o programa precisa de acesso à captura de quadros e aos sensores de hardware.
3. Abra o ZL Overlay pelo atalho do menu Iniciar ou da área de trabalho. O Windows vai pedir a confirmação do UAC.

O programa fica na bandeja do Windows. O botão de fechar (X) da janela de configurações também envia o programa para a bandeja.

## Atalhos padrão

| Atalho | Ação |
|---|---|
| **Ctrl + Alt + F10** | Mostrar ou ocultar o overlay |
| **Ctrl + Alt + F9** | Iniciar o benchmark |

Os dois atalhos podem ser trocados nas configurações do programa.

## Limitação conhecida: tela cheia exclusiva

Em tela cheia exclusiva, o jogo pode ficar acima do overlay, e o painel não aparece. Em **tela cheia sem bordas** e em **janela**, o overlay funciona normalmente. Desenhar sobre um jogo em tela cheia exclusiva exige injeção no processo do jogo, o que é complexo e pode ser bloqueado por sistemas anti-trapaça. Por isso o ZL Overlay não faz essa injeção.

## Compilar a partir do código

Requisitos: Windows 10 ou 11 x64, .NET Framework 4.x (o compilador `csc.exe` já vem com o Windows) e, para o instalador, o [Inno Setup 6](https://jrsoftware.org/isinfo.php).

Gerar o executável em `src\bin\`:

```powershell
powershell -ExecutionPolicy Bypass -File .\src\Iniciar.ps1 -BuildOnly
```

Na primeira compilação, o script baixa e confere, pelo SHA-256, os componentes de terceiros:

- [PresentMon 2.6.0 x64](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.0), para a captura dos quadros
- [LibreHardwareMonitor 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/tag/v0.9.6), para os sensores
- [PawnIO 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0), driver de acesso aos sensores
- Microsoft WebView2 1.0.4370.26, para a janela de configurações

Gerar o instalador, depois de compilar o executável:

```powershell
cd src\installer
ISCC.exe "/DAppVersion=1.5" "/DBuildDir=..\bin" ZLOverlay.iss
```

O instalador sai em `dist\`.

## Licença

MIT. Veja o arquivo [LICENSE](LICENSE). Os componentes de terceiros mantêm as licenças próprias, listadas na aba Licenças do programa.

## Nome e logo
O nome "ZL Overlay", a logo ZO e a marca 1Byte Labs pertencem à 1Byte Labs e **não fazem parte da licença MIT**. O código pode ser usado, modificado e distribuído conforme a licença, mas uma versão modificada precisa usar outro nome e outra logo, sem dar a entender que é oficial. Compartilhar o instalador oficial, sem alterações, é permitido.
