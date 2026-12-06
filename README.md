# drakoage

Núcleo da engine de um MMORPG 3D de mundo aberto, em C#. Servidor autoritativo, rede UDP própria
(LiteNetLib) e um cliente de teste com Raylib. Ainda sem arte, combate ou banco de dados.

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

Servidor (porta UDP 7777 por padrão; passe outra como argumento):

```powershell
dotnet run --project src/Drako.Server
```

Cliente com janela (WASD para andar, conecta em localhost:7777):

```powershell
dotnet run --project src/Drako.Client
```

Bot sem janela por 5 segundos (anda em círculo, mostra o erro de predição; sai com código 0 se recebeu Welcome e a posição mudou):

```powershell
dotnet run --project src/Drako.Client -- bot 5
```

Abrir a janela, salvar um print após 3 segundos e fechar (o arquivo é salvo na pasta atual):

```powershell
dotnet run --project src/Drako.Client -- print 3 drako-print.png
```

![Cliente de teste: você em verde, outro jogador em vermelho, grade de chunks de 32 m](docs/print-cliente.png)

## O que já existe

- Mundo de 1024 x 1024 m, terreno por mapa de altura procedural (semente fixa), chunks de 32 x 32 m.
- Tick fixo de 20 Hz (50 ms) com acumulador.
- ECS simples: entidade = número; componentes = structs guardados por tipo; sistemas rodam por tick.
- Movimento autoritativo a 5 m/s, preso ao mapa e seguindo a altura do terreno.
- Cada cliente recebe por tick só as entidades nos 3 x 3 chunks ao redor dele (até 50).
- Protocolo binário próprio: Hello/Welcome com entrega garantida; InputCommand/Snapshot sem garantia.
- Predição no cliente: você anda na hora; o servidor aplica um input por tick e informa no Snapshot
  o último que processou, e o cliente reconcilia (volta à posição do servidor e reaplica o resto).
- Os outros jogadores são desenhados 100 ms no passado, interpolados entre snapshots.

## Próximos passos naturais

- Índice de entidades por chunk quando houver milhares de entidades.
- Chat (entrega garantida), persistência, NPCs.
