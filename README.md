# ZYREX IA

Assistente de mira com inteligência artificial para jogos FPS. Desenvolvido em C# com .NET 8, usa redes neurais YOLOv8 para detectar inimigos em tempo real e estabilizar a mira automaticamente.

**100% Open Source.**

---

## Como Funciona

1. **Captura de Tela** — O ZYREX captura a tela do jogo via DirectX 11 (DXGI) direto da GPU, sem impacto perceptível no FPS.

2. **Detecção por IA** — A imagem capturada (640x640) é processada pela rede neural YOLOv8 usando ONNX Runtime com aceleração DirectML na GPU. O modelo detecta jogadores na tela em tempo real.

3. **Mapeamento de Coordenadas** — As coordenadas detectadas pelo modelo são convertidas para a resolução real do monitor usando escala proporcional.

4. **Suavização de Mira (EMA)** — O sistema aplica Média Móvel Exponencial para suavizar os movimentos do mouse, eliminando tremores e garantindo uma mira estável.

5. **Ajuste Independente de FPS** — A velocidade do mouse é ajustada automaticamente usando decaimento exponencial, garantindo comportamento idêntico em 60 FPS, 144 FPS ou qualquer taxa.

6. **Zona Morta** — Quando a mira já está a menos de 6 pixels do alvo, o sistema para de mover, evitando micro-tremores.

7. **Trava de Alvo** — Se o inimigo some por menos de 160ms (atrás de uma parede, por exemplo), o sistema mantém a posição prevista e não pula para outro alvo.

---

## Funciona em Qualquer Jogo FPS

O ZYREX opera por captura de tela e movimentação de mouse — não injeta código, não lê memória, não depende de nenhum jogo específico. Funciona em qualquer FPS que rode em Windows:

- Counter-Strike 2 (GC AND FACEIT)
- Valorant
- Apex Legends
- Fortnite
- Call of Duty (Warzone, MW, BO6)
- Rainbow Six Siege
- Overwatch 2
- PUBG
- Battlefield
- E qualquer outro FPS

Basta rodar o ZYREX, abrir o jogo e ativar.

---

## Tecnologias

| Tecnologia | Uso |
|---|---|
| C# / .NET 8.0 | Linguagem principal |
| WPF | Interface gráfica |
| DirectX 11 (Vortice DXGI) | Captura de tela de baixa latência |
| ONNX Runtime + DirectML | Inferência YOLOv8 acelerada na GPU |
| YOLOv8 | Modelo de detecção de objetos |
| Material Design | Tema visual |

---

## Dependências para Rodar

### Requisitos do Sistema
- Windows 10/11 (64-bit)
- GPU compatível com DirectX 11 (qualquer GPU dedicada moderna)
- .NET 8.0 Runtime

### Instalação

1. **Instalar o .NET 8.0 Runtime**
   - Baixe em: https://dotnet.microsoft.com/download/dotnet/8.0
   - Instale o ".NET Desktop Runtime 8.x" (Windows x64)

2. **Clonar o repositório**
   ```bash
   git clone https://github.com/VitorSantos32/ZYREX-IA.git
   cd ZYREX-IA
   ```

3. **Compilar**
   ```bash
   dotnet build VSAI/Zyrex.sln -c Release
   ```

4. **Colocar os modelos ONNX**
   - Copie os arquivos `.onnx` para a pasta `bin/models/` dentro do diretório do executável compilado
   - O executável fica em: `VSAI/VSAI/bin/Release/net8.0-windows/`
   - Crie a pasta `bin/models/` lá e coloque os modelos

5. **Executar**
   ```bash
   VSAI/VSAI/bin/Release/net8.0-windows/Zyrex.exe
   ```

### Pacotes NuGet (restaurados automaticamente no build)
- Microsoft.ML.OnnxRuntime.DirectML 1.24.4
- Vortice.Direct3D11 / Vortice.DXGI 3.8.2
- MaterialDesignThemes 5.3.0
- Newtonsoft.Json 13.0.4
- MouseKeyHook 5.7.1
- Costura.Fody 6.0.0

---

## Estrutura do Projeto

```
ZYREX-IA/
├── VSAI/
│   ├── Zyrex.sln              # Solution
│   └── VSAI/
│       ├── AILogic/            # Motor de IA, captura, predição
│       ├── InputLogic/         # Movimentação do mouse, EMA, zona morta
│       ├── UILibrary/          # Componentes visuais customizados
│       ├── UISections/         # Telas do app (Mira, Modelo, Config, Sobre)
│       ├── Visuality/          # Overlays, FOV, color picker
│       ├── Class/              # Configurações, dicionários, animações
│       ├── Graphics/           # Ícones e fontes
│       ├── Theme/              # Tema Material Design
│       └── Zyrex.csproj        # Projeto C#
├── models/
│   ├── ZYREX-V3.onnx           # Modelo YOLOv8 v3
│   └── ZYREX-V4.onnx           # Modelo YOLOv8 v4
└── README.md
```

---

## Configurações Principais

| Parâmetro | Padrão | Descrição |
|---|---|---|
| Smoothing Factor | 0.5 | Fator de suavização EMA (0 = lento, 1 = direto) |
| Sensitivity | Variável | Sensibilidade do movimento |
| Dead Zone | 6px | Raio mínimo para parar de mover |
| Y Offset | -34px | Correção vertical para mirar na cabeça |
| Target Lock | 160ms | Tempo de tolerância para trava de alvo |

---

## Licença

Este projeto é totalmente **gratuito** e está sendo disponibilizado de forma free para benefício de toda a comunidade.

**A venda deste produto é estritamente proibida sem autorização prévia do autor.** Se alguém está vendendo o ZYREX, está fazendo de forma ilegal.

Use, modifique e distribua livremente — mas nunca comercialize sem permissão.
