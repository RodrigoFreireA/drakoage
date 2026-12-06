namespace Drako.Core.Ecs;

/// <summary>
/// Uma entidade é só um número. Todos os dados ficam nos componentes guardados no <see cref="World"/>.
/// </summary>
public readonly record struct Entity(int Id);
