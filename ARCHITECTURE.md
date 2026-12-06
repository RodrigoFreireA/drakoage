# Arquitetura

## Projetos

| Projeto | Tipo | Depende de | Para quê |
|---|---|---|---|
| `src/Drako.Core` | biblioteca | nada | Peças genéricas da engine: matemática, ECS, tick fixo. |
| `src/Drako.Protocol` | biblioteca | nada | Formato binário das mensagens de rede. Não conhece a LiteNetLib. |
| `src/Drako.Server` | console | Core, Protocol, LiteNetLib | Simulação autoritativa do mundo + rede. |
| `src/Drako.Client` | console | Core, Protocol, LiteNetLib, Raylib-cs | Cliente de teste (janela) e bot sem janela. |
| `tests/Drako.Tests` | xUnit | Core, Protocol, Server | Testes de tick, ECS, protocolo, movimento e área de interesse. |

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

**Server**
- `Program.cs` — laço principal: lê a rede, roda ticks, envia snapshots.
- `Network/GameServer.cs` — LiteNetLib ↔ simulação (Hello → entidade + Welcome; Input → simulação; Snapshot por tick).
- `Game/GameSimulation.cs` — o mundo sem rede: spawn, input, ordem dos sistemas, snapshot.
- `Game/WorldSettings.cs` — tamanho do mapa, chunk, velocidade, semente.
- `Game/Terrain.cs` — mapa de altura procedural + interpolação.
- `Game/ChunkCoord.cs` — índice de chunk e vizinhança 3 x 3.
- `Game/InterestArea.cs` — quais entidades cada jogador recebe.
- `Game/Components/` — `Position`, `Velocity`, `Player`.
- `Game/Systems/` — `PlayerInputSystem` (input → velocidade), `MovementSystem` (velocidade → posição, limites, terreno).

**Client**
- `Program.cs` — escolhe o modo: janela, `bot` ou `print`.
- `Network/GameClient.cs` — conexão, Hello, inputs numerados, último snapshot.
- `ClientWindow.cs` — desenho Raylib de cima e leitura de WASD.
- `BotRunner.cs` — cliente sem janela para testes automáticos.
- `ClientSettings.cs` — host, porta, zoom.

## Fluxo de um tick (servidor, 20 Hz)

1. `GameServer.PollNetwork` entrega pacotes recebidos (inputs ficam guardados no componente `Player`).
2. `GameSimulation.Tick`: `PlayerInputSystem` → `MovementSystem`.
3. `GameServer.SendSnapshots`: para cada jogador, `InterestArea` escolhe as entidades dos 3 x 3 chunks
   ao redor (mais próximas primeiro, até 50) e envia um `Snapshot`.

## Regras do código

- O servidor decide tudo; o cliente só manda intenção (direção + yaw). Direção com comprimento > 1 é reduzida e NaN é rejeitado.
- Inputs e snapshots usam número de sequência/tick; pacotes mais velhos são descartados.
- Tudo roda numa thread só (a LiteNetLib entrega eventos dentro de `PollEvents`).
- Um arquivo, um propósito. Nada de reflexão ou geração de código.
