using System.Text.Json.Serialization;

namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    /// <summary>Nomes JSON preservados para o frontend (userId, userName, userEmail).</summary>
    public class MeResponseDto
    {
        [JsonPropertyName("userId")]
        public string UsuarioId { get; set; } = null!;

        [JsonPropertyName("userName")]
        public string Nome { get; set; } = null!;

        [JsonPropertyName("userEmail")]
        public string Email { get; set; } = null!;

        [JsonPropertyName("role")]
        public string Role { get; set; } = null!;
    }
}
