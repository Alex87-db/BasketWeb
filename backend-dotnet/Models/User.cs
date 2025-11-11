namespace Backend.Models
{
    public class User
    {
        public int Id { get; set; }

        public string Username { get; set; } = string.Empty;

        // Guardamos el hash de la contraseña, no texto plano
        public string PasswordHash { get; set; } = string.Empty;

        // "Admin" | "Operator" (o lo que necesites)
        public string Role { get; set; } = "Operator";

        // Para poder desactivar usuarios en el futuro
        public bool IsActive { get; set; } = true;
    }
}
