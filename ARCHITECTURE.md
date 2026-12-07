# Arquitetura

## Projetos

| Projeto | Tipo | Depende de | Para quê |
|---|---|---|---|
| `src/Drako.Core` | biblioteca | nada | Peças genéricas da engine: matemática, ECS, tick fixo. |
| `src/Drako.Protocol` | biblioteca | nada | Formato binário das mensagens de rede. Não conhece a LiteNetLib. |
| `src/Drako.Game` | biblioteca | Core | Regras do jogo usadas igualmente por servidor e cliente (mapa, terreno, movimento). |
| `src/Drako.Server` | console | Core, Protocol, Game, LiteNetLib, Microsoft.Data.Sqlite | Simulação autoritativa do mundo, rede e persistência. |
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
- `EntityKind.cs` — tipo de entidade enviado em cada snapshot.
- `Messages/SelectTargetMessage.cs` e `Messages/CombatEventMessage.cs` — seleção de alvo e resultado autoritativo do combate.

**Game** (compartilhado: se servidor e cliente fizerem contas diferentes, a predição erra)
- `WorldSettings.cs` — tamanho do mapa, chunk, velocidade, semente.
- `Terrain.cs` — mapa de altura procedural + interpolação.
- `ChunkCoord.cs` — índice de chunk e vizinhança 3 x 3.
- `MovementRules.cs` — direção permitida, velocidade e passo de movimento (limites + terreno).
- `CombatRules.cs` — alcance, dano, vida, recarga e função pura de alcance 3D do combate.
- `MonsterRules.cs` — atributos e distâncias do lobo, incluindo aggro, coleira e respawn.

**Game inventory and loot**
- `Drako.Game/ItemCatalog.cs`, `InventoryRules.cs` e `WolfLootRules.cs` definem itens, pilhas e saque determinístico.
- `Game/Components/Inventory.cs` e `Loot.cs` guardam espaços do personagem e saque no mundo.
- `Messages/PickupLootMessage.cs` e `InventoryUpdateMessage.cs` transportam coleta e os 20 espaços do inventário.
- `character_items` persiste os espaços na mesma transação SQLite do personagem.

**Server**
- `Program.cs` — laço principal: lê a rede, conclui logins, roda ticks, envia snapshots, salva a cada 30 s; no Ctrl+C salva tudo e espera o banco.
- `ServerSettings.cs` — arquivo do banco, intervalo de autosave, auto-registro (só desenvolvimento).
- `Network/GameServer.cs` — LiteNetLib ↔ simulação: Hello → pedido de login; login concluído → entidade + Welcome;
  Input e seleção de alvo → simulação; Snapshot e eventos de combate por tick; desconexão → salva o personagem. Recusa de login vai dentro do pacote de
  desconexão (`RejectLogin`), porque a LiteNetLib descarta mensagens pendentes ao desconectar.
- `Persistence/PasswordHasher.cs` — PBKDF2-SHA256, salt de 16 bytes, comparação em tempo constante.
- `Persistence/Database.cs` — abre o SQLite (WAL) e cria as tabelas `accounts` e `characters`.
- `Persistence/AccountRepository.cs` — SQL à mão, sempre com parâmetros: buscar/criar conta, carregar/salvar personagem (upsert).
- `Persistence/LoginService.cs` — regra de login: auto-registro, verificação de senha, mesma mensagem para conta inexistente e senha errada.
- `Persistence/PersistenceWorker.cs` — a única thread que toca no banco e calcula hash; recebe pedidos numa fila e devolve logins concluídos numa fila concorrente.
- `Persistence/*Record.cs`, `CompletedLogin.cs`, `LoginResult.cs` — dados simples trocados entre as threads.
- `Game/GameSimulation.cs` — o mundo sem rede: spawn, input, ordem dos sistemas, snapshot.
- `Game/Components/Monster.cs` — tipo, ponto de spawn, estado da IA e tick de respawn.
- `Game/Systems/MonsterAISystem.cs` — aggro, perseguição, retorno à coleira e movimento dos monstros.
- `Game/Systems/CombatSystem.cs` — ataques autoritativos, dano, morte e renascimento.
- `Game/InterestArea.cs` — quais entidades cada jogador recebe.
- `Game/Components/` — `Position`, `Velocity`, `Player` (fila, crédito e sequências), `QueuedInput`, `Health`, `Combatant`, `Target` e `Dead`.
- `Game/Systems/` — `PlayerInputSystem` (consome frames e move jogadores), `MovementSystem` (move entidades não jogador com velocidade) e `CombatSystem`.

