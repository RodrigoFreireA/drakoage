# Arquitetura

## Projetos

| Projeto | Tipo | Depende de | Para quê |
|---|---|---|---|
| `src/Drako.Core` | biblioteca | nada | Peças genéricas da engine: matemática, ECS, tick fixo. |
| `src/Drako.Protocol` | biblioteca | nada | Formato binário das mensagens de rede. Não conhece a LiteNetLib. |
| `src/Drako.Game` | biblioteca | Core | Regras do jogo usadas igualmente por servidor e cliente (mapa, terreno, movimento). |
| `src/Drako.Server` | console | Core, Protocol, Game, LiteNetLib | Simulação autoritativa do mundo + rede. |
| `src/Drako.Client` | console | Core, Protocol, Game, LiteNetLib, Raylib-cs | Cliente de teste (janela) e bot sem janela. |
| `tests/Drako.Tests` | xUnit | todos | Testes de tick, ECS, protocolo, movimento, área de interesse, predição e interpolação. |

Configuração comum (versão do .NET, nullable, avisos como erro) em `Directory.Build.props`.

## Onde fica cada coisa

**Core**
- `Math/Vector3.cs` — vetor 3D (Y = altura).
- `Ecs/Entity.cs` — entidade é só um id.
- `Ecs/ComponentStore.cs` — componentes de um tipo, por id de entidade.
- `Ecs/World.cs` — cria/destrói entidades e guarda um store por tipo.
- `Ecs/ISystem.cs` — contrato de um sistema (`Update(world, delta)`).
- `Time/FixedTickLoop.cs` — converte tempo real em ticks de 50 ms (acumulador).

**Protocol**
- `MessageType.cs` — byte que abre todo pacote.
- `MessageDelivery.cs` — única regra de quais mensagens têm entrega garantida.
- `MessageSerializer.cs` — `[tipo][corpo]` para bytes e de volta.
- `ProtocolInfo.cs` — versão do protocolo, chave de conexão, porta padrão.
- `Messages/*.cs` — uma mensagem por arquivo; `InputFrame` representa um passo de movimento de 20 bytes.

**Game** (compartilhado: se servidor e cliente fizerem contas diferentes, a predição erra)
- `WorldSettings.cs` — tamanho do mapa, chunk, velocidade, semente.
- `Terrain.cs` — mapa de altura procedural + interpolação.
- `ChunkCoord.cs` — índice de chunk e vizinhança 3 x 3.
- `MovementRules.cs` — direção permitida, velocidade e passo de movimento (limites + terreno).

**Server**
- `Program.cs` — laço principal: lê a rede, roda ticks, envia snapshots.
- `Network/GameServer.cs` — LiteNetLib ↔ simulação (Hello → entidade + Welcome; Input → simulação; Snapshot por tick).
- `Game/GameSimulation.cs` — o mundo sem rede: spawn, input, ordem dos sistemas, snapshot.
- `Game/InterestArea.cs` — quais entidades cada jogador recebe.
- `Game/Components/` — `Position`, `Velocity`, `Player` (fila, crédito e sequências), `QueuedInput`.
- `Game/Systems/` — `PlayerInputSystem` (consome frames e move jogadores), `MovementSystem` (move entidades não jogador com velocidade).

**Client**
- `Program.cs` — escolhe o modo: janela, `bot` ou `print`.
- `ClientSession.cs` — junta rede, predição e interpolação; usado pela janela e pelo bot.
- `Network/GameClient.cs` — conexão, Hello, inputs numerados, evento por snapshot novo.
- `Network/NetworkSimulationSettings.cs` — perda e faixa de latência opcionais.
- `Network/NetworkConditionSimulator.cs` — atraso e perda simulados nos dois sentidos no cliente; a LiteNetLib NuGet Release não inclui sua simulação de rede.
- `Prediction/LocalPlayerPredictor.cs` — predição do próprio jogador e reconciliação.
- `Prediction/PredictionStats.cs` — quantidade, média, máximo e contagem de erros acima de 0,01 m.
- `Prediction/SnapshotInterpolator.cs` — outros jogadores desenhados 100 ms no passado, interpolados.
- `ClientWindow.cs` — desenho Raylib de cima e leitura de WASD.
- `BotRunner.cs` — cliente sem janela para testes automáticos.
- `ClientSettings.cs` — host, porta, zoom.

## Fluxo de um tick (servidor, 20 Hz)

1. `GameServer.PollNetwork` entrega pacotes; cada `InputCommand` carrega até 3 frames recentes e redundantes. O servidor ignora sequências repetidas e enfileira frames novos (fila até 10).
2. `GameSimulation.Tick`: `PlayerInputSystem` soma 1 crédito (máximo 5) e aplica um passo por frame enquanto houver crédito. Sem frame, o jogador fica parado. `MovementSystem` atende entidades não jogador.
3. `GameServer.SendSnapshots`: para cada jogador, `InterestArea` escolhe as entidades dos 3 x 3 chunks
   ao redor (mais próximas primeiro, até 50) e envia um `Snapshot` com o último input processado daquele jogador.

## Fluxo no cliente (por frame)

1. `ClientSession.Update` recebe pacotes. Cada snapshot novo vai para o interpolador e reconcilia a predição.
2. Com simulação de rede ativa, pacotes recebidos e enviados passam pelo simulador do cliente; pacotes confiáveis não se perdem e preservam a ordem. Sem simulação, seguem direto pela LiteNetLib.
3. A cada tick de 50 ms: envia os três frames mais recentes em `InputCommand` e aplica um passo na predição local.
4. Desenho: você na posição prevista; os outros na posição interpolada.

## Regras do código

- O servidor decide tudo; o cliente só manda intenção (direção + yaw). Direção com comprimento > 1 é reduzida e NaN é rejeitado.
- Inputs e snapshots usam número de sequência/tick; redundância recupera perda, crédito recupera atrasos curtos sem superar a média de um passo por tick.
- Tudo roda numa thread só (a LiteNetLib entrega eventos dentro de `PollEvents`).
- Um arquivo, um propósito. Nada de reflexão ou geração de código.
