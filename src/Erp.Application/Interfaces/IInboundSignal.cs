namespace Erp.Application.Interfaces;

/// <summary>Acorda quem processa os pedidos recebidos, para não esperar a próxima consulta.</summary>
public interface IInboundSignal
{
    void Wake();
}
