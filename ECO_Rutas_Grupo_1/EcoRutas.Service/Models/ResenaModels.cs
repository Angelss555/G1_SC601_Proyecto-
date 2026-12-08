using System;
using System.ComponentModel.DataAnnotations;

// Persona 3 — Valeria Calvo Chaves (contrato de la API de reseñas)
namespace EcoRutas.Service.Models
{
    // Lo que la API devuelve. Nunca se expone la entidad Resena directamente:
    // traería el usuario completo (con su hash de contraseña) y referencias circulares.
    public class ResenaModel
    {
        public int ResenaId { get; set; }
        public int TourId { get; set; }
        public string TourNombre { get; set; }
        public int Calificacion { get; set; }
        public string Comentario { get; set; }
        public DateTime Fecha { get; set; }
        public bool Publicada { get; set; }
        public string Autor { get; set; }
    }

    // Cuerpo del POST /api/resenas. Las anotaciones generan el 400 automáticamente.
    public class CrearResenaModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Debe indicar el tour.")]
        public int TourId { get; set; }

        [Range(1, 5, ErrorMessage = "La calificación debe estar entre 1 y 5.")]
        public int Calificacion { get; set; }

        [Required(ErrorMessage = "El comentario es obligatorio.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "El comentario debe tener entre 5 y 1000 caracteres.")]
        public string Comentario { get; set; }
    }

    // Cuerpo del PUT /api/resenas/{id}. bool? permite distinguir "no lo enviaron" (400) de false.
    public class ModerarResenaModel
    {
        [Required(ErrorMessage = "Debe indicar si la reseña queda publicada o no.")]
        public bool? Publicada { get; set; }
    }
}
