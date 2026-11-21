namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    /// <summary>Linha da listagem de todas as simulações (somente Admin).</summary>
    public class SimulacaoAdminResponseDto : SimulacaoHistoricoResponseDto
    {
        public int UsuarioId { get; set; }
    }
}
