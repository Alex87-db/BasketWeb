using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Backend.Models
{
    public class Player
    {
        public int Id { get; set; }

        [Required]
        public int TeamId { get; set; }      // FK correcta

        [ForeignKey(nameof(TeamId))]
        public Team Team { get; set; } = null!;

        [Required]
        [MaxLength(150)]
        public string FullName { get; set; } = null!;

        public int? Number { get; set; }

        [MaxLength(50)]
        public string? Position { get; set; }

        public int? HeightCm { get; set; }

        public int? Age { get; set; }

        [MaxLength(100)]
        public string? Nationality { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
