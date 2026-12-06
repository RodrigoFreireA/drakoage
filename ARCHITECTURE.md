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
- `Messages/*.cs` — uma mensagem por arquivo, cada uma com `WriteBody` e `Read`.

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
- `Game/Components/` — `Position`, `Velocity`, `Player` (fila de inputs + último processado), `QueuedInput`.
- `Game/Systems/` — `PlayerInputSystem` (um input da fila por tick → velocidade), `MovementSystem` (velocidade → posição via `MovementRules`).

**Client**
- `Program.cs` — escolhe o modo: janela, `bot` ou `print`.
- `ClientSession.cs` — junta rede, predição e interpolação; usado pela janela e pelo bot.
- `Network/GameClient.cs` — conexão, Hello, inputs numerados, evento por snapshot novo.
- `Prediction/LocalPlayerPredictor.cs` — predição do próprio jogador e reconciliação.
- `Prediction/SnapshotInterpolator.cs` — outros jogadores desenhados 100 ms no passado, interpolados.
- `ClientWindow.cs` — desenho Raylib de cima e leitura de WASD.
- `BotRunner.cs` — cliente sem janela para testes automáticos.
- `ClientSettings.cs` — host, porta, zoom.

## Fluxo de um tick (servidor, 20 Hz)

1. `GameServer.PollNetwork` entrega pacotes recebidos (inputs entram na fila do componente `Player`, até 6).
2. `GameSimulation.Tick`: `PlayerInputSystem` (tira um input da fila; sem input, repete a última direção) → `MovementSystem`.
3. `GameServer.SendSnapshots`: para cada jogador, `InterestArea` escolhe as entidades dos 3 x 3 chunks
   ao redor (mais próximas primeiro, até 50) e envia um `Snapshot` com o último input processado daquele jogador.

## Fluxo no cliente (por frame)

1. `ClientSession.Update` recebe pacotes. Cada snapshot novo vai para o interpolador e reconcilia a predição.
2. A cada tick de 50 ms: envia `InputCommand` e aplica o mesmo input na predição local.
3. Desenho: você na posição prevista; os outros na posição interpolada.

## Regras do código

- O servidor decide tudo; o cliente só manda intenção (direção + yaw). Direção com comprimento > 1 é reduzida e NaN é rejeitado.
- Inputs e snapshots usam número de sequência/tick; pacotes mais velhos são descartados.
- Tudo roda numa thread só (a LiteNetLib entrega eventos dentro de `PollEvents`).
- Um arquivo, um propósito. Nada de reflexão ou geração de código.
