# drakoage

Núcleo da engine de um MMORPG 3D de mundo aberto, em C#. Servidor autoritativo, rede UDP própria
(LiteNetLib), contas e personagens salvos em SQLite e um cliente de teste com Raylib. O combate inicial é tab-target corpo a corpo.

O código foi escrito para ser **fácil de ler, inclusive por uma IA**: arquivos pequenos com um único propósito,
nomes explícitos, sem reflexão nem geração de código, comentários curtos explicando o porquê.
Veja onde fica cada coisa em [ARCHITECTURE.md](ARCHITECTURE.md).

## Requisitos

- .NET SDK 10. A versão alvo fica só em `Directory.Build.props` (`TargetFramework`).

## Comandos

```powershell
dotnet build
dotnet test
```

Servidor (argumentos opcionais `[porta] [arquivoBanco]`; padrão `7777 drakoage.db`, criado na pasta atual):

```powershell
dotnet run --project src/Drako.Server
```

Cliente com janela (WASD para andar, conecta em localhost:7777). Todo modo do cliente aceita `--conta` e `--senha`;
no primeiro login a conta é criada automaticamente (só em desenvolvimento). Padrões: janela `jogador`/`jogador123`, bot `bot`/`bot12345`.

```powershell
dotnet run --project src/Drako.Client -- --conta rodrigo --senha segredo123
```

Bot sem janela por 5 segundos (anda em círculo; pode simular perda percentual e latência-base em ms):

```powershell
dotnet run --project src/Drako.Client -- bot 10 10 80
```

Os argumentos opcionais são `bot [segundos] [perdaPercentual] [latenciaMs]` (padrões: `5 0 0`).
Com latência, a faixa simulada usa `latenciaMs` a `latenciaMs + 20` ms.

Abrir a janela, salvar um print após 3 segundos e fechar (o arquivo é salvo na pasta atual):

```powershell
dotnet run --project src/Drako.Client -- print 3 drako-print.png
```

![Cliente de teste: jogadores em azul, monstros em vermelho, itens em amarelo e grade de chunks de 32 m](docs/print-cliente.png)

## O que já existe

- Mundo de 1024 x 1024 m, terreno por mapa de altura procedural (semente fixa), chunks de 32 x 32 m.
- Tick fixo de 20 Hz (50 ms) com acumulador.
- ECS simples: entidade = número; componentes = structs guardados por tipo; sistemas rodam por tick.
- Movimento autoritativo a 5 m/s, preso ao mapa e seguindo a altura do terreno.
- Cada cliente recebe por tick só as entidades nos 3 x 3 chunks ao redor dele (até 40).
- O combate tab-target usa seleção confiável de alvo, alcance 3D de 2,5 m, dano de 10, vida de 100 e recarga de 1 s; o servidor resolve tudo nos ticks.
- O servidor cria 20 lobos em posições determinísticas ao redor do centro do mapa. Cada lobo tem 40 de vida, causa 4 de dano a cada 30 ticks e se move a 3 m/s.
- Lobos detectam jogadores vivos a até 10 m, perseguem até 25 m do ponto de spawn e retornam para recuperar a vida. Ao morrer, reaparecem no ponto original após 600 ticks (30 s).
- Snapshots enviam monstros com tipo e vida, usando a mesma área de interesse dos jogadores.
- Snapshots incluem tipo e vida das entidades. A janela seleciona alvos com Tab, limpa com Esc e mostra cores por tipo e barras de vida.
- Protocolo binário próprio: Hello/Welcome com entrega garantida; InputCommand/Snapshot sem garantia.
- Predição no cliente: cada input é um passo de 50 ms; pacotes repetem os três frames recentes para recuperar perdas.
  O servidor para sem input e acumula até cinco créditos para recuperar atrasos, mantendo a média em um passo por tick;
  o Snapshot informa o último frame processado para reconciliação.
- Os outros jogadores são desenhados 100 ms no passado, interpolados entre snapshots.
- Login com conta e senha (PBKDF2-SHA256, 600 mil iterações, salt aleatório). Uma conta só pode estar online uma vez.
- Personagem salvo em SQLite (nome, posição, direção): ao sair, a cada 30 s e ao desligar o servidor (Ctrl+C).
  Hash de senha e banco rodam numa thread separada, nunca no tick.
- Lobos deixam moedas, pele e presas com probabilidades determinísticas; o saque fica reservado ao golpe final por 600 ticks e expira após 1200.
- Inventário com 20 espaços, pilhas limitadas por item e persistência SQLite na mesma transação do personagem. Pressione E para tentar pegar o saque mais próximo e I para mostrar ou esconder o inventário.

**Atenção:** a senha trafega sem criptografia no UDP. Serve para desenvolvimento; antes de abrir o servidor ao
público é preciso um canal seguro, cadastro separado (sem auto-registro) e limite de tentativas de login.

## Próximos passos naturais

- Índice de entidades por chunk quando houver milhares de entidades.
- Chat (entrega garantida), NPCs e interface de gerenciamento de inventário.
- Canal seguro para o login e limite de tentativas.
