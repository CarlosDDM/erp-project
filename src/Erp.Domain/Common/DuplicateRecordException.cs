namespace Erp.Domain.Common;

/// <summary>O banco recusou um registro repetido que passou pela verificação prévia por causa de outro cadastro simultâneo.</summary>
public sealed class DuplicateRecordException : Exception
{
    public DuplicateRecordException(Exception inner) : base("Já existe um registro com os mesmos dados.", inner)
    {
    }
}
