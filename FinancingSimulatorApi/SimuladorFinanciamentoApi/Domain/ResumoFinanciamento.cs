namespace SimuladorFinanciamentoApi.Domain
{
    public class ResumoFinanciamento
    {
        public decimal TotalPago { get; set; }
        public decimal TotalJuros { get; set; }
        public decimal TotalAmortizado { get; set; }
    }
}