**Client**
- `Program.cs` — escolhe o modo: janela, `bot` ou `print`.
- `CommandLineOptions.cs` — lê `--conta` e `--senha` em qualquer modo.
- `ClientSession.cs` — junta rede, predição e interpolação; guarda o alvo selecionado e expõe eventos de combate.
- `Network/GameClient.cs` — conexão, Hello, inputs numerados, seleção de alvo e eventos por snapshot/combate.
- `Network/NetworkSimulationSettings.cs` — perda e faixa de latência opcionais.
- `Network/NetworkConditionSimulator.cs` — atraso e perda simulados nos dois sentidos no cliente; a LiteNetLib NuGet Release não inclui sua simulação de rede.
- `Prediction/LocalPlayerPredictor.cs` — predição do próprio jogador e reconciliação.
- `Prediction/PredictionStats.cs` — quantidade, média, máximo e contagem de erros acima de 0,01 m.
- `Prediction/SnapshotInterpolator.cs` — outros jogadores desenhados 100 ms no passado, interpolados.
- `ClientWindow.cs` — desenho Raylib de cima, leitura de WASD, Tab e Esc, cores por tipo e barras de vida.
- `BotRunner.cs` — cliente sem janela para testes automáticos.
- `ClientSettings.cs` — host, porta, zoom.

## Fluxo de um tick (servidor, 20 Hz)

1. `GameServer.PollNetwork` entrega pacotes; cada `InputCommand` carrega até 3 frames recentes e redundantes. O servidor ignora sequências repetidas e enfileira frames novos (fila até 10).
2. `GameSimulation.Tick`: `PlayerInputSystem` soma 1 crédito (máximo 5) e aplica um passo por frame enquanto houver crédito. Sem frame, o jogador fica parado. `MovementSystem` atende entidades não jogador.
3. `MonsterAISystem` escolhe o jogador vivo mais próximo dentro do aggro, persegue com as regras de movimento comuns e retorna ao spawn ao ultrapassar a coleira.
4. `CombatSystem` resolve ataques em alcance e recarga, registra eventos e limpa alvos de entidades mortas; jogadores renascem no centro no tick seguinte. Monstros mortos geram saque no local e voltam após 600 ticks; o saque expira após 1200 ticks.
5. `GameServer.SendSnapshots`: para cada jogador, `InterestArea` escolhe as entidades dos 3 x 3 chunks
   ao redor (mais próximas primeiro, até 40) e envia um `Snapshot` com o último input processado. Eventos de combate seguem aos clientes que veem atacante ou alvo.

## Threads do servidor e login

- **Thread principal:** rede, simulação (tick de 20 Hz), estado de quem está online. Nunca espera por banco ou hash.
- **Thread de persistência (`PersistenceWorker`):** abre o banco, calcula hash (lento de propósito, ~0,3 s) e grava.
- Login: Hello → a thread principal recusa cedo conta já online ou login repetido → worker verifica/cria a conta e carrega
  o personagem → a thread principal confere de novo se a conta ficou online enquanto o hash rodava → spawn na posição salva
  (limitada ao mapa, porque o banco também é entrada não confiável) ou perto do centro → Welcome.
- Salvamento: a thread principal copia os dados dos jogadores (records) e manda para o worker, que grava numa transação.

## Fluxo no cliente (por frame)

1. `ClientSession.Update` recebe pacotes. Cada snapshot novo vai para o interpolador e reconcilia a predição; eventos de combate são expostos à janela.
2. Com simulação de rede ativa, pacotes recebidos e enviados passam pelo simulador do cliente; pacotes confiáveis não se perdem e preservam a ordem. Sem simulação, seguem direto pela LiteNetLib.
3. A cada tick de 50 ms: envia os três frames mais recentes em `InputCommand` e aplica um passo na predição local.
4. Desenho: jogador local na posição prevista; demais entidades na posição interpolada. Tab seleciona o próximo alvo vivo até 30 m e Esc limpa a seleção.

## Regras do código

- O servidor decide tudo; o cliente manda intenção de movimento (direção + yaw) e seleção de alvo. Direção com comprimento > 1 é reduzida e NaN é rejeitado.
- Seleção de alvo é uma intenção validada pelo servidor. Alcance, dano, vida, recarga, morte e renascimento são calculados no servidor.
- Coleta também é uma intenção validada pelo servidor: jogador vivo, alcance 3D de 3 m e dono do saque (ou 600 ticks decorridos). Itens que não couberem ficam no saque.
- O inventário tem 20 espaços e pilhas limitadas pelo catálogo. Atualizações são confiáveis e enviadas no login e após mudanças.
- Lobos são criados em posições determinísticas derivadas da semente do mundo. A IA e o respawn são executados pelo servidor; o cliente recebe posição, tipo e vida nos snapshots.
- Snapshots suportam 40 entidades de 25 bytes, mantendo 1011 bytes com cabeçalho e tipo de pacote, dentro do limite seguro UDP.
- Inputs e snapshots usam número de sequência/tick; redundância recupera perda, crédito recupera atrasos curtos sem superar a média de um passo por tick.
- Tudo roda numa thread só (a LiteNetLib entrega eventos dentro de `PollEvents`).
- Um arquivo, um propósito. Nada de reflexão ou geração de código.
- Banco e hash de senha só na thread de persistência; a simulação nunca bloqueia.

## Riscos conhecidos

- A senha trafega sem criptografia no UDP e o auto-registro está ligado: só para desenvolvimento.
- A fila do `PersistenceWorker` não tem limite e cada login custa ~0,3 s de CPU: limitar fila e tentativas antes de servidor público.
